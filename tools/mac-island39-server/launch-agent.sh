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
    python3 - "$agent_dir" "$plist" "$script_dir/run.sh" "$config_file" "$log_dir" <<'PY'
import os
import plistlib
import stat
import sys
import tempfile

agent_dir, path, runner, config, log_dir = sys.argv[1:]
directory = os.lstat(agent_dir)
if not stat.S_ISDIR(directory.st_mode):
    raise SystemExit("LaunchAgents path must be a real directory, not a symlink or special file.")
try:
    existing = os.lstat(path)
except FileNotFoundError:
    existing = None
if existing is not None and not stat.S_ISREG(existing.st_mode):
    raise SystemExit("Refusing to replace a non-regular LaunchAgent plist.")
if existing is not None:
    if existing.st_uid != os.getuid():
        raise SystemExit("Refusing to replace a LaunchAgent plist owned by another user.")
    flags = os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0)
    descriptor = os.open(path, flags)
    try:
        opened = os.fstat(descriptor)
        if not stat.S_ISREG(opened.st_mode) or (opened.st_dev, opened.st_ino) != (
                existing.st_dev, existing.st_ino):
            raise SystemExit("LaunchAgent plist changed during validation; refusing to replace it.")
        with os.fdopen(descriptor, "rb") as stream:
            descriptor = -1
            current = plistlib.load(stream)
    except (OSError, plistlib.InvalidFileException, ValueError):
        raise SystemExit("Refusing to replace an unrecognized LaunchAgent plist.")
    finally:
        if descriptor >= 0:
            os.close(descriptor)
    if current.get("Label") != "com.noval000.islandsurvival.server" or \
            current.get("ProgramArguments") != ["/bin/bash", runner]:
        raise SystemExit("Refusing to replace an unrelated LaunchAgent plist.")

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
        # launchd does not inherit the interactive shell PATH. Include both
        # Homebrew prefixes as well as macOS system tools so python3/openssl
        # remain available for the runner's API and certificate preflight.
        "PATH": "/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin",
    },
    "StandardOutPath": log_dir + "/launchd.stdout.log",
    "StandardErrorPath": log_dir + "/launchd.stderr.log",
}
fd, temporary = tempfile.mkstemp(prefix=".island39-launch-agent.", dir=agent_dir)
try:
    os.fchmod(fd, 0o600)
    with os.fdopen(fd, "wb") as stream:
        plistlib.dump(data, stream, fmt=plistlib.FMT_XML, sort_keys=True)
        stream.flush()
        os.fsync(stream.fileno())
    os.replace(temporary, path)
finally:
    try:
        os.unlink(temporary)
    except FileNotFoundError:
        pass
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
    # `start` must not trust a plist that was replaced after installation (or
    # was never produced by this installer). Validate it before launchctl can
    # interpret and execute its ProgramArguments.
    if ! python3 - "$plist" "$script_dir/run.sh" "$config_file" <<'PY'
import os
import plistlib
import stat
import sys

path, runner, config = sys.argv[1:]
try:
    info = os.lstat(path)
    if stat.S_ISLNK(info.st_mode) or not stat.S_ISREG(info.st_mode) or info.st_uid != os.getuid():
        raise ValueError()
    descriptor = os.open(path, os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0))
    try:
        opened = os.fstat(descriptor)
        if not stat.S_ISREG(opened.st_mode) or (opened.st_dev, opened.st_ino) != (info.st_dev, info.st_ino):
            raise ValueError()
        with os.fdopen(descriptor, "rb") as stream:
            descriptor = -1
            data = plistlib.load(stream)
    finally:
        if descriptor >= 0:
            os.close(descriptor)
    if data.get("Label") != "com.noval000.islandsurvival.server" or \
            data.get("ProgramArguments") != ["/bin/bash", runner] or \
            data.get("EnvironmentVariables", {}).get("ISLAND39_SERVER_ENV_FILE") != config:
        raise ValueError()
except (OSError, ValueError, plistlib.InvalidFileException, AttributeError, TypeError):
    print("Refusing to start: LaunchAgent plist is not a valid Island Survival server agent.", file=sys.stderr)
    raise SystemExit(1)
PY
    then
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
    # Never remove an arbitrary file that happens to occupy our plist path.
    # Validate the object and its contents before unloading the service or
    # deleting anything; in particular, do not follow a symlink.
    if [[ ! -e "$plist" && ! -L "$plist" ]]; then
      # Without the owned plist, the loaded job cannot be tied to this
      # installation. Do not unload a process based on its label alone.
      exit 0
    fi
    if ! python3 - "$plist" "$script_dir/run.sh" <<'PY'
import os
import plistlib
import stat
import sys

path, runner = sys.argv[1:]
try:
    info = os.lstat(path)
    if stat.S_ISLNK(info.st_mode) or not stat.S_ISREG(info.st_mode) or info.st_uid != os.getuid():
        raise ValueError()
    descriptor = os.open(path, os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0))
    try:
        opened = os.fstat(descriptor)
        if not stat.S_ISREG(opened.st_mode) or (opened.st_dev, opened.st_ino) != (info.st_dev, info.st_ino):
            raise ValueError()
        with os.fdopen(descriptor, "rb") as stream:
            descriptor = -1
            data = plistlib.load(stream)
    finally:
        if descriptor >= 0:
            os.close(descriptor)
    if data.get("Label") != "com.noval000.islandsurvival.server" or \
            data.get("ProgramArguments") != ["/bin/bash", runner]:
        raise ValueError()
except (OSError, ValueError, plistlib.InvalidFileException, AttributeError, TypeError):
    print("Refusing to uninstall: plist is not a valid Island Survival server agent.", file=sys.stderr)
    raise SystemExit(1)
PY
    then
      exit 78
    fi
    launchctl bootout "$domain/$label" 2>/dev/null || true
    rm -- "$plist"
    ;;
  *)
    echo "Usage: $0 {install|start|stop|status|uninstall}" >&2
    exit 64
    ;;
esac
