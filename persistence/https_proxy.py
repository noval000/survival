"""Fail-closed HTTPS enforcement for API routes behind an explicit TLS proxy."""
import ipaddress
import json


PROTECTED_PREFIXES = ("/v2/", "/internal/v2/")


def parse_trusted_proxy_networks(value):
    """Parse an explicit comma-separated IP/CIDR allowlist; wildcard trust is rejected."""
    networks = []
    for entry in (value or "").split(","):
        entry = entry.strip()
        if not entry:
            continue
        if entry == "*":
            raise ValueError("Wildcard HTTPS proxy trust is not allowed")
        networks.append(ipaddress.ip_network(entry, strict=False))
    return tuple(networks)


class TrustedHttpsProxyMiddleware:
    """Trust X-Forwarded-Proto only from configured proxy IP ranges.

    Protected API routes reject plain HTTP before FastAPI parses credentials or
    evaluates route dependencies. Forwarded values must be a single exact HTTPS
    value; comma-separated and duplicate headers are treated as untrusted.
    """

    def __init__(self, app, trusted_proxy_cidrs=""):
        self.app = app
        self.trusted_networks = parse_trusted_proxy_networks(trusted_proxy_cidrs)

    def _is_trusted_proxy(self, client):
        if not client or not client[0]:
            return False
        try:
            address = ipaddress.ip_address(client[0].split("%", 1)[0])
        except ValueError:
            return False
        return any(address.version == network.version and address in network
                   for network in self.trusted_networks)

    @staticmethod
    def _forwarded_https(headers):
        values = [value for name, value in headers if name.lower() == b"x-forwarded-proto"]
        return len(values) == 1 and values[0].strip().lower() == b"https"

    async def __call__(self, scope, receive, send):
        if scope["type"] != "http":
            await self.app(scope, receive, send)
            return

        request_scope = scope
        if (scope.get("scheme") != "https" and self._is_trusted_proxy(scope.get("client")) and
                self._forwarded_https(scope.get("headers", ()))):
            request_scope = dict(scope)
            request_scope["scheme"] = "https"

        path = request_scope.get("path", "")
        if (path.startswith(PROTECTED_PREFIXES) and request_scope.get("scheme") != "https"):
            body = json.dumps({"detail": "HTTPS required"}).encode("utf-8")
            await send({"type": "http.response.start", "status": 426,
                        "headers": [(b"content-type", b"application/json"),
                                    (b"content-length", str(len(body)).encode("ascii"))]})
            await send({"type": "http.response.body", "body": body})
            return

        async def send_private(message):
            if message["type"] == "http.response.start":
                headers = [(k, v) for k, v in message.get("headers", ()) if k.lower() != b"cache-control"]
                message = dict(message, headers=headers + [(b"cache-control", b"no-store")])
            await send(message)

        await self.app(request_scope, receive, send_private if path.startswith(PROTECTED_PREFIXES) else send)
