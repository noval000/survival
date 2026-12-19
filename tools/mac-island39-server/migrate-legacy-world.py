#!/usr/bin/env python3
"""Safely stage and optionally import the existing Island 39 legacy world."""

from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import shutil
import stat
import ssl
import struct
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path

MAX_SNAPSHOT_BYTES = 120_000
MAX_PROFILE_FILE_BYTES = 8 * 1024 * 1024
WORLD_SOURCES = {
    "buildings": "buildings-Island 39.json",
    "resources": "resources-Island 39.json",
    "drops": "drops-Island 39.json",
}
STATION_KINDS = {4, 5, 8, 9, 14}


class MigrationError(Exception):
    pass


class RejectRedirects(urllib.request.HTTPRedirectHandler):
    """Keep the private migration key bound to the configured HTTPS origin."""

    def redirect_request(self, request, response, code, message, headers, new_url):
        return None


def _normalize_buildings(payload: dict) -> dict:
    """Convert the supported legacy v1 defaults into the v2 LAN snapshot shape."""
    version = payload.get("version")
    pieces = payload.get("pieces")
    if type(version) is not int or version not in (1, 2) or not isinstance(pieces, list) or \
            len(pieces) > 2000:
        raise MigrationError("Снимок построек имеет неверную версию, размер или схему")

    occupied = set()
    max_health = (50, 250, 500, 1000, 2000)
    max_float = 3.4028234663852886e38
    for piece in pieces:
        if not isinstance(piece, dict):
            raise MigrationError("Снимок построек содержит неверную запись")
        # HouseBuilder.CreateBuilding(record, legacy: true) ignores legacy v1
        # tier/health/decay values and creates tier 1 at 250 health.
        if version == 1:
            piece["tier"], piece["health"], piece["decayFraction"] = 1, 250, 0
        else:
            piece.setdefault("tier", 1)
            piece.setdefault("health", 250)
            piece.setdefault("decayFraction", 0)
        piece.setdefault("open", False)

        kind, rotation = piece.get("kind"), piece.get("rotation")
        tier, health = piece.get("tier"), piece.get("health")
        decay = piece.get("decayFraction")
        position = piece.get("position")
        if type(kind) is not int or not 0 <= kind < 5 or type(rotation) is not int or not 0 <= rotation <= 3 or \
                type(tier) is not int or not 0 <= tier < len(max_health) or \
                type(health) is not int or not 1 <= health <= max_health[tier] or \
                isinstance(decay, bool) or not isinstance(decay, (int, float)) or \
                not 0 <= decay < 1 or not math.isfinite(decay) or not isinstance(piece.get("open"), bool) or \
                (piece["open"] and kind != 3) or not isinstance(position, dict):
            raise MigrationError("Снимок построек содержит недопустимые параметры записи")
        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    abs(value) > max_float or not math.isfinite(value):
                raise MigrationError("Снимок построек содержит недопустимые координаты")
            try:
                unity_value = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError as error:
                raise MigrationError("Снимок построек содержит координаты вне диапазона Unity") from error
            if not math.isfinite(unity_value):
                raise MigrationError("Снимок построек содержит координаты вне диапазона Unity")
            coordinates.append(unity_value)
        if sum(value * value for value in coordinates) > max_float:
            raise MigrationError("Снимок построек содержит координаты вне диапазона Unity")
        key = (kind, rotation, *(f"{value:.2f}" for value in coordinates))
        if key in occupied:
            raise MigrationError("Снимок построек содержит совпадающие ключи LAN-построек")
        occupied.add(key)

        lock_data = piece.get("lockData")
        if lock_data is not None:
            if not isinstance(lock_data, dict):
                raise MigrationError("Снимок построек содержит неверную блокировку двери")
            owner = lock_data.get("owner")
            if owner is not None and not isinstance(owner, str):
                raise MigrationError("Снимок построек содержит неверного владельца двери")
            if owner and (kind != 3 or not owner.strip() or type(lock_data.get("tier", 1)) is not int or
                          not 1 <= lock_data.get("tier", 1) <= 3):
                raise MigrationError("Снимок построек содержит недопустимую блокировку двери")

    # The server's network validator and clients' initial-sync receiver accept
    # only v2. Keep the legacy source unchanged; normalize only the staged JSON.
    payload["version"] = 2
    return payload


def _read_regular(path: Path, limit: int = MAX_SNAPSHOT_BYTES) -> tuple[bytes, dict]:
    before = path.lstat()
    if not stat.S_ISREG(before.st_mode):
        raise MigrationError(f"Источник должен быть обычным файлом: {path.name}")
    fd = os.open(path, os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0))
    with os.fdopen(fd, "rb") as stream:
        content = stream.read(limit + 1)
        opened = os.fstat(stream.fileno())
    after = path.lstat()
    signature = lambda item: (item.st_dev, item.st_ino, item.st_size, item.st_mtime_ns)
    if signature(before) != signature(opened) or signature(before) != signature(after):
        raise MigrationError(f"Файл изменился во время чтения: {path.name}")
    if len(content) > limit:
        raise MigrationError(f"Файл превышает лимит {limit} байт: {path.name}")
    return content, {"name": path.name, "bytes": len(content), "sha256": hashlib.sha256(content).hexdigest()}


def _json(content: bytes, name: str) -> dict:
    try:
        value = json.loads(content.decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as error:
        raise MigrationError(f"Некорректный JSON: {name}") from error
    if not isinstance(value, dict):
        raise MigrationError(f"Корень снимка должен быть объектом: {name}")
    return value


def _validate_drop_rotation(rotation: dict) -> None:
    if not isinstance(rotation, dict):
        raise MigrationError("Снимок предметов содержит неверный поворот")
    values = []
    for axis in ("x", "y", "z", "w"):
        value = rotation.get(axis)
        if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                abs(value) > 3.4028234663852886e38 or not math.isfinite(value):
            raise MigrationError("Снимок предметов содержит недопустимый поворот")
        try:
            component = struct.unpack("<f", struct.pack("<f", float(value)))[0]
        except OverflowError as error:
            raise MigrationError("Снимок предметов содержит поворот вне диапазона Unity") from error
        if not math.isfinite(component):
            raise MigrationError("Снимок предметов содержит поворот вне диапазона Unity")
        values.append(component)
    magnitude_squared = sum(value * value for value in values)
    if not math.isfinite(magnitude_squared) or not 0.25 <= magnitude_squared <= 4.0:
        raise MigrationError("Снимок предметов содержит нулевой или недопустимый поворот")


def _validate_snapshots(snapshots: dict) -> None:
    if set(snapshots) != {"buildings", "resources", "drops", "stations"}:
        raise MigrationError("Нужны ровно четыре снимка мира")
    buildings = snapshots["buildings"]
    _normalize_buildings(buildings)
    if not buildings["pieces"]:
        raise MigrationError("Снимок построек отсутствует или пуст")
    resources = snapshots["resources"]
    nodes = resources.get("nodes")
    if resources.get("scene") != "Island 39" or not isinstance(nodes, list):
        raise MigrationError("Снимок ресурсов должен относиться к Island 39")
    resource_ids = set()
    for node in nodes:
        if not isinstance(node, dict) or not isinstance(node.get("id"), str) or not node["id"].strip() or \
                type(node.get("remaining")) is not int or not 0 <= node["remaining"] < (1 << 31) or \
                type(node.get("respawnAt")) is not int or not 0 <= node["respawnAt"] < (1 << 63) or \
                (node["remaining"] == 0) != (node["respawnAt"] > 0) or node["id"] in resource_ids:
            raise MigrationError("Снимок ресурсов содержит неверные или повторяющиеся записи")
        resource_ids.add(node["id"])
    drops = snapshots["drops"]
    records = drops.get("drops")
    if drops.get("scene") != "Island 39" or not isinstance(records, list) or not records:
        raise MigrationError("Снимок предметов отсутствует, пуст или относится к другой сцене")
    drop_ids = set()
    required = ("id", "kind", "count", "durability", "expiresAt", "position", "rotation")
    for item in records:
        if not isinstance(item, dict) or any(key not in item for key in required) or \
                not isinstance(item["id"], str) or not item["id"] or \
                any(type(item[key]) is not int for key in ("kind", "count", "durability", "expiresAt")) or \
                not isinstance(item["position"], dict) or not isinstance(item["rotation"], dict):
            raise MigrationError("Снимок предметов содержит неполную или неверную запись")
        try:
            if len(item["id"]) != 32 or uuid.UUID(hex=item["id"]).int == 0:
                raise ValueError()
        except ValueError as error:
            raise MigrationError("Снимок предметов содержит недопустимый идентификатор") from error
        if not 0 <= item["kind"] <= 21 or not 1 <= item["count"] <= 1000 or \
                not -(1 << 31) <= item["durability"] < (1 << 31) or \
                not 0 < item["expiresAt"] < (1 << 63):
            raise MigrationError("Снимок предметов содержит недопустимый тип, размер стопки или срок хранения")
        coordinates = []
        for axis in ("x", "y", "z"):
            value = item["position"].get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    not math.isfinite(value) or abs(value) > 3.4028234663852886e38:
                raise MigrationError("Снимок предметов содержит недопустимые координаты")
            try:
                coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError as error:
                raise MigrationError("Снимок предметов содержит координаты вне диапазона Unity") from error
            if not math.isfinite(coordinate):
                raise MigrationError("Снимок предметов содержит координаты вне диапазона Unity")
            coordinates.append(coordinate)
        if sum(value * value for value in coordinates) > 3.4028234663852886e38:
            raise MigrationError("Снимок предметов содержит координаты вне диапазона Unity")
        _validate_drop_rotation(item["rotation"])
        identity = item["id"].casefold()
        if identity in drop_ids:
            raise MigrationError("Снимок предметов содержит повторяющиеся идентификаторы")
        drop_ids.add(identity)
    stations = snapshots["stations"].get("stations")
    if not isinstance(stations, list) or len(stations) > 500 or any(not isinstance(item, dict) for item in stations):
        raise MigrationError("Снимок станций имеет неверную схему или превышает 500 записей")
    station_keys = set()
    for item in stations:
        kind, position, yaw = item.get("kind"), item.get("position"), item.get("yaw")
        if type(kind) is not int or kind not in STATION_KINDS or not isinstance(position, dict):
            raise MigrationError("Снимок станций содержит неподдерживаемый тип или координаты")
        coordinates = []
        for axis in ("x", "y", "z"):
            value = position.get(axis)
            if isinstance(value, bool) or not isinstance(value, (int, float)) or \
                    not math.isfinite(value) or abs(value) > 100_000:
                raise MigrationError("Снимок станций содержит недопустимые координаты")
            try:
                coordinate = struct.unpack("<f", struct.pack("<f", float(value)))[0]
            except OverflowError as error:
                raise MigrationError("Снимок станций содержит координаты вне диапазона Unity") from error
            if not math.isfinite(coordinate) or abs(coordinate) > 100_000:
                raise MigrationError("Снимок станций содержит координаты вне диапазона Unity")
            coordinates.append(coordinate)
        if isinstance(yaw, bool) or not isinstance(yaw, (int, float)) or \
                not math.isfinite(yaw) or abs(yaw) > 360_000:
            raise MigrationError("Снимок станций содержит недопустимый угол")
        try:
            unity_yaw = struct.unpack("<f", struct.pack("<f", float(yaw)))[0]
        except OverflowError as error:
            raise MigrationError("Снимок станций содержит угол вне диапазона Unity") from error
        if not math.isfinite(unity_yaw) or abs(unity_yaw) > 360_000:
            raise MigrationError("Снимок станций содержит угол вне диапазона Unity")
        key = (kind, *(f"{coordinate:.2f}" for coordinate in coordinates))
        if key in station_keys:
            raise MigrationError("Снимок станций содержит повторяющиеся ключи")
        station_keys.add(key)
    for name, payload in snapshots.items():
        try:
            encoded = json.dumps(payload, ensure_ascii=False, allow_nan=False, separators=(",", ":")).encode("utf-8")
        except (TypeError, ValueError, UnicodeEncodeError) as error:
            raise MigrationError(f"Снимок {name} содержит неподдерживаемые значения") from error
        if len(encoded) > MAX_SNAPSHOT_BYTES:
            raise MigrationError(f"Снимок {name} превышает лимит API")


def _verify_existing_backup(backup_dir: Path, manifest: dict) -> None:
    info = backup_dir.lstat()
    if not stat.S_ISDIR(info.st_mode) or info.st_uid != os.getuid() or info.st_mode & 0o077:
        raise MigrationError("Существующая резервная копия должна быть каталогом текущего пользователя с правами 700")
    try:
        manifest_bytes, _ = _read_regular(backup_dir / "manifest.json", 64 * 1024)
        saved = json.loads(manifest_bytes.decode("utf-8"))
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as error:
        raise MigrationError("Существующий backup не имеет корректного manifest; путь не будет изменён") from error
    if saved != manifest:
        raise MigrationError("Существующий backup относится к другим источникам; путь не будет изменён")
    recovery_files = manifest.get("recovery_files", [])
    if not isinstance(recovery_files, list) or any(
            not isinstance(item, dict) or type(item.get("present")) is not bool
            for item in recovery_files):
        raise MigrationError("Manifest резервной копии имеет неверный список .bak-файлов")
    present_recovery_files = [item for item in recovery_files if item["present"]]
    expected_names = ({item["name"] for item in manifest["files"]} |
                      {item["name"] for item in present_recovery_files} | {"manifest.json"})
    if {item.name for item in backup_dir.iterdir()} != expected_names:
        raise MigrationError("Состав существующего backup отличается от manifest; путь не будет изменён")
    for item in manifest["files"] + present_recovery_files:
        path = backup_dir / item["name"]
        copied, metadata = _read_regular(path, MAX_PROFILE_FILE_BYTES)
        file_info = path.lstat()
        if file_info.st_uid != os.getuid() or file_info.st_mode & 0o077 or metadata["sha256"] != item["sha256"]:
            raise MigrationError(f"Проверка существующей копии не пройдена: {item['name']}")
        if len(copied) != item["bytes"]:
            raise MigrationError(f"Размер существующей копии не совпадает: {item['name']}")


def _fsync_directory(directory: Path) -> None:
    """Persist directory entries after creating a verified migration backup."""
    flags = os.O_RDONLY | getattr(os, "O_DIRECTORY", 0)
    try:
        descriptor = os.open(directory, flags)
        try:
            os.fsync(descriptor)
        finally:
            os.close(descriptor)
    except OSError as error:
        raise MigrationError("Не удалось закрепить резервную копию на диске") from error


def prepare(directory: Path, profile: Path, backup_dir: Path) -> tuple[dict, dict]:
    directory = directory.resolve(strict=True)
    profile = profile.expanduser().absolute()
    backup_dir = backup_dir.expanduser().absolute()
    if not directory.is_dir() or profile.parent.resolve(strict=True) != directory:
        raise MigrationError("Каталог сохранений и явный файл legacy-профиля обязательны")
    try:
        backup_dir.resolve(strict=False).relative_to(directory)
        raise MigrationError("Резервная копия должна находиться вне каталога оригинальных сохранений")
    except ValueError:
        pass

    source_contents = {}
    sources = []
    for kind, filename in WORLD_SOURCES.items():
        path = directory / filename
        content, metadata = _read_regular(path)
        source_contents[kind] = content
        sources.append((path, metadata))
    profile_bytes, profile_metadata = _read_regular(profile, MAX_PROFILE_FILE_BYTES)
    profile_data = _json(profile_bytes, profile.name)
    if type(profile_data.get("profileRevision")) is not int or profile_data["profileRevision"] < 0:
        raise MigrationError("У профиля отсутствует допустимая ревизия")
    if profile_data.get("stationScene", profile_data.get("scene")) != "Island 39":
        raise MigrationError("Выбранный профиль станций не подтверждён для сцены Island 39")
    stations = profile_data.get("stations")
    if not isinstance(stations, list):
        raise MigrationError("В выбранном профиле отсутствует список станций")
    source_contents["stations"] = json.dumps({
        "stations": stations,
        "claimUpgrade1": True, "claimToggle1": True, "claimLock1": True,
        "claimPlace1": True, "claimTransfer1": True, "furnaceTransfer1": True,
        "boxPut1": True, "boxIdentity1": True, "boxLock1": True,
        "boxToggle1": True, "boxUpgrade1": True,
    }, ensure_ascii=False,
       # Preserve non-finite numeric values long enough for _validate_snapshots
       # to return the migration's controlled validation error.
       allow_nan=True, separators=(",", ":")).encode("utf-8")
    sources.append((profile, profile_metadata))

    # Preserve the recovery companions of the exact four inputs used by this
    # migration. Their bytes are not interpreted, but they are part of the
    # operator's rollback set and must be captured before the API write.
    recovery_sources = []
    for path, _ in sources:
        limit = MAX_PROFILE_FILE_BYTES if path == profile else MAX_SNAPSHOT_BYTES
        recovery_path = Path(str(path) + ".bak")
        if recovery_path.exists() or recovery_path.is_symlink():
            _, metadata = _read_regular(recovery_path, limit)
            recovery_sources.append((recovery_path, metadata, True, limit))
        else:
            recovery_sources.append((recovery_path, {"name": recovery_path.name}, False, limit))

    snapshots = {kind: _json(contents, WORLD_SOURCES.get(kind, "stations"))
                 for kind, contents in source_contents.items()}
    _validate_snapshots(snapshots)

    manifest = {"format": 1, "world_id": "Island 39", "files": [], "recovery_files": []}
    for _, metadata in sources:
        manifest["files"].append(metadata)
    for _, metadata, present, _ in recovery_sources:
        manifest["recovery_files"].append({**metadata, "present": present})
    if backup_dir.exists() or backup_dir.is_symlink():
        _verify_existing_backup(backup_dir, manifest)
        return snapshots, manifest

    backup_dir.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
    backup_dir.mkdir(mode=0o700)
    try:
        # Make the newly created backup directory durable before filling it.
        _fsync_directory(backup_dir.parent)
        for path, metadata in sources:
            destination = backup_dir / path.name
            data, current_metadata = _read_regular(path, MAX_PROFILE_FILE_BYTES if path == profile else MAX_SNAPSHOT_BYTES)
            if current_metadata["sha256"] != metadata["sha256"]:
                raise MigrationError(f"Источник изменился перед резервным копированием: {path.name}")
            fd = os.open(destination, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
            with os.fdopen(fd, "wb") as output:
                output.write(data)
                output.flush()
                os.fsync(output.fileno())
            copied = destination.read_bytes()
            if hashlib.sha256(copied).hexdigest() != metadata["sha256"]:
                raise MigrationError(f"Проверка резервной копии не пройдена: {path.name}")
        for path, metadata, present, limit in recovery_sources:
            if not present:
                if path.exists() or path.is_symlink():
                    raise MigrationError(f"Резервный источник появился во время копирования: {path.name}")
                continue
            destination = backup_dir / path.name
            data, current_metadata = _read_regular(path, limit)
            if current_metadata["sha256"] != metadata["sha256"]:
                raise MigrationError(f"Резервный источник изменился перед копированием: {path.name}")
            fd = os.open(destination, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
            with os.fdopen(fd, "wb") as output:
                output.write(data)
                output.flush()
                os.fsync(output.fileno())
            copied = destination.read_bytes()
            if hashlib.sha256(copied).hexdigest() != metadata["sha256"]:
                raise MigrationError(f"Проверка резервной копии не пройдена: {path.name}")
        manifest_path = backup_dir / "manifest.json"
        fd = os.open(manifest_path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
        with os.fdopen(fd, "w", encoding="utf-8") as output:
            json.dump(manifest, output, ensure_ascii=False, indent=2)
            output.write("\n")
            output.flush()
            os.fsync(output.fileno())
        # File fsync persists contents; directory fsync persists their names.
        _fsync_directory(backup_dir)
        _fsync_directory(backup_dir.parent)
    except Exception:
        # Keep any partial copy for inspection; never remove user data implicitly.
        raise
    return snapshots, manifest


def verify_sources_unchanged(directory: Path, manifest: dict) -> None:
    """Refuse to import a staged snapshot if any source changed after backup.

    Island 39 is commonly still launched from the same Mac save directory.
    A successful backup only proves what was copied at staging time; it does
    not prove the game stayed stopped while the operator reviewed the dry run.
    Recheck the exact sources and recovery companions immediately before the
    API write so a later save cannot be silently replaced by an older import.
    """
    if not isinstance(manifest, dict) or not isinstance(manifest.get("files"), list) or \
            not isinstance(manifest.get("recovery_files"), list):
        raise MigrationError("Manifest источников миграции имеет неверную схему")

    if any(not isinstance(item, dict) for item in manifest["files"] + manifest["recovery_files"]):
        raise MigrationError("Manifest источников миграции имеет неверную схему")
    expected_files = [(item, True) for item in manifest["files"]]
    expected_files.extend((item, item.get("present") is True) for item in manifest["recovery_files"])

    for item, expected_present in expected_files:
        name = item.get("name")
        if not isinstance(name, str) or not name or Path(name).name != name:
            raise MigrationError("Manifest содержит недопустимое имя исходного файла")
        path = directory / name
        try:
            current, metadata = _read_regular(path, MAX_PROFILE_FILE_BYTES
                                               if name.startswith(("player", "sandbox-player"))
                                               else MAX_SNAPSHOT_BYTES)
        except FileNotFoundError:
            if expected_present:
                raise MigrationError(f"Исходный файл исчез после резервного копирования: {name}")
            continue
        if not expected_present:
            raise MigrationError(f"Резервный файл появился после проверки: {name}")
        if metadata.get("sha256") != item.get("sha256") or len(current) != item.get("bytes"):
            raise MigrationError(f"Исходный файл изменился после резервного копирования: {name}")


def post_migration(api_url: str, secret: str, snapshots: dict, opener=None, ca_file=None) -> dict:
    parsed = urllib.parse.urlsplit(api_url)
    if parsed.scheme != "https" or not parsed.netloc or parsed.username or parsed.password or parsed.query or parsed.fragment:
        raise MigrationError("API должен иметь HTTPS URL без учётных данных, query или fragment")
    if len(secret) < 32:
        raise MigrationError("Секрет игрового сервера не задан или короче 32 символов")
    endpoint = api_url.rstrip("/") + "/internal/v2/world/Island%2039/migrate-legacy"
    request = urllib.request.Request(endpoint, data=json.dumps({"snapshots": snapshots}, ensure_ascii=False,
                              allow_nan=False, separators=(",", ":")).encode("utf-8"), method="POST",
                              headers={"Content-Type": "application/json", "X-Game-Server-Key": secret})
    try:
        if opener is None:
            # urllib's module-level urlopen follows redirects by default. This
            # request carries the private game-server key, so refuse redirects
            # before any second request can forward its headers elsewhere.
            context = ssl.create_default_context(cafile=ca_file or None)
            opener = urllib.request.build_opener(
                RejectRedirects(), urllib.request.HTTPSHandler(context=context)
            ).open
        response = opener(request, timeout=15)
        with response:
            result = json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as error:
        if error.code == 409:
            raise MigrationError("API отказал в миграции: снимки уже существуют или отличаются; требуется разбор оператором") from error
        raise MigrationError(f"API отклонил миграцию (HTTP {error.code}); секрет не записан в журнал") from error
    except urllib.error.URLError as error:
        raise MigrationError(f"Не удалось связаться с API по HTTPS ({type(error.reason).__name__})") from error
    except (UnicodeDecodeError, json.JSONDecodeError) as error:
        raise MigrationError("API вернул некорректный ответ; состояние миграции следует проверить через серверный API") from error
    if not isinstance(result, dict) or type(result.get("created")) is not bool:
        raise MigrationError("Ответ API не подтверждает результат миграции; состояние следует проверить отдельно")
    return result


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--save-dir", default=str(Path.home() / "Library/Application Support/DefaultCompany/IslandSurvival"))
    parser.add_argument("--profile", required=True, help="Явно выбранный legacy player*.json с подтверждёнными станциями Island 39")
    parser.add_argument("--backup-dir", required=True, help="Новый каталог проверенной копии вне исходных сохранений")
    parser.add_argument("--api-url", default=os.environ.get("ISLAND39_API_BASE_URL"))
    parser.add_argument("--ca-file", default=os.environ.get("ISLAND39_SERVER_CA_FILE"),
                        help="CA file for the HTTPS Persistence API (defaults to system trust)")
    parser.add_argument("--apply", action="store_true", help="Отправить атомарную миграцию; без флага выполняется только проверка и backup")
    parser.add_argument("--scene-validated", action="store_true", help="Сцена Island 39 проверена в исходном Unity проекте")
    parser.add_argument("--backup-confirmed", action="store_true", help="Отдельная резервная копия оригиналов проверена оператором")
    args = parser.parse_args(argv)
    if args.apply and (not args.scene_validated or not args.backup_confirmed):
        parser.error("--apply требует --scene-validated и --backup-confirmed после фактической проверки на Mac")
    try:
        snapshots, manifest = prepare(Path(args.save_dir), Path(args.profile), Path(args.backup_dir))
        print(f"Проверены 4 снимка Island 39 и резервная копия: {Path(args.backup_dir).absolute()}")
        print("Метаданные источников: " + ", ".join(f"{item['name']} sha256={item['sha256']}" for item in manifest["files"]))
        if not args.apply:
            print("Сухой режим: запрос к Persistence API не отправлялся.")
            return 0
        if not args.api_url:
            raise MigrationError("Для применения задайте --api-url или ISLAND39_API_BASE_URL")
        verify_sources_unchanged(Path(args.save_dir).expanduser(), manifest)
        result = post_migration(args.api_url, os.environ.get("ISLAND39_GAME_SERVER_SHARED_SECRET", ""),
                                snapshots, ca_file=args.ca_file)
        print("API подтвердил атомарную миграцию: " + ("созданы снимки" if result["created"] else "повтор идентичного импорта"))
        return 0
    except (MigrationError, OSError, FileExistsError) as error:
        print(f"Миграция остановлена: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())
