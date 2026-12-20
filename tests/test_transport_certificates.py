"""Mac transport certificate provisioning checks using temporary test keys."""
import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "mac-island39-server" / "create-transport-certificates.sh"
INSTALL_CA_SCRIPT = ROOT / "tools" / "mac-island39-server" / "install-client-ca.sh"


@unittest.skipUnless(shutil.which("openssl"), "OpenSSL is required for certificate checks")
class TransportCertificateTests(unittest.TestCase):
    def test_generates_host_certificate_and_refuses_overwrite(self):
        with tempfile.TemporaryDirectory(prefix="island39-transport-test-") as temporary:
            output = Path(temporary) / "transport-pki"
            subprocess.run(["bash", str(SCRIPT), str(output)], check=True,
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)

            ca = output / "island39-root-ca.crt.pem"
            certificate = output / "island39-server.crt.pem"
            ca_key = output / "island39-root-ca.key.pem"
            server_key = output / "island39-server.key.pem"
            self.assertEqual(os.stat(ca_key).st_mode & 0o777, 0o600)
            self.assertEqual(os.stat(server_key).st_mode & 0o777, 0o600)
            self.assertEqual(os.stat(ca).st_mode & 0o777, 0o644)
            self.assertFalse((output / "island39-server.csr.pem").exists())

            subprocess.run(["openssl", "verify", "-CAfile", str(ca), "-verify_hostname",
                            "island39.local", str(certificate)], check=True,
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            ca_details = subprocess.run(["openssl", "x509", "-in", str(ca), "-noout", "-text"],
                                        check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                                        text=True).stdout
            self.assertIn("CA:TRUE", ca_details)
            self.assertIn("Certificate Sign", ca_details)

            before = certificate.read_bytes()
            attempt = subprocess.run(["bash", str(SCRIPT), str(output)], check=False,
                                     stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(attempt.returncode, 73)
            self.assertEqual(certificate.read_bytes(), before)

            blocked = Path(temporary) / "blocked-pki"
            blocked.mkdir()
            (blocked / "island39-server.key.pem").symlink_to(blocked / "missing-key.pem")
            blocked_attempt = subprocess.run(["bash", str(SCRIPT), str(blocked)], check=False,
                                             stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(blocked_attempt.returncode, 73)
            self.assertFalse((blocked / "island39-root-ca.key.pem").exists())

    def test_installs_only_verified_public_ca_without_overwriting(self):
        with tempfile.TemporaryDirectory(prefix="island39-client-ca-test-") as temporary:
            root = Path(temporary)
            pki = root / "transport-pki"
            project = root / "UnityProject"
            (project / "Assets").mkdir(parents=True)
            subprocess.run(["bash", str(SCRIPT), str(pki)], check=True,
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)

            result = subprocess.run(["bash", str(INSTALL_CA_SCRIPT), str(project), str(pki)],
                                    check=False, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            destination = project / "Assets" / "Resources" / "Island39ServerCA.txt"
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual(destination.read_bytes(), (pki / "island39-root-ca.crt.pem").read_bytes())
            self.assertEqual(os.stat(destination).st_mode & 0o777, 0o644)

            before = destination.read_bytes()
            overwrite = subprocess.run(["bash", str(INSTALL_CA_SCRIPT), str(project), str(pki)],
                                       check=False, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(overwrite.returncode, 73)
            self.assertEqual(destination.read_bytes(), before)

    def test_rejects_non_ca_or_mismatched_server_certificate_before_copy(self):
        with tempfile.TemporaryDirectory(prefix="island39-invalid-client-ca-test-") as temporary:
            root = Path(temporary)
            pki = root / "transport-pki"
            project = root / "UnityProject"
            (project / "Assets").mkdir(parents=True)
            subprocess.run(["bash", str(SCRIPT), str(pki)], check=True,
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            ca = pki / "island39-root-ca.crt.pem"
            server = pki / "island39-server.crt.pem"
            original_ca = ca.read_bytes()
            original_server = server.read_bytes()

            ca.write_bytes(original_server)
            bad_ca = subprocess.run(["bash", str(INSTALL_CA_SCRIPT), str(project), str(pki)],
                                    check=False, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(bad_ca.returncode, 65)
            self.assertFalse((project / "Assets" / "Resources" / "Island39ServerCA.txt").exists())
            ca.write_bytes(original_ca)

            server.write_bytes(original_ca)
            bad_server = subprocess.run(["bash", str(INSTALL_CA_SCRIPT), str(project), str(pki)],
                                        check=False, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(bad_server.returncode, 65)
            self.assertFalse((project / "Assets" / "Resources" / "Island39ServerCA.txt").exists())
            server.write_bytes(original_server)

            ca.write_text(ca.read_text(encoding="ascii") + "\n" +
                          (pki / "island39-root-ca.key.pem").read_text(encoding="ascii"), encoding="ascii")
            private_material = subprocess.run(
                ["bash", str(INSTALL_CA_SCRIPT), str(project), str(pki)], check=False,
                stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
            self.assertEqual(private_material.returncode, 65)
            self.assertFalse((project / "Assets" / "Resources" / "Island39ServerCA.txt").exists())


if __name__ == "__main__":
    unittest.main()
