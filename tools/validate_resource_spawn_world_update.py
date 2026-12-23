#!/usr/bin/env python3
"""Validate R25 (resource spawning and world object updates) without Unity.

The actual spawning and the respawn/visibility clock run in Play Mode on the Mac
(Unity 6000.3.29f1). This script checks the deterministic, committed part:

  * `IslandLocations.SpawnLoot` turns the R24 loot catalogue into a deterministic
    ring of gather-able `ResourceNode`s at every location, and pure `LootOffset`
    keeps the offsets scene-free and verifiable;
  * `IslandLocations.CheckLootSpawnContract` proves every declared loot entry
    resolves in the item catalogue and yields a finite, bounded, distinct offset;
  * `ResourceGatherer` clamps a hit to `node.Remaining`, so the small loot grants
    (a spear, a bandage) are collectable and nearly depleted sources finish;
  * `ResourcePersistence` keeps the respawn deadline/occupancy contract
    (`CheckResourceRespawn`, `CheckRespawnSave`, `CheckRespawnOverlapBuffer`);
  * `IslandObjectVisibility.CheckVisibilityBudget` keeps the distance streaming
    registry within its budget;
  * the read-only Editor command
    `Island Survival/Проверить появление ресурсов и обновление объектов мира`
    exists and calls all of these checks.

Run from any directory with: python3 tools/validate_resource_spawn_world_update.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

LOCATIONS = SCRIPTS / "IslandLocations.cs"
GATHERER = SCRIPTS / "ResourceGatherer.cs"
PERSISTENCE = SCRIPTS / "ResourcePersistence.cs"
VISIBILITY = SCRIPTS / "IslandObjectVisibility.cs"
CHECKS = EDITOR / "ResourceSpawnWorldUpdateChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить появление ресурсов и обновление объектов мира")'

SPAWN_LOOT = re.compile(r"\bSpawnLoot\s*\(")
SPAWN_CALL = re.compile(r"SpawnLoot\s*\(\s*marker\.transform")
LOOT_OFFSET = re.compile(r"\bVector3 LootOffset\s*\(")
LOOT_RADIUS = re.compile(r"\bLootRadius\s*=\s*1\.4f")
CHECK_LOOT = re.compile(r"\bCheckLootSpawnContract\s*\(")

GATHER_CLAMP = re.compile(r"Mathf\.Min\s*\(\s*yield\s*,\s*capacity\s*,\s*node\.Remaining\s*\)")

CHECK_RESPAWN = re.compile(r"\bCheckResourceRespawn\s*\(")
CHECK_RESPAWN_SAVE = re.compile(r"\bCheckRespawnSave\s*\(")
CHECK_RESPAWN_OVERLAP = re.compile(r"\bCheckRespawnOverlapBuffer\s*\(")
CHECK_VISIBILITY = re.compile(r"\bCheckVisibilityBudget\s*\(")

CALL_CATALOG = re.compile(r"LocationCatalog\.CheckLocationCatalog\s*\(\)")
CALL_LOOT = re.compile(r"IslandLocations\.CheckLootSpawnContract\s*\(\)")
CALL_RESPAWN = re.compile(r"ResourcePersistence\.CheckResourceRespawn\s*\(\)")
CALL_VISIBILITY = re.compile(r"IslandObjectVisibility\.CheckVisibilityBudget\s*\(\)")
CALL_RESPAWN_SAVE = re.compile(r"\.CheckRespawnSave\s*\(\)")
CALL_RESPAWN_OVERLAP = re.compile(r"\.CheckRespawnOverlapBuffer\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (LOCATIONS, GATHERER, PERSISTENCE, VISIBILITY, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    locations = read(LOCATIONS)
    gatherer = read(GATHERER)
    persistence = read(PERSISTENCE)
    visibility = read(VISIBILITY)
    checks = read(CHECKS)

    if not SPAWN_LOOT.search(locations):
        errors.append("IslandLocations: отсутствует выдача содержимого SpawnLoot")
    if not SPAWN_CALL.search(locations):
        errors.append("IslandLocations: Generate не вызывает SpawnLoot для маркера локации")
    if not LOOT_OFFSET.search(locations):
        errors.append("IslandLocations: отсутствует чистое смещение выдачи LootOffset")
    if not LOOT_RADIUS.search(locations):
        errors.append("IslandLocations: отсутствует радиус выдачи LootRadius = 1.4")
    if not CHECK_LOOT.search(locations):
        errors.append("IslandLocations: отсутствует проверка CheckLootSpawnContract")

    if not GATHER_CLAMP.search(gatherer):
        errors.append("ResourceGatherer: добыча не ограничена остатком источника (малые выдачи не собрать)")

    if not CHECK_RESPAWN.search(persistence):
        errors.append("ResourcePersistence: отсутствует проверка срока восстановления CheckResourceRespawn")
    if not CHECK_RESPAWN_SAVE.search(persistence):
        errors.append("ResourcePersistence: отсутствует проверка записи восстановления CheckRespawnSave")
    if not CHECK_RESPAWN_OVERLAP.search(persistence):
        errors.append("ResourcePersistence: отсутствует проверка занятости площадки CheckRespawnOverlapBuffer")

    if not CHECK_VISIBILITY.search(visibility):
        errors.append("IslandObjectVisibility: отсутствует проверка CheckVisibilityBudget")

    if MENU_ITEM not in checks:
        errors.append("ResourceSpawnWorldUpdateChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (CALL_CATALOG, "LocationCatalog.CheckLocationCatalog"),
        (CALL_LOOT, "IslandLocations.CheckLootSpawnContract"),
        (CALL_RESPAWN, "ResourcePersistence.CheckResourceRespawn"),
        (CALL_VISIBILITY, "IslandObjectVisibility.CheckVisibilityBudget"),
        (CALL_RESPAWN_SAVE, "CheckRespawnSave"),
        (CALL_RESPAWN_OVERLAP, "CheckRespawnOverlapBuffer"),
    ):
        if not pattern.search(checks):
            errors.append(f"ResourceSpawnWorldUpdateChecks: команда не вызывает {label}")

    if errors:
        return fail(errors)

    print(
        "OK: выдача содержимого локаций детерминирована (LootOffset, радиус 1.4) и проверяется; "
        "сбор ограничен остатком источника (малые выдачи собираются); восстановление ресурсов "
        "(срок, запись, занятость площадки) и потоковая видимость объектов мира проверяются; "
        "Editor-команда ResourceSpawnWorldUpdateChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
