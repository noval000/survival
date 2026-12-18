import importlib.util
from pathlib import Path
import unittest
from types import SimpleNamespace

MODULE_PATH = Path(__file__).resolve().parents[1] / "tools" / "mac-island39-server" / "check-bonjour-host.py"
SPEC = importlib.util.spec_from_file_location("check_bonjour_host", MODULE_PATH)
BONJOUR_CHECK = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(BONJOUR_CHECK)
is_expected_host = BONJOUR_CHECK.is_expected_host


class BonjourHostTests(unittest.TestCase):
    def test_requires_the_catalog_hostname(self):
        self.assertFalse(is_expected_host("192.168.0.121", "darwin"))
        self.assertFalse(is_expected_host("other.local", "darwin"))

    def test_checks_macos_local_host_name(self):
        calls = []

        def run(args, **kwargs):
            calls.append((args, kwargs))
            return SimpleNamespace(returncode=0, stdout="island39\n")

        self.assertTrue(is_expected_host("island39.local", "darwin", run))
        self.assertEqual(calls[0][0], ["/usr/sbin/scutil", "--get", "LocalHostName"])
        self.assertEqual(calls[0][1]["timeout"], 5)

    def test_rejects_mismatched_or_unavailable_macos_name(self):
        mismatch = lambda *_args, **_kwargs: SimpleNamespace(returncode=0, stdout="MacBook-Pro\n")
        failure = lambda *_args, **_kwargs: SimpleNamespace(returncode=1, stdout="")

        self.assertFalse(is_expected_host("island39.local", "darwin", mismatch))
        self.assertFalse(is_expected_host("island39.local", "darwin", failure))
        self.assertFalse(is_expected_host(
            "island39.local", "darwin",
            lambda *_args, **_kwargs: (_ for _ in ()).throw(FileNotFoundError()),
        ))

    def test_static_non_macos_check_does_not_require_scutil(self):
        def unavailable(*_args, **_kwargs):
            raise AssertionError("scutil must only be invoked on macOS")

        self.assertTrue(is_expected_host("island39.local", "linux", unavailable))


if __name__ == "__main__":
    unittest.main()
