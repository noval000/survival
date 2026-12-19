#!/usr/bin/env python3
"""Read-only metadata audit for the legacy Island 39 save directory."""

import argparse
import hashlib
import json
import os
import stat
import sys
import math
import struct
import uuid
from pathlib import Path


WORLD_FILES = (
    "buildings-Island 39.json",
    "resources-Island 39.json",
    "drops-Island 39.json",
)
STATION_KINDS = {4, 5, 8, 9, 14}
BUILDING_MAX_HEALTH = (50, 250, 500, 1000, 2000)
MAX_UNITY_FLOAT = 3.4028234663852886e38
MAX_SNAPSHOT_BYTES = 120_000
MAX_PROFILE_FILE_BYTES = 8 * 1024 * 1024


def _validate_buildings(document):
    """Mirror the migration and Unity restore checks without modifying the save."""
    errors = []
    if not isinstance(document, dict):
        return ["root must be an object"], {}

    version = document.get("version")
    if type(version) is not int or version not in (1, 2):
        errors.append("version must be integer 1 or 2")
    pieces = document.get("pieces")
    if not isinstance(pieces, list):
        errors.append("pieces must be an array")
        return errors, {}

    if len(pieces) > 2000:
        errors.append("pieces exceeds the Unity limit")
    keys = set()
    for piece in pieces:
        if not isinstance(piece, dict):
            errors.append("pieces must contain objects")
            break

        kind, rotation, position = piece.get("kind"), piece.get("rotation"), piece.get("position")
        tier = 1 if version == 1 else piece.get("tier", 1)
        health = 250 if version == 1 else piece.get("health", 250)
        decay = 0 if version == 1 else piece.get("decayFraction", 0)
        opened = piece.get("open", False)
        if type(kind) is not int or not 0 <= kind < 5 or type(rotation) is not int or not 0 <= rotation <= 3 or \
                type(tier) is not int or not 0 <= tier < len(BUILDING_MAX_HEALTH) or \
                type(health) is not int or not 1 <= health <= BUILDING_MAX_HEALTH[tier] or \
                isinstance(decay, bool) or not isinstance(decay, (int, float)) or \
                not math.isfinite(decay) or not 0 <= decay < 1 or not isinstance(opened, bool) or \
                (opened and kind != 3) or not isinstance(position, dict):
            errors.append("building parameters are invalid")
            break

        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    not math.isfinite(value) or abs(value) > MAX_UNITY_FLOAT:
                errors.append("building position is invalid")
                break
            try:
                coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError:
                errors.append("building position is outside Unity range")
                break
            if not math.isfinite(coordinate):
                errors.append("building position is outside Unity range")
                break
            coordinates.append(coordinate)
        if errors:
            break
        if sum(value * value for value in coordinates) > MAX_UNITY_FLOAT:
            errors.append("building position is outside Unity range")
            break

        key = (kind, rotation, *(f"{value:.2f}" for value in coordinates))
        if key in keys:
            errors.append("building keys must be unique")
            break
        keys.add(key)

        lock_data = piece.get("lockData")
        if lock_data is not None:
            if not isinstance(lock_data, dict):
                errors.append("door lock data is invalid")
                break
            owner = lock_data.get("owner")
            if owner is not None and not isinstance(owner, str):
                errors.append("door lock owner is invalid")
                break
            if owner and (kind != 3 or not owner.strip() or type(lock_data.get("tier", 1)) is not int or
                          not 1 <= lock_data.get("tier", 1) <= 3):
                errors.append("door lock data is invalid")
                break

    return errors, {"pieces": len(pieces)}


def _validate_stations(stations):
    errors = []
    if not isinstance(stations, list):
        return ["stations must be an array"]
    if len(stations) > 500:
        errors.append("stations exceeds the Unity limit")
    keys = set()
    for item in stations:
        if not isinstance(item, dict):
            errors.append("stations must contain objects")
            break
        kind, position, yaw = item.get("kind"), item.get("position"), item.get("yaw")
        if type(kind) is not int or kind not in STATION_KINDS or not isinstance(position, dict):
            errors.append("station type or transform is invalid")
            break
        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    not math.isfinite(value) or abs(value) > 100_000:
                errors.append("station position is invalid")
                break
            try:
                coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError:
                errors.append("station position is outside Unity range")
                break
            if not math.isfinite(coordinate) or abs(coordinate) > 100_000:
                errors.append("station position is outside Unity range")
                break
            coordinates.append(coordinate)
        if errors:
            break
        if isinstance(yaw, bool) or not isinstance(yaw, (int, float)) or \
                not math.isfinite(yaw) or abs(yaw) > 360_000:
            errors.append("station rotation is invalid")
            break
        try:
            unity_yaw = struct.unpack("<f", struct.pack("<f", float(yaw)))[0]
        except OverflowError:
            errors.append("station rotation is outside Unity range")
            break
        if not math.isfinite(unity_yaw) or abs(unity_yaw) > 360_000:
            errors.append("station rotation is outside Unity range")
            break
        key = (kind, *(f"{coordinate:.2f}" for coordinate in coordinates))
        if key in keys:
            errors.append("station keys must be unique")
            break
        keys.add(key)
    return errors


def _validate_drop_rotation(rotation):
    if not isinstance(rotation, dict):
        return False
    components = []
    for axis in ("x", "y", "z", "w"):
        value = rotation.get(axis)
        if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                abs(value) > 3.4028234663852886e38 or not math.isfinite(value):
            return False
        try:
            component = struct.unpack("<f", struct.pack("<f", float(value)))[0]
        except OverflowError:
            return False
        if not math.isfinite(component):
            return False
        components.append(component)
    magnitude_squared = sum(component * component for component in components)
    return math.isfinite(magnitude_squared) and 0.25 <= magnitude_squared <= 4.0


def _validate_document(name: str, document) -> dict:
    """Check only the stable shape needed before migration; never emit save values."""
    errors = []
    counts = {}
    revision = None

    def require(condition: bool, message: str) -> None:
        if not condition:
            errors.append(message)

    if name.startswith("buildings-"):
        building_errors, counts = _validate_buildings(document)
        errors.extend(building_errors)
    elif name.startswith("resources-"):
        require(isinstance(document, dict), "root must be an object")
        if isinstance(document, dict):
            require(document.get("scene") == "Island 39", "scene must be Island 39")
            nodes = document.get("nodes")
            require(isinstance(nodes, list), "nodes must be an array")
            if isinstance(nodes, list):
                counts["nodes"] = len(nodes)
                seen_ids = set()
                for item in nodes:
                    if not isinstance(item, dict):
                        errors.append("nodes must contain objects")
                        break
                    if not isinstance(item.get("id"), str) or not item["id"].strip():
                        errors.append("node id is missing")
                        break
                    if item["id"] in seen_ids:
                        errors.append("node ids must be unique")
                        break
                    seen_ids.add(item["id"])
                    if type(item.get("remaining")) is not int or not 0 <= item["remaining"] < (1 << 31) or \
                            type(item.get("respawnAt")) is not int or not 0 <= item["respawnAt"] < (1 << 63) or \
                            (item["remaining"] == 0) != (item["respawnAt"] > 0):
                        errors.append("node counters are invalid")
                        break
    elif name.startswith("drops-"):
        require(isinstance(document, dict), "root must be an object")
        if isinstance(document, dict):
            require(document.get("scene") == "Island 39", "scene must be Island 39")
            drops = document.get("drops")
            require(isinstance(drops, list), "drops must be an array")
            if isinstance(drops, list):
                counts["drops"] = len(drops)
                required = ("id", "kind", "count", "durability", "expiresAt", "position", "rotation")
                seen_ids = set()
                for item in drops:
                    if not isinstance(item, dict):
                        errors.append("drops must contain objects")
                        break
                    if any(field not in item for field in required):
                        errors.append("drop record is incomplete")
                        break
                    if not isinstance(item["id"], str) or type(item["kind"]) is not int or \
                            type(item["count"]) is not int or type(item["durability"]) is not int or \
                            type(item["expiresAt"]) is not int:
                        errors.append("drop record has invalid field types")
                        break
                    try:
                        if len(item["id"]) != 32 or uuid.UUID(hex=item["id"]).int == 0:
                            raise ValueError()
                    except ValueError:
                        errors.append("drop id must be a non-empty 32-character GUID")
                        break
                    if not 0 <= item["kind"] <= 21 or not 1 <= item["count"] <= 1000 or \
                            not -(1 << 31) <= item["durability"] < (1 << 31) or \
                            not 0 < item["expiresAt"] < (1 << 63):
                        errors.append("drop type, stack size or expiry is invalid")
                        break
                    position = item["position"]
                    if not isinstance(position, dict):
                        errors.append("drop transform is invalid")
                        break
                    if not _validate_drop_rotation(item["rotation"]):
                        errors.append("drop transform is invalid")
                        break
                    coordinates = []
                    for axis in ("x", "y", "z"):
                        value = position.get(axis)
                        if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                                not math.isfinite(value) or abs(value) > 3.4028234663852886e38:
                            errors.append("drop position is invalid")
                            break
                        try:
                            coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
                        except OverflowError:
                            errors.append("drop position is outside Unity range")
                            break
                        if not math.isfinite(coordinate):
                            errors.append("drop position is outside Unity range")
                            break
                        coordinates.append(coordinate)
                    if errors:
                        break
                    if sum(value * value for value in coordinates) > 3.4028234663852886e38:
                        errors.append("drop position is outside Unity range")
                        break
                    normalized_id = item["id"].casefold() if isinstance(item["id"], str) else ""
                    if not normalized_id or normalized_id in seen_ids:
                        errors.append("drop ids must be present and unique")
                        break
                    seen_ids.add(normalized_id)
            for key in ("retired", "pickups"):
                if key in document:
                    require(isinstance(document[key], list), f"{key} must be an array")
                    if isinstance(document[key], list):
                        counts[key] = len(document[key])
    elif name.startswith(("player", "sandbox-player")):
        require(isinstance(document, dict), "root must be an object")
        if isinstance(document, dict):
            require(document.get("version") == 1, "version must be 1")
            for key in ("kinds", "counts", "durability"):
                require(isinstance(document.get(key), list), f"{key} must be an array")
            inventory = (document.get("kinds"), document.get("counts"), document.get("durability"))
            if all(isinstance(value, list) for value in inventory):
                require(len({len(value) for value in inventory}) == 1, "inventory arrays have different lengths")
                counts["inventory_slots"] = len(inventory[0])
            stations = document.get("stations")
            if stations is not None:
                counts["stations"] = len(stations) if isinstance(stations, list) else 0
                errors.extend(_validate_stations(stations))
            revision = document.get("profileRevision")
            require(type(revision) is int and revision >= 0, "profileRevision is invalid")
    else:
        return {"checked": False}

    return {"checked": True, "valid": not errors, "errors": errors,
            "counts": counts, **({"profileRevision": revision} if revision is not None else {})}


def _file_metadata(path: Path) -> dict:
    try:
        before = path.lstat()
    except FileNotFoundError:
        return {"name": path.name, "present": False}

    if not stat.S_ISREG(before.st_mode):
        return {"name": path.name, "present": True, "type": "symlink" if stat.S_ISLNK(before.st_mode) else "non-regular"}

    # Match the guarded migration tool's input limits. The audit runs against
    # user-owned files on Mac; never let a malformed save make it read an
    # unbounded amount of data into memory.
    base_name = path.name.removesuffix(".bak")
    limit = MAX_PROFILE_FILE_BYTES if base_name.startswith(("player", "sandbox-player")) else MAX_SNAPSHOT_BYTES
    if before.st_size > limit:
        return {"name": path.name, "present": True, "bytes": before.st_size,
                "error": f"file exceeds audit limit ({limit} bytes)"}

    try:
        descriptor = os.open(path, os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0))
        with os.fdopen(descriptor, "rb") as source:
            contents = source.read(limit + 1)
            opened = os.fstat(source.fileno())
        after = path.lstat()
    except OSError as error:
        return {"name": path.name, "present": True, "error": type(error).__name__}

    signature = lambda info: (info.st_dev, info.st_ino, info.st_size, info.st_mtime_ns)
    stable = signature(before) == signature(opened) == signature(after)
    result = {
        "name": path.name,
        "present": True,
        "bytes": before.st_size,
        "stable_during_read": stable,
    }
    if not stable:
        result["error"] = "file changed while being read; stop the game and repeat audit"
        return result
    if len(contents) > limit:
        result["error"] = f"file exceeds audit limit ({limit} bytes)"
        return result
    result["sha256"] = hashlib.sha256(contents).hexdigest()

    try:
        document = json.loads(contents.decode("utf-8"))
        result["json"] = "valid"
        result["root_type"] = type(document).__name__
        validation = _validate_document(path.name.removesuffix(".bak"), document)
        if validation.get("checked"):
            result["schema_validation"] = validation
        if isinstance(document, dict):
            result["top_level_keys"] = sorted(str(key) for key in document.keys())
            for key in ("version", "revision", "profileRevision", "world_id", "worldId"):
                value = document.get(key)
                if isinstance(value, (str, int, float, bool)) or value is None:
                    if key.lower() in ("world_id", "worldid"):
                        continue
                    result[key] = value
            result["top_level_counts"] = {
                str(key): len(value)
                for key, value in document.items()
                if isinstance(value, (list, dict))
            }
        elif isinstance(document, list):
            result["item_count"] = len(document)
        else:
            result["json"] = "valid, unexpected root"
    except (UnicodeDecodeError, json.JSONDecodeError):
        result["json"] = "invalid"
    except OSError as error:
        result["json"] = "unreadable"
        result["json_error"] = type(error).__name__
    return result


def audit(directory: Path) -> dict:
    if not directory.is_dir():
        raise ValueError("save directory does not exist or is not a directory")

    worlds = []
    for name in WORLD_FILES:
        worlds.append({"snapshot": _file_metadata(directory / name), "backup": _file_metadata(directory / (name + ".bak"))})

    profiles = []
    for path in sorted(directory.glob("player*.json")) + sorted(directory.glob("sandbox-player*.json")):
        if path.name in WORLD_FILES or path.name.endswith(".bak"):
            continue
        profile = _file_metadata(path)
        if profile.get("present"):
            profiles.append({"snapshot": profile, "backup": _file_metadata(Path(str(path) + ".bak"))})

    return {
        "audit": "Island 39 legacy save metadata; read-only",
        "directory": str(directory),
        "world_snapshots": worlds,
        "profile_candidates": profiles,
        "note": "Profile files may contain private inventory data; only metadata, schema keys and collection counts are emitted.",
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "directory",
        nargs="?",
        default=str(Path.home() / "Library/Application Support/DefaultCompany/IslandSurvival"),
        help="legacy save directory (default: Unity macOS Application Support path)",
    )
    args = parser.parse_args()
    try:
        result = audit(Path(args.directory).expanduser())
    except ValueError as error:
        print(f"audit failed: {error}", file=sys.stderr)
        return 2
    print(json.dumps(result, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
