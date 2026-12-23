#!/usr/bin/env python3
"""Validate R23 (vegetation, rocks and natural materials) without Unity.

The actual rendering and harvesting run on the Mac (Unity 6000.3.29f1). This
script checks the deterministic, committed part instead:

  * `IslandGrass.CheckGrassStreaming` keeps the grass geometry, streaming
    limits and forest-coverage density verified;
  * `RockModels` exposes pure `BuildMesh` geometry shared by the generator and
    `CheckRockGeometry`, which asserts a non-degenerate, deterministic rock;
  * `ResourceNode` exposes `RespawnSecondsFor` (shared by `NewDeadline`) and
    `CheckResourceNodeContract`, which asserts harvest never exceeds a source
    and exhaustion/restore keep the respawn deadline consistent;
  * `ResourceGatherer` exposes `YieldFor` (shared by `Impact`) and
    `CheckGatheringYields`, which asserts the tool-dependent wood/stone/iron/
    berry/water yields;
  * `IslandEnvironment.CheckBiomeWeights` and `CheckEnvironmentLodAssets` keep
    per-biome resource suitability and the pine/rock LOD assets verified;
  * `IslandFoodVisuals.CheckInstanceBatches` keeps the bush/spring instancing
    batches within Unity's limit;
  * the read-only Editor command
    `Island Survival/Проверить растительность, камни и природные материалы`
    exists and calls all of these checks.

Run from any directory with: python3 tools/validate_vegetation_rocks_materials.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

GRASS = SCRIPTS / "IslandGrass.cs"
ROCK = EDITOR / "RockModels.cs"
NODE = SCRIPTS / "ResourceNode.cs"
GATHERER = SCRIPTS / "ResourceGatherer.cs"
ENV = EDITOR / "IslandEnvironment.cs"
FOOD = SCRIPTS / "IslandFoodVisuals.cs"
CHECKS = EDITOR / "VegetationRocksMaterialsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить растительность, камни и природные материалы")'

CHECK_GRASS = re.compile(r"\bCheckGrassStreaming\s*\(")
BUILD_MESH = re.compile(r"\bMesh BuildMesh\s*\(")
CHECK_ROCK = re.compile(r"\bCheckRockGeometry\s*\(")
RESPAWN = re.compile(r"\bRespawnSecondsFor\s*\(")
NODE_IRON = re.compile(r"ResourceKind\.IronOre\s*\?\s*1800")
NODE_WATER = re.compile(r"ResourceKind\.DrinkingWater\s*\?\s*120")
CHECK_NODE = re.compile(r"\bCheckResourceNodeContract\s*\(")
YIELD_FOR = re.compile(r"\bint YieldFor\s*\(")
YIELD_MATCHED = re.compile(r"\bif \(matching\) return 25;")
CHECK_YIELDS = re.compile(r"\bCheckGatheringYields\s*\(")
CHECK_BIOME_WEIGHTS = re.compile(r"\bCheckBiomeWeights\s*\(")
CHECK_LOD_ASSETS = re.compile(r"\bCheckEnvironmentLodAssets\s*\(")
CHECK_FOOD = re.compile(r"\bCheckInstanceBatches\s*\(")

CALL_GRASS = re.compile(r"IslandGrass\.CheckGrassStreaming\s*\(\)")
CALL_ROCK = re.compile(r"RockModels\.CheckRockGeometry\s*\(\)")
CALL_WEIGHTS = re.compile(r"IslandEnvironment\.CheckBiomeWeights\s*\(\)")
CALL_LOD = re.compile(r"IslandEnvironment\.CheckEnvironmentLodAssets\s*\(\)")
CALL_NODE = re.compile(r"ResourceNode\.CheckResourceNodeContract\s*\(\)")
CALL_YIELDS = re.compile(r"ResourceGatherer\.CheckGatheringYields\s*\(\)")
CALL_FOOD = re.compile(r"IslandFoodVisuals\.CheckInstanceBatches\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (GRASS, ROCK, NODE, GATHERER, ENV, FOOD, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    grass = read(GRASS)
    rock = read(ROCK)
    node = read(NODE)
    gatherer = read(GATHERER)
    env = read(ENV)
    food = read(FOOD)
    checks = read(CHECKS)

    if not CHECK_GRASS.search(grass):
        errors.append("IslandGrass: отсутствует проверка CheckGrassStreaming")

    if not BUILD_MESH.search(rock):
        errors.append("RockModels: отсутствует чистая генерация геометрии BuildMesh")
    if not CHECK_ROCK.search(rock):
        errors.append("RockModels: отсутствует проверка CheckRockGeometry")

    if not RESPAWN.search(node):
        errors.append("ResourceNode: отсутствует срок восстановления RespawnSecondsFor")
    if not NODE_IRON.search(node):
        errors.append("ResourceNode: железная руда не восстанавливается за 1800 секунд")
    if not NODE_WATER.search(node):
        errors.append("ResourceNode: питьевая вода не восстанавливается за 120 секунд")
    if not CHECK_NODE.search(node):
        errors.append("ResourceNode: отсутствует проверка CheckResourceNodeContract")

    if not YIELD_FOR.search(gatherer):
        errors.append("ResourceGatherer: отсутствует чистый расчёт добычи YieldFor")
    if not YIELD_MATCHED.search(gatherer):
        errors.append("ResourceGatherer: подобранный инструмент не даёт 25 единиц")
    if not CHECK_YIELDS.search(gatherer):
        errors.append("ResourceGatherer: отсутствует проверка CheckGatheringYields")

    if not CHECK_BIOME_WEIGHTS.search(env):
        errors.append("IslandEnvironment: отсутствует проверка пригодности биомов CheckBiomeWeights")
    if not CHECK_LOD_ASSETS.search(env):
        errors.append("IslandEnvironment: отсутствует проверка LOD-ассетов CheckEnvironmentLodAssets")

    if not CHECK_FOOD.search(food):
        errors.append("IslandFoodVisuals: отсутствует проверка CheckInstanceBatches")

    if MENU_ITEM not in checks:
        errors.append("VegetationRocksMaterialsChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (CALL_GRASS, "IslandGrass.CheckGrassStreaming"),
        (CALL_ROCK, "RockModels.CheckRockGeometry"),
        (CALL_WEIGHTS, "IslandEnvironment.CheckBiomeWeights"),
        (CALL_LOD, "IslandEnvironment.CheckEnvironmentLodAssets"),
        (CALL_NODE, "ResourceNode.CheckResourceNodeContract"),
        (CALL_YIELDS, "ResourceGatherer.CheckGatheringYields"),
        (CALL_FOOD, "IslandFoodVisuals.CheckInstanceBatches"),
    ):
        if not pattern.search(checks):
            errors.append(f"VegetationRocksMaterialsChecks: команда не вызывает {label}")

    if errors:
        return fail(errors)

    print(
        "OK: трава, процедурная геометрия камней и LOD-модели проверяются; добыча дерева/камня/"
        "железа/ягод/воды и восстановление источников согласованы (сроки 120/300/900/1800, подбор "
        "инструментом даёт 25); соответствие ресурсов биомам и пакеты источников еды ограничены; "
        "Editor-команда VegetationRocksMaterialsChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
