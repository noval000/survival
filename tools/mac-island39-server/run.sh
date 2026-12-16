#!/bin/bash
set -euo pipefail
umask 077

config_file="${ISLAND39_SERVER_ENV_FILE:-$HOME/Library/Application Support/IslandSurvival/server.env}"
if [[ ! -f "$config_file" ]]; then
  echo "Missing server environment file: $config_file" >&2
  exit 78
fi

# This file is a trusted, owner-managed shell config. Never enable xtrace here:
# it could print the server secret or private-key paths.
set +x
# shellcheck disable=SC1090
source "$config_file"

if [[ "${ISLAND39_DEDICATED_SERVER_READY:-}" != "1" ]]; then
  echo "Dedicated bootstrap is not marked ready; refusing to start." >&2
  exit 78
fi

if [[ -z "${ISLAND39_SERVER_EXECUTABLE:-}" || ! -x "$ISLAND39_SERVER_EXECUTABLE" ]]; then
  echo "Set ISLAND39_SERVER_EXECUTABLE to the built, executable Mac server player." >&2
  exit 78
fi

log_dir="${ISLAND39_SERVER_LOG_DIR:-$HOME/Library/Logs/IslandSurvival}"
mkdir -p "$log_dir"
log_file="$log_dir/dedicated-server.log"

# `caffeinate` keeps the Mac awake while launchd supervises the server process.
# Unity owns gameplay arguments and configuration; this wrapper only requests
# batch/headless mode and sends Unity output to a stable per-user log file.
exec /usr/bin/caffeinate -ims "$ISLAND39_SERVER_EXECUTABLE" \
  -batchmode -nographics -logFile "$log_file"
