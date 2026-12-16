#!/bin/bash
set -euo pipefail
umask 077

label="com.noval000.islandsurvival.server"
agent_dir="$HOME/Library/LaunchAgents"
plist="$agent_dir/$label.plist"
script_dir="$(cd -- "$(dirname -- "$0")" && pwd)"
config_file="${ISLAND39_SERVER_ENV_FILE:-$HOME/Library/Application Support/IslandSurvival/server.env}"
log_dir="${ISLAND39_SERVER_LOG_DIR:-$HOME/Library/Logs/IslandSurvival}"
domain="gui/$(id -u)"

case "${1:-}" in
  install)
    if [[ ! -f "$config_file" ]]; then
      echo "Create and secure $config_file before installing launchd." >&2
      exit 78
    fi
    if ! python3 "$script_dir/check-private-file.py" "$config_file"; then
      echo "Secure the server environment file before installation; use chmod 600." >&2
      exit 78
    fi
    # A caller may invoke this script with `bash -x` while diagnosing launchd.
    # Disable tracing before loading any deployment secrets from server.env.
    set +x
    # shellcheck disable=SC1090
    source "$config_file"
    if [[ "${ISLAND39_DEDICATED_SERVER_READY:-}" != "1" ||
          -z "${ISLAND39_SERVER_EXECUTABLE:-}" || ! -x "$ISLAND39_SERVER_EXECUTABLE" ]]; then
      echo "Refusing installation: a validated dedicated build and executable are required." >&2
      exit 78
    fi
    ISLAND39_SERVER_ENV_FILE="$config_file" "$script_dir/run.sh" --validate
    mkdir -p "$agent_dir" "$log_dir"
    python3 - "$plist" "$script_dir/run.sh" "$config_file" "$log_dir" <<'PY'
import plistlib
import sys

path, runner, config, log_dir = sys.argv[1:]
data = {
    "Label": "com.noval000.islandsurvival.server",
    "ProgramArguments": ["/bin/bash", runner],
    "RunAtLoad": True,
    "KeepAlive": True,
    "ThrottleInterval": 15,
    "ProcessType": "Background",
    "EnvironmentVariables": {
        "ISLAND39_SERVER_ENV_FILE": config,
        "ISLAND39_SERVER_LOG_DIR": log_dir,
    },
    "StandardOutPath": log_dir + "/launchd.stdout.log",
    "StandardErrorPath": log_dir + "/launchd.stderr.log",
}
with open(path, "wb") as stream:
    plistlib.dump(data, stream, fmt=plistlib.FMT_XML, sort_keys=True)
PY
    chmod 600 "$plist"
    plutil -lint "$plist"
    launchctl bootout "$domain/$label" 2>/dev/null || true
    launchctl bootstrap "$domain" "$plist"
    echo "Installed and loaded $label. The Unity dedicated bootstrap must be ready before launch."
    ;;
  start)
    if [[ ! -f "$plist" ]]; then
      echo "LaunchAgent is not installed. Run '$0 install' first." >&2
      exit 78
    fi
    if [[ ! -f "$config_file" ]]; then
      echo "Missing server environment file: $config_file" >&2
      exit 78
    fi
    ISLAND39_SERVER_ENV_FILE="$config_file" "$script_dir/run.sh" --validate
    if launchctl print "$domain/$label" >/dev/null 2>&1; then
      launchctl kickstart -k "$domain/$label"
    else
      launchctl bootstrap "$domain" "$plist"
    fi
    ;;
  stop)
    # bootout unloads the KeepAlive job, so a later `start` must bootstrap it.
    # Treat an already-unloaded service as stopped.
    launchctl bootout "$domain/$label" 2>/dev/null || true
    ;;
  status)
    launchctl print "$domain/$label"
    ;;
  uninstall)
    launchctl bootout "$domain/$label" 2>/dev/null || true
    rm -f "$plist"
    ;;
  *)
    echo "Usage: $0 {install|start|stop|status|uninstall}" >&2
    exit 64
    ;;
esac
