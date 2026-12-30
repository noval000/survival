#!/usr/bin/env python3
"""Run one Island 39 server process per configured data directory."""

import fcntl
import os
import stat
import subprocess
import sys
from pathlib import Path


LOCK_NAME = ".island39-server.lock"


def acquire_lock(data_dir):
    directory = Path(data_dir)
    try:
        directory.mkdir(mode=0o700, parents=True, exist_ok=True)
        directory_info = os.lstat(directory)
        if (not stat.S_ISDIR(directory_info.st_mode) or directory_info.st_uid != os.getuid() or
                directory_info.st_mode & 0o077):
            raise OSError("data directory must be a private owned directory, not a symlink")

        lock_path = directory / LOCK_NAME
        flags = os.O_CREAT | os.O_RDWR | getattr(os, "O_NOFOLLOW", 0)
        descriptor = os.open(lock_path, flags, 0o600)
        lock_info = os.fstat(descriptor)
        if (not stat.S_ISREG(lock_info.st_mode) or lock_info.st_uid != os.getuid() or
                lock_info.st_mode & 0o077):
            os.close(descriptor)
            raise OSError("server lock must be a private file owned by the current account")
        # Keep the lock alive if launchd terminates this wrapper while a child
        # server process is still shutting down.
        os.set_inheritable(descriptor, True)
        try:
            fcntl.flock(descriptor, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            os.close(descriptor)
            return None
        return descriptor
    except OSError as error:
        print("Island 39 server lock unavailable: " + str(error), file=sys.stderr)
        raise


def main(argv):
    if len(argv) < 3:
        print("Usage: run_locked.py DATA_DIRECTORY COMMAND [ARGUMENT ...]", file=sys.stderr)
        return 64
    try:
        lock = acquire_lock(argv[1])
    except OSError:
        return 73
    if lock is None:
        print("Island 39 server is already running for this data directory.", file=sys.stderr)
        return 0

    try:
        if os.environ.get("ISLAND39_STAGE_WORLD") == "1":
            from stage_world import prepare_world
            os.environ["ISLAND39_DATA_DIR"] = str(prepare_world(Path(argv[1])))
        # Keep the open descriptor and flock while the supervised process runs.
        # The OS releases it on normal exit, crash, or termination.
        return subprocess.call(argv[2:], close_fds=False)
    finally:
        os.close(lock)


if __name__ == "__main__":
    raise SystemExit(main(sys.argv))
