#!/usr/bin/env python3
"""Fail closed when a per-user secret file is not private to its owner."""

import os
import stat
import sys


def main(path):
    try:
        info = os.lstat(path)
    except OSError:
        print("Required private file is unavailable.", file=sys.stderr)
        return 1

    if (stat.S_ISLNK(info.st_mode) or not stat.S_ISREG(info.st_mode) or
            info.st_uid != os.geteuid() or stat.S_IMODE(info.st_mode) & 0o077):
        print("Private file must be a regular, non-symlink file owned by this user with mode 600 or stricter.",
              file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("Usage: check-private-file.py PATH", file=sys.stderr)
        raise SystemExit(64)
    raise SystemExit(main(sys.argv[1]))
