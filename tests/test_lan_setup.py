"""Mac launch wiring, independent of Unity and a live network."""
import contextlib
import http.server
import io
import json
import ssl
import threading
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools/mac-island39-server"))
sys.path.insert(0, str(ROOT / "persistence"))
import lan
import stage_world
import wait_for_world
from game_server_status import configured_endpoint_from_environment, InvalidGameServerStatusScope
from world_snapshots import STATION_CAPABILITY_FLAGS, validate_server_world_payload


def seed():
    state = {"stations": {"stations": [], **dict.fromkeys(STATION_CAPABILITY_FLAGS, True)},
             "buildings": {"version": 2, "pieces": []},
             "resources": {"scene": "Island 39", "nodes": []},
             "drops": {"scene": "Island 39", "drops": []}}
    for name, value in state.items():
        validate_server_world_payload("Island 39", name, value)
    return {"world_id": "Island 39", "snapshots": {
        name: {"payload": value, "revision": 1} for name, value in state.items()}}


class LocalSetupTests(unittest.TestCase):
    def test_license_failure_stops_before_server_and_keeps_previous_build(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            settings = root / "ProjectSettings"
            settings.mkdir()
            (settings / "ProjectVersion.txt").write_text("m_EditorVersion: 6000.3.29f1\n")
            previous = root / "last-build.txt"
            previous.write_text("previous-server")
            stderr = io.StringIO()

            def editor(args, **kwargs):
                args[-1].write_text("[Licensing::Module] Error: Access token is unavailable\n"
                                    "[Licensing::Client] Error: Code 404\n"
                                    "No valid Unity Editor license found. Please activate your license.\n"
                                    "access_token=must-not-be-printed\n")
                return subprocess.CompletedProcess(args, 198)

            with patch.multiple(lan, HOME=root, PROJECT=root), patch.object(Path, "is_file", return_value=True), \
                    patch.object(lan.sp, "run", side_effect=editor) as run, \
                    patch.object(lan.sys, "stdin", io.StringIO()), contextlib.redirect_stderr(stderr):
                with self.assertRaises(SystemExit) as stopped:
                    lan.build()
            self.assertEqual(stopped.exception.code, 198)
            run.assert_called_once()
            self.assertEqual(previous.read_text(), "previous-server")
            for clue in ("Unity Hub", "Licenses", "Refresh", "lan.py start", "build.log"):
                self.assertIn(clue, stderr.getvalue())
            self.assertNotIn("must-not-be-printed", stderr.getvalue())
            self.assertNotIn("-executeMethod", stderr.getvalue())

    def test_hub_opens_only_on_interactive_local_license_failure(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(lan.sys, "platform", "darwin"), \
                patch.object(lan.sys, "stdin") as stdin, patch.dict(os.environ, {}, clear=True), \
                patch.object(lan.sp, "run", side_effect=OSError("Hub missing")) as launch:
            log = Path(tmp) / "build.log"
            stdin.isatty.return_value = True
            self.assertIn("Unity Hub", lan.unity_build_error(log, 198))
            launch.assert_called_once_with(["/usr/bin/open", "-a", "Unity Hub"], check=True, capture_output=True)
            launch.reset_mock()
            log.write_text("No valid Unity Editor license found.\n")
            stdin.isatty.return_value = False
            self.assertIn("Licenses", lan.unity_build_error(log, 1))
            stdin.isatty.return_value = True
            os.environ["SSH_CONNECTION"] = "remote"
            self.assertIn("Licenses", lan.unity_build_error(log, 198))
            launch.assert_not_called()

    def test_licensing_warning_does_not_hide_compiler_failure(self):
        with tempfile.TemporaryDirectory() as tmp:
            log = Path(tmp) / "build.log"
            self.assertIn("код 1", lan.unity_build_error(log, 1))
            cs_error = "Assets/_Game/Scripts/UI/MainMenu.cs(1040,17): error CS0120"
            log.write_text("[Licensing::Client] Error: Code 404\n" + (cs_error + ": sensitive-text\n") * 3)
            message = lan.unity_build_error(log, 1)
            self.assertEqual(message.count(cs_error), 1)
            self.assertNotIn("sensitive-text", message)
            self.assertNotIn("Unity Hub", message)

    def test_loopback_https_keeps_bonjour_identity_and_checks_key_and_seed(self):
        host = "island39.local"
        key = "a" * 64
        requests, names = [], []
        data = seed()

        class Api(http.server.BaseHTTPRequestHandler):
            def log_message(self, *args):
                pass

            def do_GET(self):
                requests.append((self.headers.get("Host"), self.path))
                if self.headers.get("X-Game-Server-Key") != key:
                    self.send_error(401)
                    return
                self.send_response(200)
                self.end_headers()
                self.wfile.write(json.dumps(data).encode())

        with tempfile.TemporaryDirectory() as tmp, http.server.HTTPServer(("127.0.0.1", 0), Api) as server:
            pki = Path(tmp) / "pki"
            subprocess.run(["bash", lan.HERE / "create-transport-certificates.sh", pki],
                           env=dict(os.environ, ISLAND39_GAME_HOST=host), capture_output=True, check=True)
            ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            ctx.load_cert_chain(pki / "island39-server.crt.pem", pki / "island39-server.key.pem")
            ctx.set_servername_callback(lambda sock, name, ctx: names.append(name))
            server.socket = ctx.wrap_socket(server.socket, server_side=True)
            worker = threading.Thread(target=server.serve_forever, daemon=True)
            worker.start()
            url, ca = "https://" + host + ":8010", str(pki / "island39-root-ca.crt.pem")
            overrides = dict(ISLAND39_LOCAL_HTTPS="1", HTTPS_PROXY="http://127.0.0.1:1",
                             ISLAND39_API_BASE_URL=url, ISLAND39_GAME_SERVER_SHARED_SECRET=key,
                             ISLAND39_SERVER_CA_FILE=ca)
            self.assertIn(f'"127.0.0.1:{wait_for_world.LOCAL_HTTPS_PORT}:8443"',
                          (lan.HERE / "lan.compose.yaml").read_text())
            with patch.dict(os.environ, overrides), patch.object(wait_for_world, "LOCAL_HTTPS_PORT", server.server_port):
                try:
                    self.assertTrue(wait_for_world.fetch_world_bundle(url, key, ca))
                    self.assertTrue((stage_world.prepare_world(Path(tmp)) / "stations-seed.json").is_file())
                    self.assertEqual(names, [host, host])
                    self.assertEqual(requests, [(host + ":8010", "/internal/v2/world/Island%2039")] * 2)
                    with self.assertRaises(ssl.SSLCertVerificationError):
                        wait_for_world.fetch_world_bundle("https://other.local:8010", key, ca)
                    self.assertEqual(len(requests), 2)
                    error = io.StringIO()
                    with contextlib.redirect_stderr(error):
                        self.assertFalse(wait_for_world.wait_for_world(
                            url, "b" * 64, ca, sleep=lambda _: self.fail("401 must stop immediately")))
                    self.assertIn("401", error.getvalue())
                    self.assertNotIn("b" * 64, error.getvalue())
                    del data["snapshots"]["drops"]
                    self.assertFalse(wait_for_world.fetch_world_bundle(url, key, ca))
                finally:
                    server.shutdown()
                    worker.join(2)

    def test_seed_does_not_replace_a_live_world(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            data = seed()
            live = stage_world.stage(root, data)
            profile = live / "sandbox-player-Island 39-v1.json"
            profile.write_text('{"version":1}')
            path = live / "sandbox-drops-Island 39.json"
            path.write_text('{"drops":["saved"]}')
            self.assertEqual(stage_world.stage(root, data), live)
            self.assertEqual(json.loads(path.read_text())["drops"], ["saved"])
            changed = seed()
            changed["snapshots"]["drops"]["revision"] = 2
            with self.assertRaises(ValueError):
                stage_world.stage(root, changed)
            profile.unlink()
            with self.assertRaises(ValueError):
                stage_world.stage(root, data)
            del data["snapshots"]["resources"]
            with self.assertRaises(ValueError):
                stage_world.stage(root, data)

    def test_only_mac_bonjour_name_with_lan_address(self):
        with patch.object(lan, "output", side_effect=["Hardware Port: Wi-Fi\nDevice: en0", "192.168.3.4", "Noval"]), \
             patch.object(lan.socket, "gethostbyname_ex", return_value=("noval.local", [], ["192.168.3.4"])):
            self.assertEqual(lan.lan_address(), ("noval.local", "192.168.3.4"))
        with patch.object(lan, "output", side_effect=["Hardware Port: Wi-Fi\nDevice: en0", "203.0.113.1", "Noval"]):
            with self.assertRaises(SystemExit):
                lan.lan_address()
        for host in ("noval.local", "example.com", "10.0.1.1", "bad..local"):
            with patch.dict(os.environ, {"ISLAND39_GAME_HOST": host}):
                if host == "noval.local":
                    self.assertEqual(configured_endpoint_from_environment()["host"], host)
                else:
                    with self.assertRaises(InvalidGameServerStatusScope):
                        configured_endpoint_from_environment()

    def test_local_ca_and_runner_reuse_only_public_material(self):
        with tempfile.TemporaryDirectory() as tmp:
            home = Path(tmp)
            with patch.multiple(lan, HOME=home, PROJECT=home / "unity", PKI=home / "pki"):
                host = "noval-mac.local"
                keys = lan.private_config(host)
                self.assertEqual(keys, lan.private_config(host))
                config = lan.provision(host, "192.168.0.51", keys)
                public = (lan.PROJECT / "Assets/Resources")
                self.assertEqual(len(list(public.iterdir())), 3)
                self.assertEqual((public / "Island39OnlineHost.txt").read_text().strip(), host)
                for asset in public.iterdir():
                    self.assertNotIn("PRIVATE KEY", asset.read_text())
                self.assertEqual(config["SURVIVAL_BIND_IP"], "192.168.0.51")
                launch = home / "server.env"
                launch.write_text("ISLAND39_SERVER_EXECUTABLE=/bin/true\n"
                                  "ISLAND39_REQUIRE_GAME_TICKET=1\nISLAND39_DEDICATED_SERVER_READY=1\n")
                launch.chmod(0o600)
                env = dict(os.environ, **config, ISLAND39_SERVER_ENV_FILE=str(launch),
                           ISLAND39_GAME_SERVER_SHARED_SECRET=keys["GAME_SERVER_SHARED_SECRET"],
                           ISLAND39_DATA_DIR=str(home / "data"), ISLAND39_API_BASE_URL="https://" + host + ":8010")
                if sys.platform != "darwin":
                    subprocess.run(["bash", lan.HERE / "run.sh", "--validate"], env=env, check=True)
