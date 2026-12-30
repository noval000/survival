#!/usr/bin/env python3
"""Wait for the HTTPS API and its complete, validated Island 39 world bundle."""

import json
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


def fetch_world_bundle(api_base, server_key, ca_file, opener=None, *, include_data=False):
    request = build_request(api_base, server_key)
    context = ssl.create_default_context(cafile=ca_file)
    # urllib's default opener follows redirects. This request carries the
    # private game-server key, so never allow a response to redirect it to a
    # different origin (or to a different endpoint on the same origin).
    if opener is None:
        # OpenerDirector.open() accepts timeout but not an SSL context. Attach
        # the configured trust context to the HTTPS handler when constructing
        # the opener, so the real runner uses the same CA validation as tests.
        opener = build_opener(ProxyHandler({}), RejectRedirects(), HTTPSHandler(context=context)).open
        response_context = None
    else:
        # Keep the injectable callable useful for isolated unit tests and
        # callers that provide their own context-aware transport.
        response_context = context
    if response_context is None:
        response = opener(request, timeout=REQUEST_TIMEOUT_SECONDS)
    else:
        response = opener(request, context=response_context, timeout=REQUEST_TIMEOUT_SECONDS)
    with response as response:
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
    last_issue = "API returned an incomplete or invalid snapshot bundle"
    while True:
        try:
            if fetch(api_base, server_key, ca_file):
                return True
        except HTTPError as error:
            last_issue = "API returned HTTP " + str(error.code)
        except URLError as error:
            last_issue = "API connection failed: " + str(error.reason)
        except (OSError, ssl.SSLError, ValueError) as error:
            last_issue = type(error).__name__ + ": " + str(error)
        remaining = deadline - monotonic()
        if remaining <= 0:
            print("Island 39 readiness check: " + last_issue, file=sys.stderr)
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
