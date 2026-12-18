#!/usr/bin/env python3
"""Verify that the Mac publishes the stable host name used by Island 39."""

import subprocess
import sys


EXPECTED_HOST = "island39.local"
EXPECTED_LOCAL_HOST_NAME = "island39"


def is_expected_host(host, system=None, run=subprocess.run):
    """Check macOS LocalHostName; non-macOS hosts are used only for static checks."""
    if host != EXPECTED_HOST:
        return False
    if system is None:
        system = sys.platform
    if system != "darwin":
        return True
    try:
        result = run(
            ["/usr/sbin/scutil", "--get", "LocalHostName"],
            check=False,
            capture_output=True,
            text=True,
            timeout=5,
        )
    except (OSError, subprocess.SubprocessError):
        return False
    return result.returncode == 0 and result.stdout.strip() == EXPECTED_LOCAL_HOST_NAME


def main():
    host = sys.argv[1] if len(sys.argv) == 2 else ""
    if not is_expected_host(host):
        print("Mac Bonjour LocalHostName does not match island39.local.", file=sys.stderr)
        return 78
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
