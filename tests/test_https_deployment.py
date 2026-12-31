import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
COMPOSE = ROOT / "persistence" / "compose.yaml"
NGINX = ROOT / "persistence" / "nginx-island39.conf"


class HttpsDeploymentTests(unittest.TestCase):
    def test_api_is_private_and_tls_proxy_uses_exact_trusted_source(self):
        compose = COMPOSE.read_text(encoding="utf-8")
        api_section = re.search(r"(?ms)^  api:\n(.*?)(?=^  https:)", compose)
        self.assertIsNotNone(api_section)
        self.assertNotRegex(api_section.group(1), r"(?m)^    ports:")
        self.assertIn("TRUSTED_HTTPS_PROXY_IPS: 192.168.240.3/32", api_section.group(1))
        self.assertIn("ipv4_address: 192.168.240.2", api_section.group(1))

        proxy_section = re.search(r"(?ms)^  https:\n(.*?)(?=^networks:)", compose)
        self.assertIsNotNone(proxy_section)
        self.assertIn('"${SURVIVAL_BIND_IP:-0.0.0.0}:8010:8443"', proxy_section.group(1))
        self.assertIn("ipv4_address: 192.168.240.3", proxy_section.group(1))
        self.assertIn("ISLAND39_SERVER_CERTIFICATE_FILE", proxy_section.group(1))
        self.assertIn("ISLAND39_SERVER_PRIVATE_KEY_FILE", proxy_section.group(1))

        network = re.search(r"(?ms)^networks:\n(.*?)(?=^volumes:)", compose)
        self.assertIsNotNone(network)
        self.assertIn("subnet: 192.168.240.0/24", network.group(1))

    def test_proxy_terminates_tls_and_overwrites_forwarded_scheme(self):
        config = NGINX.read_text(encoding="utf-8")
        self.assertIn("listen 8443 ssl;", config)
        self.assertIn("server_name island39.local;", config)
        self.assertIn("ssl_protocols TLSv1.2 TLSv1.3;", config)
        self.assertIn("proxy_pass http://api:8010;", config)
        self.assertIn("proxy_set_header X-Forwarded-Proto https;", config)
        self.assertIn("proxy_set_header X-Game-Server-Key $http_x_game_server_key;", config)
        self.assertNotIn("$http_x_forwarded_proto", config)

    def test_compose_requires_private_database_and_legacy_api_secrets(self):
        compose = COMPOSE.read_text(encoding="utf-8")
        self.assertIn("POSTGRES_PASSWORD: ${ISLAND39_POSTGRES_PASSWORD:?", compose)
        self.assertIn("${ISLAND39_POSTGRES_PASSWORD:?", compose)
        self.assertIn("DEV_TOKEN: ${ISLAND39_DEV_TOKEN:?", compose)
        self.assertNotIn("local-dev-only", compose)
        self.assertNotIn("local-survival-test", compose)


if __name__ == "__main__":
    unittest.main()
