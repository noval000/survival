#!/bin/bash
set -euo pipefail
umask 077

if [[ $# -ne 2 || -z "$1" || -z "$2" ]]; then
  echo "Usage: $0 UNITY_PROJECT_ROOT TRANSPORT_PKI_DIRECTORY" >&2
  exit 64
fi

if ! command -v openssl >/dev/null 2>&1; then
  echo "OpenSSL is required to validate the public Island 39 CA." >&2
  exit 69
fi

project_root="$1"
pki_dir="$2"
if [[ ! -d "$project_root" || -L "$project_root" || ! -d "$pki_dir" || -L "$pki_dir" ]]; then
  echo "Project and transport PKI paths must be existing, non-symlink directories." >&2
  exit 66
fi
project_root="$(cd -- "$project_root" && pwd -P)"
pki_dir="$(cd -- "$pki_dir" && pwd -P)"
ca_file="$pki_dir/island39-root-ca.crt.pem"
server_file="$pki_dir/island39-server.crt.pem"
destination_dir="$project_root/Assets/Resources"
destination="$destination_dir/Island39ServerCA.txt"
assets_dir="$project_root/Assets"

if [[ ! -d "$assets_dir" || -L "$assets_dir" ||
      ( -e "$destination_dir" && ( ! -d "$destination_dir" || -L "$destination_dir" ) ) ]]; then
  echo "Unity Assets and Resources must be ordinary directories inside the project." >&2
  exit 66
fi

for path in "$ca_file" "$server_file"; do
  if [[ ! -f "$path" || -L "$path" || ! -r "$path" ]]; then
    echo "Expected a readable regular certificate file: $path" >&2
    exit 66
  fi
done

if grep -Eq -- '-----BEGIN ([A-Z0-9 ]+ )?PRIVATE KEY-----' "$ca_file"; then
  echo "The CA file contains private-key material; refusing to copy it." >&2
  exit 65
fi

ca_count="$(grep -c -- '-----BEGIN CERTIFICATE-----' "$ca_file" || true)"
server_count="$(grep -c -- '-----BEGIN CERTIFICATE-----' "$server_file" || true)"
if [[ "$ca_count" != "1" || "$server_count" != "1" ]]; then
  echo "The CA and game-server files must each contain exactly one public certificate." >&2
  exit 65
fi

if ! openssl x509 -in "$ca_file" -noout >/dev/null 2>&1 || \
   ! openssl x509 -in "$server_file" -noout >/dev/null 2>&1; then
  echo "The CA and game-server files must each contain a parseable X.509 certificate." >&2
  exit 65
fi

ca_details="$(openssl x509 -in "$ca_file" -noout -text)"
if [[ "$ca_details" != *"CA:TRUE"* || "$ca_details" != *"Certificate Sign"* ]]; then
  echo "The public CA must be a CA certificate permitted to sign certificates." >&2
  exit 65
fi

if ! openssl verify -purpose sslserver -CAfile "$ca_file" -verify_hostname island39.local \
    "$server_file" >/dev/null 2>&1; then
  echo "The supplied server certificate does not chain to this CA for island39.local." >&2
  exit 65
fi

mkdir -p "$destination_dir"
if [[ -e "$destination" || -L "$destination" ]]; then
  echo "Refusing to overwrite existing Unity CA resource: $destination" >&2
  exit 73
fi

temporary="$destination_dir/.Island39ServerCA.txt.$$"
if [[ -e "$temporary" || -L "$temporary" ]]; then
  echo "Temporary CA destination already exists; refusing to replace it." >&2
  exit 73
fi
cleanup() { rm -f -- "$temporary"; }
trap cleanup EXIT
install -m 0644 -- "$ca_file" "$temporary"
# A hard link makes publication atomic and fails if another process created the
# destination after the preflight check; it cannot replace an existing asset.
ln -- "$temporary" "$destination"
rm -- "$temporary"
trap - EXIT
echo "Installed validated public Island 39 CA resource: $destination"
