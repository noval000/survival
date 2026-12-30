#!/bin/bash
set -euo pipefail
umask 077

config_file="${ISLAND39_SERVER_ENV_FILE:-$HOME/Library/Application Support/IslandSurvival/server.env}"
validate_only=0
if [[ "${1:-}" == "--validate" && $# -eq 1 ]]; then
  validate_only=1
elif [[ $# -ne 0 ]]; then
  echo "Usage: $0 [--validate]" >&2
  exit 64
fi

if [[ ! -f "$config_file" ]]; then
  echo "Missing server environment file: $config_file" >&2
  exit 78
fi

script_dir="$(cd -- "$(dirname -- "$0")" && pwd)"
if ! python3 "$script_dir/check-private-file.py" "$config_file"; then
  echo "Secure the server environment file before loading it; use chmod 600." >&2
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

# A dedicated build must never inherit the old host path's opt-in
# admission default. Refuse startup if any part of ticket admission is absent.
admission_secret="${ISLAND39_GAME_SERVER_SHARED_SECRET:-}"
certificate_file="${ISLAND39_SERVER_CERTIFICATE_FILE:-}"
private_key_file="${ISLAND39_SERVER_PRIVATE_KEY_FILE:-}"
ca_file="${ISLAND39_SERVER_CA_FILE:-}"
if [[ "${ISLAND39_REQUIRE_GAME_TICKET:-}" != "1" ]]; then
  echo "Game ticket admission must be explicitly enabled; refusing to start." >&2
  exit 78
fi
if [[ -z "${admission_secret}" || ${#admission_secret} -lt 32 ]]; then
  echo "A game server secret of at least 32 characters is required." >&2
  exit 78
fi
if ! python3 - "${ISLAND39_API_BASE_URL:-}" <<'PY'
from urllib.parse import urlsplit
import sys

value = sys.argv[1]
try:
    parsed = urlsplit(value)
    valid = (
        parsed.scheme.lower() == "https"
        and bool(parsed.hostname)
        and parsed.username is None
        and parsed.password is None
        and not parsed.query
        and not parsed.fragment
        and parsed.port != 0
        and "\\" not in value
        and not any(character.isspace() or ord(character) < 32 for character in value)
    )
except ValueError:
    valid = False

if not valid:
    raise SystemExit(1)
PY
then
  echo "ISLAND39_API_BASE_URL must be an absolute HTTPS URL with a host and no credentials, query, or fragment." >&2
  exit 78
fi
if [[ -z "$certificate_file" || ! -r "$certificate_file" ||
      -z "$private_key_file" || ! -r "$private_key_file" ]]; then
  echo "Readable external game server certificate and private key files are required." >&2
  exit 78
fi
if [[ -z "$ca_file" || ! -f "$ca_file" || -L "$ca_file" || ! -r "$ca_file" ]]; then
  echo "A readable, regular public game server CA certificate file is required." >&2
  exit 78
fi
if ! python3 "$script_dir/check-private-file.py" "$private_key_file"; then
  echo "Secure the external game server private key; use chmod 600." >&2
  exit 78
fi
if ! command -v openssl >/dev/null 2>&1; then
  echo "OpenSSL is required to validate the game server certificate." >&2
  exit 78
fi
game_host="${ISLAND39_GAME_HOST:-island39.local}"
if [[ ! "$game_host" =~ ^[a-z0-9][a-z0-9.-]*[.][a-z]{2,}$ || "$game_host" == *..* ]]; then
  echo "Invalid game DNS name." >&2
  exit 78
fi
if [[ "$game_host" != island39.local && "$ISLAND39_API_BASE_URL" != "https://$game_host:8010" ]]; then
  echo "API and game DNS names must match." >&2
  exit 78
fi
certificate_check_dir="$(mktemp -d "${TMPDIR:-/tmp}/island39-certificate-check.XXXXXX")"
if ! openssl x509 -in "$certificate_file" -noout -checkend 0 >/dev/null 2>&1 ||
   ! openssl x509 -in "$certificate_file" -noout -ext subjectAltName 2>/dev/null |
     grep -Eo 'DNS:[^,[:space:]]+' | grep -Fxq "DNS:$game_host" ||
   ! openssl verify -purpose sslserver -verify_hostname "$game_host" \
      -CAfile "$ca_file" "$certificate_file" >/dev/null 2>&1 ||
   ! openssl x509 -in "$certificate_file" -pubkey -noout >"$certificate_check_dir/certificate.pub" 2>/dev/null ||
   ! openssl pkey -in "$private_key_file" -pubout >"$certificate_check_dir/private-key.pub" 2>/dev/null ||
   ! cmp -s "$certificate_check_dir/certificate.pub" "$certificate_check_dir/private-key.pub"; then
  rm -rf -- "$certificate_check_dir"
  echo "Game server certificate must be current, identify $game_host, and match its private key." >&2
  exit 78
fi
rm -rf -- "$certificate_check_dir"

# The public game catalog advertises this Bonjour name. On macOS, fail closed
# if the machine itself does not publish the matching LocalHostName; otherwise
# a healthy heartbeat could advertise an address that LAN clients cannot find.
if ! ISLAND39_GAME_HOST="$game_host" python3 "$script_dir/check-bonjour-host.py" "$game_host"; then
  echo "Bonjour must match $game_host before starting the game server." >&2
  exit 78
fi

if [[ -z "${ISLAND39_SERVER_EXECUTABLE:-}" || ! -x "$ISLAND39_SERVER_EXECUTABLE" ]]; then
  echo "Set ISLAND39_SERVER_EXECUTABLE to the built, executable Mac server player." >&2
  exit 78
fi

legacy_data_dir="$HOME/Library/Application Support/DefaultCompany/IslandSurvival"
if [[ -z "${ISLAND39_DATA_DIR:-}" || "$ISLAND39_DATA_DIR" != /* ]] ||
   ! python3 - "$ISLAND39_DATA_DIR" "$legacy_data_dir" <<'PY'
from pathlib import Path
import sys

server = Path(sys.argv[1]).resolve()
legacy = Path(sys.argv[2]).resolve()
try:
    server.relative_to(legacy)
    overlaps = True
except ValueError:
    try:
        legacy.relative_to(server)
        overlaps = True
    except ValueError:
        overlaps = False

if overlaps:
    raise SystemExit(1)
PY
then
  echo "Set ISLAND39_DATA_DIR to an absolute directory that does not overlap the protected legacy profile directory." >&2
  exit 78
fi

server_port="${ISLAND39_SERVER_PORT:-7777}"
if [[ ! "$server_port" =~ ^[0-9]{1,5}$ ]] || (( server_port < 1 || server_port > 65535 )); then
  echo "ISLAND39_SERVER_PORT must be an integer from 1 to 65535." >&2
  exit 78
fi
api_startup_timeout="${ISLAND39_API_STARTUP_TIMEOUT_SECONDS:-120}"
if [[ ! "$api_startup_timeout" =~ ^[0-9]{1,3}$ ]] || (( api_startup_timeout < 10 || api_startup_timeout > 600 )); then
  echo "ISLAND39_API_STARTUP_TIMEOUT_SECONDS must be an integer from 10 to 600." >&2
  exit 78
fi

if (( validate_only )); then
  echo "Dedicated server configuration is valid."
  exit 0
fi

# The config file uses ordinary assignments. Export only the settings consumed
# by the Unity process; without this, sourcing server.env does not pass them on.
export ISLAND39_DATA_DIR="${ISLAND39_DATA_DIR:-}"
export ISLAND39_STAGE_WORLD=1
if [[ -z "${ISLAND39_BIND_IPV4:-}" ]]; then
  ISLAND39_BIND_IPV4="$(python3 -c 'import socket, sys; print(socket.gethostbyname(sys.argv[1]))' "$game_host")"
fi
export ISLAND39_BIND_IPV4
export ISLAND39_SERVER_PORT="$server_port"
export ISLAND39_API_STARTUP_TIMEOUT_SECONDS="$api_startup_timeout"
export ISLAND39_REQUIRE_GAME_TICKET="1"
export ISLAND39_API_BASE_URL="${ISLAND39_API_BASE_URL:-}"
export ISLAND39_GAME_SERVER_SHARED_SECRET="${ISLAND39_GAME_SERVER_SHARED_SECRET:-}"
export ISLAND39_SERVER_CERTIFICATE_FILE="${ISLAND39_SERVER_CERTIFICATE_FILE:-}"
export ISLAND39_SERVER_PRIVATE_KEY_FILE="${ISLAND39_SERVER_PRIVATE_KEY_FILE:-}"
export ISLAND39_SERVER_CA_FILE="$ca_file"

log_dir="${ISLAND39_SERVER_LOG_DIR:-$HOME/Library/Logs/IslandSurvival}"
mkdir -p "$log_dir"
log_file="$log_dir/dedicated-server.log"

# Do not advertise/start a world process until the API's authenticated bundle
# endpoint confirms that all four validated shared snapshots are present.
python3 "$script_dir/wait_for_world.py" || exit $?

# Serialize every launch path (launchd and manual) against this server data
# directory. The advisory lock is held for the complete caffeinate/Unity
# lifetime and is released by the kernel on exit or crash.
exec python3 "$script_dir/run_locked.py" "$ISLAND39_DATA_DIR" \
  /usr/bin/caffeinate -ims "$ISLAND39_SERVER_EXECUTABLE" \
  -batchmode -nographics -logFile "$log_file" \
  -island39ServerPort "$server_port"
