#!/bin/bash
set -euo pipefail
umask 077

if [[ $# -ne 1 || -z "$1" ]]; then
  echo "Usage: $0 OUTPUT_DIRECTORY" >&2
  exit 64
fi

if ! command -v openssl >/dev/null 2>&1; then
  echo "OpenSSL is required to create the Island 39 transport certificates." >&2
  exit 69
fi

game_host="${ISLAND39_GAME_HOST:-island39.local}"
if [[ ! "$game_host" =~ ^[a-z0-9][a-z0-9.-]*[.][a-z]{2,}$ || "$game_host" == *..* ]]; then
  echo "Invalid game DNS name" >&2
  exit 64
fi
output_dir="$1"
mkdir -p "$output_dir"
output_dir="$(cd -- "$output_dir" && pwd -P)"
ca_key="$output_dir/island39-root-ca.key.pem"
ca_certificate="$output_dir/island39-root-ca.crt.pem"
server_key="$output_dir/island39-server.key.pem"
server_csr="$output_dir/island39-server.csr.pem"
server_certificate="$output_dir/island39-server.crt.pem"
serial_file="$output_dir/island39-root-ca.srl"

for path in "$ca_key" "$ca_certificate" "$server_key" "$server_csr" "$server_certificate" "$serial_file"; do
  if [[ -e "$path" || -L "$path" ]]; then
    echo "Refusing to overwrite existing file: $path" >&2
    exit 73
  fi
done

config_file="$(mktemp "${TMPDIR:-/tmp}/island39-transport.XXXXXX")"
cleanup() {
  rm -f "$config_file" "$server_csr"
}
trap cleanup EXIT

cat > "$config_file" <<OPENSSL_CONFIG
[req]
distinguished_name = distinguished_name
prompt = no

[distinguished_name]
CN = $game_host

[root_ca]
basicConstraints = critical,CA:TRUE
keyUsage = critical,keyCertSign,cRLSign
subjectKeyIdentifier = hash
authorityKeyIdentifier = keyid:always

[server_certificate]
basicConstraints = critical,CA:FALSE
keyUsage = critical,digitalSignature,keyEncipherment
extendedKeyUsage = serverAuth
subjectAltName = @server_names
subjectKeyIdentifier = hash
authorityKeyIdentifier = keyid,issuer

[server_names]
DNS.1 = $game_host
OPENSSL_CONFIG

openssl req -x509 -newkey rsa:2048 -sha256 -nodes \
  -keyout "$ca_key" -out "$ca_certificate" -days 3650 \
  -subj "/CN=Island 39 Local Game Root CA" -config "$config_file" -extensions root_ca
chmod 600 "$ca_key"
chmod 644 "$ca_certificate"

openssl req -new -newkey rsa:2048 -sha256 -nodes \
  -keyout "$server_key" -out "$server_csr" \
  -subj "/CN=$game_host" -config "$config_file"
chmod 600 "$server_key"

openssl rand -hex 16 > "$serial_file"
openssl x509 -req -sha256 -days 825 \
  -in "$server_csr" -CA "$ca_certificate" -CAkey "$ca_key" -CAserial "$serial_file" \
  -out "$server_certificate" -extfile "$config_file" -extensions server_certificate
chmod 644 "$server_certificate"
chmod 600 "$serial_file"

openssl verify -CAfile "$ca_certificate" -verify_hostname "$game_host" "$server_certificate"
if ! openssl x509 -in "$server_certificate" -noout -checkhost "$game_host" >/dev/null; then
  echo "Generated server certificate does not cover $game_host." >&2
  exit 1
fi

echo "Created Island 39 transport certificates in: $output_dir"
echo "Public CA: $ca_certificate"
echo "Server certificate: $server_certificate"
echo "Server private key: $server_key"
echo "Private files have mode 600. Keep the root CA key offline after provisioning."
