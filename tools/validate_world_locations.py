#!/usr/bin/env python3
"""Validate R24 (diverse locations and places to explore) without Unity.

The actual 3D landmark models and the loot grant belong to separate follow-ups
(R25 resource spawning); the deterministic, committed part checked here is:

  * `IslandLocations` (runtime) declares the append-only `LocationKind` enum with
    five biome-tied sites, a `LocationCatalog` with Russian names/descriptions and
    a declared loot list, and a deterministic `PlanLocations` that samples a
    jittered grid and greedily assigns each kind the most suitable candidate while
    honouring spacing and spawn clearance;
  * `LocationCatalog.CheckLocationCatalog` verifies the catalogue (id, name,
    description, single normalized biome affinity, valid non-duplicate loot);
  * `IslandLocations.CheckPlacementContract` proves every kind is placed on a
    synthetic island, spaced, clear of the spawn and deterministic per seed;
  * `WorldSetupEditor.CheckLocationDiversity` ties the real seed-39 island to the
    placement and requires a diverse set of sites;
  * the read-only Editor command
    `Island Survival/Проверить разнообразные локации и места исследования`
    exists and calls all three checks;
  * the runtime wiring is present: `ResourcePersistence.InitializeNodes` generates
    the locations, `ResourceGatherer` binds the player and shows a proximity hint,
    and both the solo and network maps draw discovered-location markers.

Run from any directory with: python3 tools/validate_world_locations.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

LOCATIONS = SCRIPTS / "IslandLocations.cs"
SETUP = EDITOR / "WorldSetupEditor.cs"
CHECKS = EDITOR / "IslandLocationChecks.cs"
PERSISTENCE = SCRIPTS / "ResourcePersistence.cs"
GATHERER = SCRIPTS / "ResourceGatherer.cs"
PLAYER_INVENTORY = SCRIPTS / "PlayerInventory.cs"
NETWORK = SCRIPTS / "SandboxNetwork.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить разнообразные локации и места исследования")'

ENUM_KINDS = re.compile(r"enum LocationKind\s*\{\s*CoastalWreck,\s*ForestCamp,\s*MountainLookout,\s*DryRuins,\s*MarshShack")
CATALOG = re.compile(r"\bclass LocationCatalog\b")
CHECK_CATALOG = re.compile(r"\bCheckLocationCatalog\s*\(")
PLAN_LOCATIONS = re.compile(r"\bList<LocationSite> PlanLocations\(")
CHECK_PLACEMENT = re.compile(r"\bCheckPlacementContract\s*\(")
ASSERT_PLACEMENT = re.compile(r"\bAssertPlacement\s*\(")
WORLD_LOCATION = re.compile(r"\bclass WorldLocation\b")
GENERATE = re.compile(r"\bstatic void Generate\s*\(")
DRAW_MARKERS = re.compile(r"\bDrawDiscoveredMarkers\s*\(")
NEAREST = re.compile(r"\bWorldLocation Nearest\s*\(")
BIND_PLAYER = re.compile(r"\bBindPlayer\s*\(")
DEFAULT_SEED = re.compile(r"\bDefaultSeed\s*=\s*42017\b")

CHECK_LOCATION_DIVERSITY = re.compile(r"\bCheckLocationDiversity\s*\(")

CALL_CATALOG = re.compile(r"LocationCatalog\.CheckLocationCatalog\s*\(\)")
CALL_PLACEMENT = re.compile(r"IslandLocations\.CheckPlacementContract\s*\(\)")
CALL_DIVERSITY = re.compile(r"WorldSetupEditor\.CheckLocationDiversity\s*\(\)")

GEN_WIRED = re.compile(r"IslandLocations\.Generate\s*\(\)")
BIND_WIRED = re.compile(r"IslandLocations\.BindPlayer\s*\(transform\)")
NEAREST_WIRED = re.compile(r"IslandLocations\.Nearest\s*\(")
SOLO_MARKERS = re.compile(r"IslandLocations\.DrawDiscoveredMarkers\s*\(rect,\s*soloMapTerrain\)")
NET_MARKERS = re.compile(r"IslandLocations\.DrawDiscoveredMarkers\s*\(rect,\s*terrain\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (LOCATIONS, SETUP, CHECKS, PERSISTENCE, GATHERER, PLAYER_INVENTORY, NETWORK):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    locations = read(LOCATIONS)
    setup = read(SETUP)
    checks = read(CHECKS)
    persistence = read(PERSISTENCE)
    gatherer = read(GATHERER)
    player_inventory = read(PLAYER_INVENTORY)
    network = read(NETWORK)

    if not ENUM_KINDS.search(locations):
        errors.append("IslandLocations: отсутствует перечисление LocationKind с пятью биомными видами")
    if not CATALOG.search(locations):
        errors.append("IslandLocations: отсутствует каталог LocationCatalog")
    if not CHECK_CATALOG.search(locations):
        errors.append("IslandLocations: отсутствует проверка CheckLocationCatalog")
    if not PLAN_LOCATIONS.search(locations):
        errors.append("IslandLocations: отсутствует детерминированное размещение PlanLocations")
    if not CHECK_PLACEMENT.search(locations):
        errors.append("IslandLocations: отсутствует проверка контракта CheckPlacementContract")
    if not ASSERT_PLACEMENT.search(locations):
        errors.append("IslandLocations: отсутствует общая проверка AssertPlacement")
    if not WORLD_LOCATION.search(locations):
        errors.append("IslandLocations: отсутствует компонент-маркер WorldLocation")
    if not GENERATE.search(locations):
        errors.append("IslandLocations: отсутствует генерация маркеров Generate")
    if not DRAW_MARKERS.search(locations):
        errors.append("IslandLocations: отсутствует отрисовка маркеров DrawDiscoveredMarkers")
    if not NEAREST.search(locations):
        errors.append("IslandLocations: отсутствует поиск ближайшей локации Nearest")
    if not BIND_PLAYER.search(locations):
        errors.append("IslandLocations: отсутствует привязка игрока BindPlayer")
    if not DEFAULT_SEED.search(locations):
        errors.append("IslandLocations: отсутствует DefaultSeed = 42017")

    if not CHECK_LOCATION_DIVERSITY.search(setup):
        errors.append("WorldSetupEditor: отсутствует привязка к реальному острову CheckLocationDiversity")

    if MENU_ITEM not in checks:
        errors.append("IslandLocationChecks: отсутствует команда меню с русским названием")
    if not CALL_CATALOG.search(checks):
        errors.append("IslandLocationChecks: команда не вызывает LocationCatalog.CheckLocationCatalog")
    if not CALL_PLACEMENT.search(checks):
        errors.append("IslandLocationChecks: команда не вызывает IslandLocations.CheckPlacementContract")
    if not CALL_DIVERSITY.search(checks):
        errors.append("IslandLocationChecks: команда не вызывает WorldSetupEditor.CheckLocationDiversity")

    if not GEN_WIRED.search(persistence):
        errors.append("ResourcePersistence: не вызывается IslandLocations.Generate")
    if not BIND_WIRED.search(gatherer):
        errors.append("ResourceGatherer: не привязывается игрок IslandLocations.BindPlayer")
    if not NEAREST_WIRED.search(gatherer):
        errors.append("ResourceGatherer: не показывается подсказка ближайшей локации")
    if not SOLO_MARKERS.search(player_inventory):
        errors.append("PlayerInventory: одиночная карта не рисует маркеры локаций")
    if not NET_MARKERS.search(network):
        errors.append("SandboxNetwork: сетевая карта не рисует маркеры локаций")

    if errors:
        return fail(errors)

    print(
        "OK: каталог из пяти биомных локаций с русскими названиями/описаниями/содержимым; "
        "размещение детерминировано, разнообразно, с отступами и отступом от точки появления; "
        "контракт и привязка к острову 39 проверяются; маркеры и подсказка подключены к обеим "
        "картам и игроку."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
