#!/usr/bin/env python3
"""Wait for the HTTPS API and its complete, validated Island 39 world bundle."""

import http.client
import json
import socket
import os
import ssl
import sys
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlsplit
from urllib.request import HTTPRedirectHandler, HTTPSHandler, ProxyHandler, Request, build_opener


WORLD_BUNDLE_PATH = "/internal/v2/world/Island%2039"
REQUIRED_KINDS = {"buildings", "stations", "resources", "drops"}
STATION_CAPABILITY_FLAGS = {
    "claimUpgrade1", "claimToggle1", "claimLock1", "claimPlace1", "claimTransfer1",
    "furnaceTransfer1", "boxPut1", "boxIdentity1", "boxLock1", "boxToggle1", "boxUpgrade1",
}
MAX_BUNDLE_BYTES = 40 * 1024 * 1024
REQUEST_TIMEOUT_SECONDS = 5
RETRY_INTERVAL_SECONDS = 5
LOCAL_HTTPS_PORT = 18010


class RejectRedirects(HTTPRedirectHandler):
    """Keep the server secret bound to the configured API origin."""

    def redirect_request(self, request, response, code, message, headers, new_url):
        return None


def build_request(api_base, server_key):
    parsed = urlsplit(api_base)
    if (parsed.scheme.lower() != "https" or not parsed.hostname or parsed.username is not None or
            parsed.password is not None or parsed.query or parsed.fragment or
            "\\" in api_base or any(ch.isspace() or ord(ch) < 32 for ch in api_base)):
        raise ValueError("API base URL must be an absolute HTTPS URL without credentials or query data")
    if not server_key or len(server_key) < 32:
        raise ValueError("game server key is missing or too short")
    return Request(api_base.rstrip("/") + WORLD_BUNDLE_PATH,
                   headers={"X-Game-Server-Key": server_key}, method="GET")


def is_complete_bundle(payload):
    if not isinstance(payload, dict) or payload.get("world_id") != "Island 39":
        return False
    snapshots = payload.get("snapshots")
    if not isinstance(snapshots, dict) or set(snapshots) != REQUIRED_KINDS:
        return False
    for kind, snapshot in snapshots.items():
        if not isinstance(snapshot, dict):
            return False
        revision = snapshot.get("revision")
        if isinstance(revision, bool) or not isinstance(revision, int) or revision < 1:
            return False
        value = snapshot.get("payload")
        if not isinstance(value, dict):
            return False
        # The API performs full record validation. Keep this launch preflight
        # fail-closed on each Unity loader's top-level contract as well, so an
        # empty object or a mismatched world cannot be mistaken for a ready
        # Island 39 snapshot set if the API response regresses or is corrupted.
        if kind == "buildings":
            if type(value.get("version")) is not int or value["version"] != 2 or \
                    not isinstance(value.get("pieces"), list):
                return False
        elif kind == "resources":
            if value.get("scene") != "Island 39" or not isinstance(value.get("nodes"), list):
                return False
        elif kind == "drops":
            if value.get("scene") != "Island 39" or not isinstance(value.get("drops"), list):
                return False
        elif kind == "stations":
            if not isinstance(value.get("stations"), list) or any(
                    not isinstance(value.get(flag), bool) for flag in STATION_CAPABILITY_FLAGS):
                return False
    return True


def local_bundle_bytes(request, context):
    """Connect only to our Mac's Docker port, verifying the original DNS SAN."""
    url = urlsplit(request.full_url)
    if not url.hostname.endswith(".local") or url.port != 8010 or url.path != WORLD_BUNDLE_PATH:
        raise ValueError("Unexpected local Island 39 API origin")
    # Use the logical origin for Host and SNI. No proxy lookup or redirects.
    connection = http.client.HTTPConnection(url.hostname, url.port, timeout=REQUEST_TIMEOUT_SECONDS)
    with socket.create_connection(("127.0.0.1", LOCAL_HTTPS_PORT),
                                  timeout=REQUEST_TIMEOUT_SECONDS) as raw:
        with context.wrap_socket(raw, server_hostname=url.hostname) as tls:
            connection.sock = tls
            connection.auto_open = False
            try:
                connection.request("GET", url.path, headers=dict(request.header_items()))
                with connection.getresponse() as response:
                    if response.status != 200:
                        raise HTTPError(request.full_url, response.status, "Island 39", response.headers, None)
                    return response.read(MAX_BUNDLE_BYTES + 1)
            finally:
                connection.close()


def fetch_world_bundle(api_base, server_key, ca_file, opener=None, *, include_data=False):
    request = build_request(api_base, server_key)
    context = ssl.create_default_context(cafile=ca_file)
    if opener is None and os.environ.get("ISLAND39_LOCAL_HTTPS") == "1":
        body = local_bundle_bytes(request, context)
    else:
        if opener is None:
            transport = build_opener(RejectRedirects(), HTTPSHandler(context=context), ProxyHandler({}))
            response = transport.open(request, timeout=REQUEST_TIMEOUT_SECONDS)
        else:
            response = opener(request, context=context, timeout=REQUEST_TIMEOUT_SECONDS)
        with response:
            if response.status != 200:
                return False
            body = response.read(MAX_BUNDLE_BYTES + 1)
    if len(body) > MAX_BUNDLE_BYTES:
        return False
    try:
        bundle = json.loads(body.decode("utf-8"))
        if not is_complete_bundle(bundle):
            return False
        return bundle if include_data else True
    except (UnicodeDecodeError, json.JSONDecodeError):
        return False


def wait_for_world(api_base, server_key, ca_file, timeout_seconds=120,
                   fetch=fetch_world_bundle, monotonic=time.monotonic, sleep=time.sleep):
    deadline = monotonic() + timeout_seconds
    while True:
        try:
            if fetch(api_base, server_key, ca_file):
                return True
            last_issue = "Нужны корректные снимки buildings, drops, resources и stations для Island 39."
        except HTTPError as error:
            error.close()
            last_issue = "HTTP " + str(error.code)
            if error.code in (401, 403, 426) or 300 <= error.code < 400:
                hint = ("API отклонил ключ игрового сервера." if error.code in (401, 403)
                        else "Проверьте HTTPS и конфигурацию nginx.")
                print("Island 39 —", last_issue, hint, file=sys.stderr)
                return False
        except ssl.SSLCertVerificationError:
            print("Island 39 — сертификат API не подходит для этого Mac или недействителен.", file=sys.stderr)
            return False
        except (URLError, OSError, http.client.HTTPException, ValueError) as error:
            # Never include headers, secret values or response bodies in logs.
            last_issue = type(getattr(error, "reason", error)).__name__
        remaining = deadline - monotonic()
        if remaining <= 0:
            print("Island 39 — проверка мира не пройдена.", last_issue, file=sys.stderr)
            return False
        sleep(min(RETRY_INTERVAL_SECONDS, remaining))


def main():
    api_base = os.environ.get("ISLAND39_API_BASE_URL", "")
    server_key = os.environ.get("ISLAND39_GAME_SERVER_SHARED_SECRET", "")
    ca_file = os.environ.get("ISLAND39_SERVER_CA_FILE", "")
    try:
        timeout = int(os.environ.get("ISLAND39_API_STARTUP_TIMEOUT_SECONDS", "120"))
        if timeout < 10 or timeout > 600:
            raise ValueError()
    except ValueError:
        print("ISLAND39_API_STARTUP_TIMEOUT_SECONDS must be an integer from 10 to 600.", file=sys.stderr)
        return 78

    if wait_for_world(api_base, server_key, ca_file, timeout):
        print("Persistence API and all four validated Island 39 snapshots are ready.")
        return 0
    print("Persistence API or the complete Island 39 snapshot bundle did not become ready; Dedicated Server was not started.",
          file=sys.stderr)
    return 75


if __name__ == "__main__":
    raise SystemExit(main())
