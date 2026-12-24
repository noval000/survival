#!/usr/bin/env python3
"""Validate R28 (building, placement, upgrade and base maintenance) without Unity.

The placement (foundation snapping, wall/doorway/roof edges), the five pieces and
tiers, the upgrade/repair costs and materials, the progressive upkeep rate and the
per-tier decay durations already existed in `HouseBuilder`. The missing part was a
deterministic contract that ties the runtime and the check to a single source of
truth. This script checks the committed part:

  * `HouseBuilder` declares the placement geometry constants (foundation 3 m,
    wall edge 1.5 m / 0.4 m, roof 3.1 m, foundation overlap 2.95 m) and the pure
    maintenance derivations (`UpkeepRateForPieces`, `UpkeepTierFactor`,
    `UpkeepMaterialForTier`, `DecayDurationSeconds`);
  * the runtime uses those derivations in `TryCalculateUpkeep` and
    `TickClaimDecay`, so the check verifies the exact code the game runs;
  * `HouseBuilder.CheckBuildingContract` audits the catalog, the placement
    geometry, the upkeep rate/material assignment and the decay durations;
  * the read-only Editor command
    `Island Survival/Проверить строительство, размещение, улучшение и обслуживание базы`
    exists and calls both the building contract and the upgrade/repair cost check.

Run from any directory with: python3 tools/validate_building_maintenance.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

BUILDER = SCRIPTS / "Player/HouseBuilder.cs"
CHECKS = EDITOR / "BuildingMaintenanceChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить строительство, размещение, улучшение и обслуживание базы")'

# Placement geometry constants (single source of truth).
SPACING = re.compile(r"internal const float FoundationSpacing\s*=\s*3f;")
OVERLAP = re.compile(r"internal const float FoundationOverlapTolerance\s*=\s*2\.95f;")
WALL_OFFSET = re.compile(r"internal const float WallEdgeOffset\s*=\s*1\.5f;")
WALL_HEIGHT = re.compile(r"internal const float WallEdgeHeight\s*=\s*\.4f;")
ROOF_OFFSET = re.compile(r"internal const float RoofHeightOffset\s*=\s*3\.1f;")

# Pure maintenance derivations.
UPKEEP_RATE = re.compile(r"internal static float UpkeepRateForPieces\(int pieces\)")
UPKEEP_TIER = re.compile(r"internal static float UpkeepTierFactor\(int tier\)")
UPKEEP_MATERIAL = re.compile(
    r"internal static void UpkeepMaterialForTier\(int tier, float cost, out float wood, out float stone, out float metal\)"
)
DECAY = re.compile(r"internal static float DecayDurationSeconds\(int tier\)")

# The runtime must consume those derivations, not duplicate literals.
RUNTIME_RATE = re.compile(r"Costs\[\(int\)p\.Kind\] \* UpkeepTierFactor\(p\.Tier\) \* UpkeepRateForPieces\(pieces\)")
RUNTIME_MATERIAL = re.compile(r"UpkeepMaterialForTier\(p\.Tier, cost, out float w, out float s, out float m\)")
RUNTIME_DECAY = re.compile(r"float duration = DecayDurationSeconds\(p\.Tier\);")
RUNTIME_SPACING = re.compile(r"Vector3\.forward\*FoundationSpacing")
RUNTIME_ROOF = re.compile(r"candidate\.y\+=RoofHeightOffset")

# The deterministic contract check.
CHECK_CONTRACT = re.compile(r"internal static void CheckBuildingContract\(\)")
CHECK_RATE = re.compile(r"UpkeepRateForPieces\(201\) != \.30f")
CHECK_DECAY = re.compile(r"DecayDurationSeconds\(4\) != 345600f")

# The Editor command calls the contract and the existing cost/material audit.
CALL_CONTRACT = re.compile(r"HouseBuilder\.CheckBuildingContract\(\)")
CALL_LAYOUT = re.compile(r"HouseBuilder\.CheckMobileBuildActionLayout\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path, label in ((BUILDER, "HouseBuilder.cs"), (CHECKS, "BuildingMaintenanceChecks.cs")):
        if not path.exists():
            return fail([f"{label} не найден"])

    builder = read(BUILDER)
    checks = read(CHECKS)

    for pattern, label in (
        (SPACING, "HouseBuilder: отсутствует константа FoundationSpacing=3"),
        (OVERLAP, "HouseBuilder: отсутствует константа FoundationOverlapTolerance=2.95"),
        (WALL_OFFSET, "HouseBuilder: отсутствует константа WallEdgeOffset=1.5"),
        (WALL_HEIGHT, "HouseBuilder: отсутствует константа WallEdgeHeight=.4"),
        (ROOF_OFFSET, "HouseBuilder: отсутствует константа RoofHeightOffset=3.1"),
        (UPKEEP_RATE, "HouseBuilder: отсутствует UpkeepRateForPieces"),
        (UPKEEP_TIER, "HouseBuilder: отсутствует UpkeepTierFactor"),
        (UPKEEP_MATERIAL, "HouseBuilder: отсутствует UpkeepMaterialForTier"),
        (DECAY, "HouseBuilder: отсутствует DecayDurationSeconds"),
        (RUNTIME_RATE, "HouseBuilder: содержание не использует UpkeepRateForPieces/UpkeepTierFactor"),
        (RUNTIME_MATERIAL, "HouseBuilder: содержание не использует UpkeepMaterialForTier"),
        (RUNTIME_DECAY, "HouseBuilder: износ не использует DecayDurationSeconds"),
        (RUNTIME_SPACING, "HouseBuilder: размещение фундамента не использует FoundationSpacing"),
        (RUNTIME_ROOF, "HouseBuilder: размещение крыши не использует RoofHeightOffset"),
        (CHECK_CONTRACT, "HouseBuilder: отсутствует проверка CheckBuildingContract"),
        (CHECK_RATE, "HouseBuilder: проверка не покрывает верхний порог ставки содержания"),
        (CHECK_DECAY, "HouseBuilder: проверка не покрывает срок износа верхнего уровня"),
    ):
        if not pattern.search(builder):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("BuildingMaintenanceChecks: отсутствует команда меню с русским названием")
    if not CALL_CONTRACT.search(checks):
        errors.append("BuildingMaintenanceChecks: команда не вызывает HouseBuilder.CheckBuildingContract")
    if not CALL_LAYOUT.search(checks):
        errors.append("BuildingMaintenanceChecks: команда не вызывает HouseBuilder.CheckMobileBuildActionLayout")

    if errors:
        return fail(errors)

    print(
        "OK: строительство (каталог конструкций/уровней), размещение (сетка фундамента, края стен, "
        "крыша), улучшение/ремонт (стоимость и материалы), содержание (прогрессивная ставка и ресурсы по "
        "уровням) и износ (сроки по уровням) объединены в детерминированный контракт HouseBuilder и "
        "проверены командой меню BuildingMaintenanceChecks."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
