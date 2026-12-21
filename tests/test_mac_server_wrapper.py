import os
import plistlib
import shutil
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
RUN_SCRIPT = ROOT / "tools" / "mac-island39-server" / "run.sh"
INSTALL_SCRIPT = ROOT / "tools" / "mac-island39-server" / "launch-agent.sh"
LOCK_RUNNER = ROOT / "tools" / "mac-island39-server" / "run_locked.py"


class MacServerWrapperTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.certificate_fixture_dir = tempfile.TemporaryDirectory(prefix="island39-wrapper-cert-fixture-")
        cls.certificate_fixture = Path(cls.certificate_fixture_dir.name) / "transport-pki"
        subprocess.run(
            ["bash", str(ROOT / "tools" / "mac-island39-server" / "create-transport-certificates.sh"),
             str(cls.certificate_fixture)],
            check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
        )
        cls.fixture_certificate = cls.certificate_fixture / "island39-server.crt.pem"
        cls.fixture_private_key = cls.certificate_fixture / "island39-server.key.pem"
        cls.fixture_ca = cls.certificate_fixture / "island39-root-ca.crt.pem"
        cls.fixture_private_key.chmod(0o600)

    @classmethod
    def tearDownClass(cls):
        cls.certificate_fixture_dir.cleanup()

    def write_config(self, temp, overrides):
        env_file = temp / "server.env"
        certificate = temp / "certificate.pem"
        private_key = temp / "private-key.pem"
        ca = temp / "ca.pem"
        shutil.copyfile(self.fixture_certificate, certificate)
        shutil.copyfile(self.fixture_private_key, private_key)
        shutil.copyfile(self.fixture_ca, ca)
        values = {
            "ISLAND39_DEDICATED_SERVER_READY": "1",
            "ISLAND39_SERVER_EXECUTABLE": "/bin/true",
            "ISLAND39_DATA_DIR": str(temp / "server-data"),
            "ISLAND39_SERVER_PORT": "7777",
            "ISLAND39_REQUIRE_GAME_TICKET": "1",
            "ISLAND39_API_BASE_URL": "https://api.example.test/persistence",
            "ISLAND39_GAME_SERVER_SHARED_SECRET": "s" * 40,
            "ISLAND39_SERVER_CERTIFICATE_FILE": str(certificate),
            "ISLAND39_SERVER_PRIVATE_KEY_FILE": str(private_key),
            "ISLAND39_SERVER_CA_FILE": str(ca),
        }
        values.update(overrides)
        lines = [f'{key}="{value}"' for key, value in values.items() if value is not None]
        env_file.write_text("\n".join(lines) + "\n", encoding="utf-8")
        env_file.chmod(0o600)
        private_key.chmod(0o600)
        return env_file

    @staticmethod
    def write_launch_agent(path, env_file):
        path.write_bytes(plistlib.dumps({
            "Label": "com.noval000.islandsurvival.server",
            "ProgramArguments": ["/bin/bash", str(RUN_SCRIPT)],
            "EnvironmentVariables": {"ISLAND39_SERVER_ENV_FILE": str(env_file)},
        }))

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

    def test_launch_agent_install_refuses_plist_symlink_without_touching_target(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-plist-link-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            protected = temp / "user-owned-file.plist"
            protected.write_text("preserve this file", encoding="utf-8")
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            plist.symlink_to(protected)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "install"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("non-regular LaunchAgent plist", result.stderr)
            self.assertTrue(plist.is_symlink())
            self.assertEqual(protected.read_text(encoding="utf-8"), "preserve this file")

    def test_launch_agent_install_refuses_unrelated_regular_plist(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-plist-file-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            plist.write_text("user-owned content", encoding="utf-8")
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "install"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("unrecognized LaunchAgent plist", result.stderr)
            self.assertEqual(plist.read_text(encoding="utf-8"), "user-owned content")

    def test_launch_agent_install_atomically_creates_and_reuses_owned_plist(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-install-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(
                "#!/bin/bash\n"
                f"echo \\\"$*\\\" >> '{calls}'\n"
                "exit 0\n",
                encoding="utf-8",
            )
            launchctl.chmod(0o755)
            plutil = bin_dir / "plutil"
            plutil.write_text("#!/bin/bash\nexit 0\n", encoding="utf-8")
            plutil.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)

            def install():
                return subprocess.run(
                    ["bash", str(INSTALL_SCRIPT), "install"], env=env,
                    text=True, capture_output=True, check=False,
                )

            first = install()
            self.assertEqual(first.returncode, 0, first.stderr)
            plist = temp / "Library" / "LaunchAgents" / "com.noval000.islandsurvival.server.plist"
            self.assertTrue(plist.is_file())
            self.assertEqual(plist.stat().st_mode & 0o777, 0o600)
            with plist.open("rb") as stream:
                installed = plistlib.load(stream)
            self.assertEqual(
                installed["EnvironmentVariables"]["PATH"],
                "/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin",
            )
            second = install()
            self.assertEqual(second.returncode, 0, second.stderr)
            self.assertEqual(calls.read_text(encoding="utf-8").count("bootstrap"), 2)

    def test_launch_agent_does_not_trace_deployment_secret_when_invoked_with_xtrace(self):
        sentinel = "launch-agent-secret-sentinel-6ce98b"
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-xtrace-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {
                "ISLAND39_GAME_SERVER_SHARED_SECRET": sentinel,
                "ISLAND39_SERVER_CERTIFICATE_FILE": str(temp / "missing-certificate.pem"),
            })
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", "-x", str(INSTALL_SCRIPT), "install"],
                env=env, text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("certificate", result.stderr)
            self.assertNotIn(sentinel, result.stdout + result.stderr)
            self.assertFalse((temp / "Library" / "LaunchAgents").exists())

    def test_server_runner_does_not_trace_deployment_secret_when_invoked_with_xtrace(self):
        sentinel = "server-runner-secret-sentinel-7bcb18"
        with tempfile.TemporaryDirectory(prefix="island39-server-runner-xtrace-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {"ISLAND39_GAME_SERVER_SHARED_SECRET": sentinel})
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", "-x", str(RUN_SCRIPT), "--validate"],
                env=env, text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("configuration is valid", result.stdout)
            self.assertNotIn(sentinel, result.stdout + result.stderr)

    def test_server_lock_prevents_concurrent_authorities_and_releases_after_exit(self):
        with tempfile.TemporaryDirectory(prefix="island39-server-lock-") as temp_dir:
            data_dir = Path(temp_dir) / "server-data"
            started = Path(temp_dir) / "first-server-started"
            child_code = (
                "from pathlib import Path; import time; "
                # Keep the first authority alive long enough for the competing
                # launch assertion even when the suite is heavily loaded.
                "Path(%r).write_text('started'); time.sleep(5)" % str(started)
            )
            command = [sys.executable, str(LOCK_RUNNER), str(data_dir), sys.executable,
                       "-c", child_code]
            first = subprocess.Popen(command, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            try:
                lock_file = data_dir / ".island39-server.lock"
                deadline = time.monotonic() + 5
                # The lock file is created immediately before flock(), so its
                # existence alone does not prove that the first process owns
                # the lock yet. Its child starts only after flock succeeds.
                while not started.exists() and time.monotonic() < deadline:
                    time.sleep(0.02)
                self.assertTrue(started.exists(), "server did not start after acquiring its singleton lock")
                self.assertTrue(lock_file.exists(), "server did not create its singleton lock")

                competing = subprocess.run(command, capture_output=True, text=True, timeout=5)
                self.assertEqual(competing.returncode, 0, competing.stderr)
                self.assertIn("already running", competing.stderr)
                self.assertIsNone(first.poll(), "the competing launch must not replace the first server")
            finally:
                first.terminate()
                first.wait(timeout=5)

            marker = Path(temp_dir) / "restarted"
            restart_command = [sys.executable, str(LOCK_RUNNER), str(data_dir), sys.executable,
                               "-c", "from pathlib import Path; Path(%r).write_text('started')" % str(marker)]
            # The first wrapper is terminated above, but its server child
            # intentionally inherited the lock descriptor. Allow that child
            # to finish its five-second lifetime plus loaded-CI scheduling
            # delay before treating a still-held lock as a regression.
            deadline = time.monotonic() + 15
            while not marker.exists() and time.monotonic() < deadline:
                restarted = subprocess.run(restart_command, capture_output=True, text=True, timeout=5)
                self.assertEqual(restarted.returncode, 0, restarted.stderr)
                if not marker.exists():
                    time.sleep(0.05)
            self.assertTrue(marker.exists(), "lock should release after the server child exits")

    def test_server_lock_refuses_symlinked_data_directory(self):
        with tempfile.TemporaryDirectory(prefix="island39-server-lock-link-") as temp_dir:
            root = Path(temp_dir)
            target = root / "target"
            target.mkdir()
            link = root / "server-data"
            link.symlink_to(target, target_is_directory=True)
            result = subprocess.run(
                [sys.executable, str(LOCK_RUNNER), str(link), sys.executable, "-c", "pass"],
                capture_output=True, text=True, timeout=5,
            )
            self.assertEqual(result.returncode, 73)
            self.assertIn("private owned directory", result.stderr)
            self.assertFalse((target / ".island39-server.lock").exists())

    def test_server_runner_passes_configured_ca_to_world_readiness_probe(self):
        runner = RUN_SCRIPT.read_text(encoding="utf-8")
        self.assertIn('export ISLAND39_SERVER_CA_FILE="$ca_file"', runner)
        self.assertIn('python3 "$script_dir/wait_for_world.py" || exit $?', runner)

    def test_launch_agent_rejects_insecure_environment_file_before_loading(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-agent-permissions-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            env_file.chmod(0o644)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "install"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("chmod 600", result.stderr)
            self.assertFalse((temp / "Library" / "LaunchAgents").exists())
            self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_refuses_when_ticket_admission_is_disabled_or_unset(self):
        for value in ("0", None):
            with self.subTest(value=value):
                result = self.run_wrapper({"ISLAND39_REQUIRE_GAME_TICKET": value})
                self.assertEqual(result.returncode, 78)
                self.assertIn("ticket admission must be explicitly enabled", result.stderr)

    def test_refuses_missing_or_untrusted_game_server_ca(self):
        missing = self.run_wrapper({"ISLAND39_SERVER_CA_FILE": None})
        self.assertEqual(missing.returncode, 78)
        self.assertIn("public game server CA", missing.stderr)

        with tempfile.TemporaryDirectory(prefix="island39-wrapper-untrusted-ca-") as temp_dir:
            temp = Path(temp_dir)
            unrelated_ca = temp / "unrelated-ca.pem"
            subprocess.run(
                ["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes",
                 "-keyout", str(temp / "unrelated-key.pem"), "-out", str(unrelated_ca),
                 "-days", "2", "-subj", "/CN=unrelated.example",
                 "-addext", "subjectAltName=DNS:unrelated.example"],
                check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
            )
            result = self.run_wrapper({"ISLAND39_SERVER_CA_FILE": str(unrelated_ca)})
            self.assertEqual(result.returncode, 78)
            self.assertIn("certificate must be current", result.stderr)

    def test_refuses_environment_file_with_group_or_other_permissions_before_loading(self):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-permissions-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            env_file.chmod(0o644)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(RUN_SCRIPT), "--validate"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("chmod 600", result.stderr)
            self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_refuses_private_key_with_group_or_other_permissions(self):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-key-permissions-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            (temp / "private-key.pem").chmod(0o640)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(RUN_SCRIPT), "--validate"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("private key", result.stderr)
            self.assertIn("chmod 600", result.stderr)
            self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_refuses_incomplete_or_insecure_admission_configuration(self):
        cases = (
            {"ISLAND39_API_BASE_URL": "http://api.example.test"},
            {"ISLAND39_API_BASE_URL": "https://"},
            {"ISLAND39_API_BASE_URL": "https://user:password@api.example.test"},
            {"ISLAND39_API_BASE_URL": "https://api.example.test/path?token=secret"},
            {"ISLAND39_API_BASE_URL": "https://api.example.test/path#fragment"},
            {"ISLAND39_API_BASE_URL": "https://api.example.test:invalid"},
            {"ISLAND39_GAME_SERVER_SHARED_SECRET": "short-secret"},
            {"ISLAND39_SERVER_CERTIFICATE_FILE": "/missing/certificate.pem"},
            {"ISLAND39_SERVER_PRIVATE_KEY_FILE": "/missing/private-key.pem"},
        )
        for overrides in cases:
            with self.subTest(overrides=overrides):
                result = self.run_wrapper(overrides)
                self.assertEqual(result.returncode, 78)
                self.assertNotIn("s" * 40, result.stdout + result.stderr)

    def test_refuses_certificate_with_wrong_private_key(self):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-cert-mismatch-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            unrelated_key = temp / "unrelated-key.pem"
            subprocess.run(["openssl", "genpkey", "-algorithm", "RSA", "-pkeyopt",
                            "rsa_keygen_bits:2048", "-out", str(unrelated_key)],
                           check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            unrelated_key.chmod(0o600)
            with env_file.open("a", encoding="utf-8") as stream:
                stream.write(f'ISLAND39_SERVER_PRIVATE_KEY_FILE="{unrelated_key}"\n')
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(["bash", str(RUN_SCRIPT), "--validate"], env=env,
                                    text=True, capture_output=True, check=False)
            self.assertEqual(result.returncode, 78)
            self.assertIn("must be current, identify island39.local, and match", result.stderr)

    def test_refuses_certificate_for_another_hostname(self):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-cert-host-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            certificate = temp / "wrong-host.pem"
            key = temp / "wrong-host-key.pem"
            subprocess.run(
                ["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes",
                 "-keyout", str(key), "-out", str(certificate), "-days", "2",
                 "-subj", "/CN=other.example.test", "-addext", "subjectAltName=DNS:other.example.test"],
                check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
            )
            key.chmod(0o600)
            with env_file.open("a", encoding="utf-8") as stream:
                stream.write(f'ISLAND39_SERVER_CERTIFICATE_FILE="{certificate}"\n')
                stream.write(f'ISLAND39_SERVER_PRIVATE_KEY_FILE="{key}"\n')
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(["bash", str(RUN_SCRIPT), "--validate"], env=env,
                                    text=True, capture_output=True, check=False)
            self.assertEqual(result.returncode, 78)
            self.assertIn("must be current, identify island39.local, and match", result.stderr)

    def test_refuses_certificate_for_hostname_with_island39_as_prefix(self):
        with tempfile.TemporaryDirectory(prefix="island39-wrapper-cert-host-prefix-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            certificate = temp / "prefix-host.pem"
            key = temp / "prefix-host-key.pem"
            subprocess.run(
                ["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes",
                 "-keyout", str(key), "-out", str(certificate), "-days", "2",
                 "-subj", "/CN=island39.local.attacker", "-addext",
                 "subjectAltName=DNS:island39.local.attacker"],
                check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
            )
            key.chmod(0o600)
            with env_file.open("a", encoding="utf-8") as stream:
                stream.write(f'ISLAND39_SERVER_CERTIFICATE_FILE="{certificate}"\n')
                stream.write(f'ISLAND39_SERVER_PRIVATE_KEY_FILE="{key}"\n')
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(["bash", str(RUN_SCRIPT), "--validate"], env=env,
                                    text=True, capture_output=True, check=False)
            self.assertEqual(result.returncode, 78)
            self.assertIn("must be current, identify island39.local, and match", result.stderr)

    def test_refuses_server_data_directory_overlapping_legacy_profile(self):
        legacy = "$HOME/Library/Application Support/DefaultCompany/IslandSurvival"
        cases = (
            legacy,
            legacy + "/DedicatedServer",
            "$HOME/Library/Application Support/DefaultCompany",
        )
        for data_dir in cases:
            with self.subTest(data_dir=data_dir):
                result = self.run_wrapper({"ISLAND39_DATA_DIR": data_dir})
                self.assertEqual(result.returncode, 78)
                self.assertIn("does not overlap", result.stderr)

    def test_allows_sibling_server_data_directory(self):
        result = self.run_wrapper({
            "ISLAND39_DATA_DIR": "$HOME/Library/Application Support/IslandSurvival/Island39Server"
        })
        self.assertEqual(result.returncode, 0, result.stderr)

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

    def test_launch_agent_start_stop_start_reloads_unloaded_job(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-cycle-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            self.write_launch_agent(agent_dir / "com.noval000.islandsurvival.server.plist", env_file)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            state = temp / "loaded"
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(
                "#!/bin/bash\n"
                f"state='{state}'\n"
                f"calls='{calls}'\n"
                "command=${1:-}; shift || true\n"
                "echo \"$command $*\" >> \"$calls\"\n"
                "case \"$command\" in\n"
                "  print) [[ -f \"$state\" ]] ;;\n"
                "  bootstrap) touch \"$state\" ;;\n"
                "  bootout) rm -f \"$state\" ;;\n"
                "  kickstart) [[ -f \"$state\" ]] ;;\n"
                "  *) exit 64 ;;\n"
                "esac\n",
                encoding="utf-8",
            )
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)

            def invoke(action):
                return subprocess.run(
                    ["bash", str(INSTALL_SCRIPT), action], env=env,
                    text=True, capture_output=True, check=False,
                )

            first_start = invoke("start")
            self.assertEqual(first_start.returncode, 0, first_start.stderr)
            self.assertTrue(state.exists())
            self.assertEqual(invoke("stop").returncode, 0)
            self.assertFalse(state.exists())
            second_start = invoke("start")
            self.assertEqual(second_start.returncode, 0, second_start.stderr)
            self.assertTrue(state.exists())
            operations = [line.split(" ", 1)[0] for line in calls.read_text(encoding="utf-8").splitlines()]
            self.assertEqual(operations.count("bootstrap"), 2)
            self.assertEqual(operations.count("kickstart"), 0)
            self.assertEqual(operations.count("bootout"), 1)

    def test_launch_agent_start_kickstarts_loaded_job(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-loaded-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            self.write_launch_agent(agent_dir / "com.noval000.islandsurvival.server.plist", env_file)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            state = temp / "loaded"
            state.touch()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(
                "#!/bin/bash\n"
                f"state='{state}'\n"
                f"calls='{calls}'\n"
                "command=${1:-}; shift || true\n"
                "echo \"$command $*\" >> \"$calls\"\n"
                "case \"$command\" in\n"
                "  print) [[ -f \"$state\" ]] ;;\n"
                "  kickstart) [[ -f \"$state\" ]] ;;\n"
                "  bootstrap) exit 1 ;;\n"
                "  *) exit 64 ;;\n"
                "esac\n",
                encoding="utf-8",
            )
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "start"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            operations = [line.split(" ", 1)[0] for line in calls.read_text(encoding="utf-8").splitlines()]
            self.assertIn("kickstart", operations)
            self.assertNotIn("bootstrap", operations)

    def test_launch_agent_start_refuses_symlink_plist_without_calling_launchctl(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-start-link-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            protected = temp / "foreign-agent.plist"
            self.write_launch_agent(protected, env_file)
            (agent_dir / "com.noval000.islandsurvival.server.plist").symlink_to(protected)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho called >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "start"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("LaunchAgent plist", result.stderr)
            self.assertFalse(calls.exists())
            self.assertTrue((agent_dir / "com.noval000.islandsurvival.server.plist").is_symlink())

    def test_launch_agent_start_refuses_unrecognized_plist_before_calling_launchctl(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-start-foreign-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            plist.write_bytes(plistlib.dumps({
                "Label": "com.attacker.unrelated",
                "ProgramArguments": ["/bin/bash", "/tmp/untrusted.sh"],
            }))
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho called >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "start"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("LaunchAgent plist", result.stderr)
            self.assertFalse(calls.exists())

    def test_launch_agent_uninstall_refuses_foreign_plist_without_calling_launchctl(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-uninstall-foreign-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            original = plistlib.dumps({
                "Label": "com.attacker.unrelated",
                "ProgramArguments": ["/bin/bash", "/tmp/untrusted.sh"],
            })
            plist.write_bytes(original)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho called >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "uninstall"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertIn("not a valid Island Survival server agent", result.stderr)
            self.assertFalse(calls.exists())
            self.assertEqual(plist.read_bytes(), original)

    def test_launch_agent_uninstall_refuses_symlink_without_touching_target(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-uninstall-link-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            protected = temp / "foreign-agent.plist"
            self.write_launch_agent(protected, env_file)
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            plist.symlink_to(protected)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho called >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "uninstall"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 78)
            self.assertFalse(calls.exists())
            self.assertTrue(plist.is_symlink())
            self.assertTrue(protected.exists())

    def test_launch_agent_uninstall_removes_only_its_valid_plist(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-uninstall-valid-") as temp_dir:
            temp = Path(temp_dir)
            env_file = self.write_config(temp, {})
            agent_dir = temp / "Library" / "LaunchAgents"
            agent_dir.mkdir(parents=True)
            plist = agent_dir / "com.noval000.islandsurvival.server.plist"
            self.write_launch_agent(plist, env_file)
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho \"$*\" >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            env["ISLAND39_SERVER_ENV_FILE"] = str(env_file)
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "uninstall"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertFalse(plist.exists())
            self.assertIn("bootout gui/", calls.read_text(encoding="utf-8"))

    def test_launch_agent_uninstall_without_plist_does_not_unload_unknown_job(self):
        with tempfile.TemporaryDirectory(prefix="island39-launch-uninstall-missing-") as temp_dir:
            temp = Path(temp_dir)
            self.write_config(temp, {})
            bin_dir = temp / "bin"
            bin_dir.mkdir()
            calls = temp / "launchctl.log"
            launchctl = bin_dir / "launchctl"
            launchctl.write_text(f"#!/bin/bash\necho called >> '{calls}'\nexit 0\n", encoding="utf-8")
            launchctl.chmod(0o755)
            env = os.environ.copy()
            env["HOME"] = str(temp)
            env["PATH"] = str(bin_dir) + os.pathsep + env["PATH"]
            result = subprocess.run(
                ["bash", str(INSTALL_SCRIPT), "uninstall"], env=env,
                text=True, capture_output=True, check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertFalse(calls.exists())


if __name__ == "__main__":
    unittest.main()
