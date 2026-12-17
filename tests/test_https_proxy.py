"""Dependency-free checks for HTTPS enforcement at the ASGI boundary."""
import asyncio
import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "persistence"))

from https_proxy import TrustedHttpsProxyMiddleware, parse_trusted_proxy_networks


class HttpsProxyMiddlewareTests(unittest.TestCase):
    def request(self, scheme="http", client=("203.0.113.8", 5000), headers=(), path="/v2/session"):
        captured = {}

        async def app(scope, receive, send):
            captured["scheme"] = scope["scheme"]
            await send({"type": "http.response.start", "status": 200, "headers": []})
            await send({"type": "http.response.body", "body": b"ok"})

        sent = []

        async def receive():
            return {"type": "http.request", "body": b"", "more_body": False}

        async def send(message):
            sent.append(message)

        middleware = TrustedHttpsProxyMiddleware(app, "10.20.0.0/16")
        scope = {"type": "http", "scheme": scheme, "client": client,
                 "headers": list(headers), "path": path}
        asyncio.run(middleware(scope, receive, send))
        return captured, sent

    def test_plain_http_protected_route_is_rejected_before_application(self):
        for path in (
            "/v2/session",
            "/internal/v2/game-ticket/consume",
            "/internal/v2/world/Island%2039/buildings",
            "/internal/v2/world/Island%2039/resources",
        ):
            with self.subTest(path=path):
                captured, sent = self.request(path=path)
                self.assertNotIn("scheme", captured)
                self.assertEqual(sent[0]["status"], 426)
                self.assertEqual(json.loads(sent[1]["body"]), {"detail": "HTTPS required"})

    def test_untrusted_forwarded_header_cannot_claim_https(self):
        captured, sent = self.request(headers=[(b"x-forwarded-proto", b"https")])
        self.assertNotIn("scheme", captured)
        self.assertEqual(sent[0]["status"], 426)

    def test_trusted_proxy_can_forward_https(self):
        captured, sent = self.request(
            client=("10.20.1.9", 443), headers=[(b"x-forwarded-proto", b"https")])
        self.assertEqual(captured["scheme"], "https")
        self.assertEqual(sent[0]["status"], 200)

    def test_non_https_duplicate_or_chained_forwarded_values_fail_closed(self):
        cases = ([ (b"x-forwarded-proto", b"http") ],
                 [ (b"x-forwarded-proto", b"https"), (b"x-forwarded-proto", b"https") ],
                 [ (b"x-forwarded-proto", b"https, http") ])
        for headers in cases:
            with self.subTest(headers=headers):
                captured, sent = self.request(client=("10.20.1.9", 443), headers=headers)
                self.assertNotIn("scheme", captured)
                self.assertEqual(sent[0]["status"], 426)

    def test_direct_https_and_non_api_http_health_remain_available(self):
        captured, sent = self.request(scheme="https")
        self.assertEqual(captured["scheme"], "https")
        self.assertEqual(sent[0]["status"], 200)
        captured, sent = self.request(path="/health")
        self.assertEqual(captured["scheme"], "http")
        self.assertEqual(sent[0]["status"], 200)

    def test_proxy_allowlist_requires_explicit_valid_networks(self):
        self.assertEqual(len(parse_trusted_proxy_networks("10.1.2.3, 10.2.0.0/16")), 2)
        with self.assertRaises(ValueError):
            parse_trusted_proxy_networks("*")
        with self.assertRaises(ValueError):
            parse_trusted_proxy_networks("not-an-ip")


if __name__ == "__main__":
    unittest.main()
