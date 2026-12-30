"""Install the validated world exactly once, under the server's exclusive lock."""
import hashlib
import json
import os
from pathlib import Path
import tempfile

from wait_for_world import fetch_world_bundle, is_complete_bundle


def stage(root, bundle):
    if not is_complete_bundle(bundle):
        raise ValueError("Missing or incomplete server world")
    current = root / "island39-live"
    digest = hashlib.sha256(json.dumps(bundle, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    marker = {"seed": digest, "world": "Island 39"}
    files = {f"sandbox-{kind}-Island 39.json" if kind != "stations" else "stations-seed.json":
             value["payload"] for kind, value in bundle["snapshots"].items()}
    if current.is_symlink():
        raise ValueError("Linked world directories are not allowed")
    if current.exists():
        if json.loads((current / "island39-seed.json").read_text()) != marker:
            raise ValueError("Seed changed. Compare with the running world's backup before importing.")
        for name in files:
            path = current / name
            if path.is_symlink() or not path.is_file():
                raise ValueError("Incomplete world. Restore the live directory from its backup.")
        if not (current / "sandbox-player-Island 39-v1.json").is_file():
            raise ValueError("No live station profile. Check the first Unity startup log before recovery.")
        return current
    if any(root.glob("*.json*")):
        raise ValueError("Unmigrated saves already present in the server directory")
    with tempfile.TemporaryDirectory(dir=root) as scratch:
        temp = Path(scratch) / "world"
        temp.mkdir(mode=0o700)
        for name, value in {**files, "island39-seed.json": marker}.items():
            (temp / name).write_text(json.dumps(value, ensure_ascii=False, allow_nan=False), encoding="utf-8")
        temp.rename(current)
    return current


def prepare_world(root):
    bundle = fetch_world_bundle(os.environ["ISLAND39_API_BASE_URL"],
                                os.environ["ISLAND39_GAME_SERVER_SHARED_SECRET"],
                                os.environ["ISLAND39_SERVER_CA_FILE"], include_data=True)
    return stage(root, bundle)
