import os
import subprocess
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
RUN_SCRIPT = ROOT / "tools" / "mac-island39-server" / "run.sh"
INSTALL_SCRIPT = ROOT / "tools" / "mac-island39-server" / "launch-agent.sh"


class MacServerWrapperTests(unittest.TestCase):
    def write_config(self, temp, overrides):
        env_file = temp / "server.env"
        values = {
            "ISLAND39_DEDICATED_SERVER_READY": "1",
            "ISLAND39_SERVER_EXECUTABLE": "/bin/true",
            "ISLAND39_DATA_DIR": str(temp / "server-data"),
            "ISLAND39_SERVER_PORT": "7777",
            "ISLAND39_REQUIRE_GAME_TICKET": "1",
            "ISLAND39_API_BASE_URL": "https://api.example.test/persistence",
            "ISLAND39_GAME_SERVER_SHARED_SECRET": "s" * 40,
            "ISLAND39_SERVER_CERTIFICATE_FILE": str(temp / "certificate.pem"),
            "ISLAND39_SERVER_PRIVATE_KEY_FILE": str(temp / "private-key.pem"),
        }
        values.update(overrides)
        lines = [f'{key}="{value}"' for key, value in values.items() if value is not None]
        env_file.write_text("\n".join(lines) + "\n", encoding="utf-8")
        (temp / "certificate.pem").write_text("certificate", encoding="utf-8")
        (temp / "private-key.pem").write_text("private-key", encoding="utf-8")
        return env_file

    def run_wrapper(self, overrides):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, overrides)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            return subprocess.run(
                ["bash", str(RUN_SCRIPT), "--validate"],
                env=env,
                text=True,
                capture_output=True,
                check=False,
            )

    def test_launch_agent_rejects_bad_runtime_config_before_writing_plist(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {"ISLAND39_SERVER_CERTIFICATE_FILE": str(temp / "missing.pem")})
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "install"],
                env=env,
                text=True,
                capture_output=True,
                check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("certificate", result.stderr)
            self.assertFalse((temp / "Library" / "LaunchAgents").exists())
            self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_refuses_when_ticket_admission_is_disabled_or_unset(self):
        for value in ("0", None):
            with self.subTest(value=value):
                result = self.run_wrapper({"ISLAND39_REQUIRE_GAME_TICKET": value})
                self.assertEqual(result.returncode, 78)
                self.assertIn("ticket admission must be explicitly enabled", result.stderr)

    def test_refuses_incomplete_or_insecure_admission_configuration(self):
        cases = (
            {"ISLAND39_API_BASE_URL": "http://api.example.test"},
            {"ISLAND39_GAME_SERVER_SHARED_SECRET": "short-secret"},
            {"ISLAND39_SERVER_CERTIFICATE_FILE": "/missing/certificate.pem"},
            {"ISLAND39_SERVER_PRIVATE_KEY_FILE": "/missing/private-key.pem"},
        )
        for overrides in cases:
            with self.subTest(overrides=overrides):
                result = self.run_wrapper(overrides)
                self.assertEqual(result.returncode, 78)
                self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_valid_configuration_preflight_does_not_start_or_log_secrets(self):
        result = self.run_wrapper({})
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("configuration is valid", result.stdout)
        self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_rejects_unexpected_arguments(self):
        result = subprocess.run(
            ["bash", str(RUN_SCRIPT), "--unknown"],
            text=True,
            capture_output=True,
            check=False,
        )
        self.assertEqual(result.returncode, 64)
        self.assertIn("Usage:", result.stderr)


if __name__ == "__main__":
    unittest.main()
