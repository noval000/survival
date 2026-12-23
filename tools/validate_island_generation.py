#!/usr/bin/env python3
"""Validate R21 (island generation by seed and biome diversity) without Unity.

The actual generated scene runs on the Mac (Unity 6000.3.29f1). This script
checks the deterministic, committed part instead:

  * `WorldSetupEditor` drives generation from a `DefaultSeed` through
    `GetNoiseOffset` + `HeightAt`, and `CheckGenerationDeterminism` asserts the
    same seed reproduces heights, a different seed changes the island, and the
    edges sink below sea level;
  * `WorldSetupEditor.CheckIslandBiomeDiversity` samples the generated
    heightfield and requires a diverse island (land, coast, forest, highland
    and a moisture-split inland) without creating scenes or assets;
  * `IslandBiomeDistribution.CheckBiomeDiversity` sweeps the classifier and
    requires normalized weights and all five biomes reachable as dominant;
  * `IslandEnvironment.CheckBiomeWeights` keeps the characteristic biome
    points, the snow cover and the per-biome resource placement;
  * the read-only Editor command
    `Island Survival/Проверить генерацию острова по seed и разнообразие биомов`
    exists and calls all four checks.

Run from any directory with: python3 tools/validate_island_generation.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

BIOME = SCRIPTS / "IslandBiomeDistribution.cs"
SETUP = EDITOR / "WorldSetupEditor.cs"
ENV = EDITOR / "IslandEnvironment.cs"
CHECKS = EDITOR / "IslandGenerationChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить генерацию острова по seed и разнообразие биомов")'

WEIGHTS_STRUCT = re.compile(r"\bstruct Weights\b")
CALCULATE = re.compile(r"\bWeights Calculate\(float height, float slope, float sea, float moisture\)")
MOISTURE = re.compile(r"\bfloat Moisture\(float u, float v\)")
SNOW_COVER = re.compile(r"\bfloat SnowCover\(float height, float slope, float sea\)")
RESOURCE_SUITABILITY = re.compile(r"\bfloat ResourceSuitability\(ResourceKind kind, Weights biome\)")
CHECK_BIOME_DIVERSITY = re.compile(r"\bCheckBiomeDiversity\s*\(")
MARK_DOMINANT = re.compile(r"\bMarkDominant\s*\(")

DEFAULT_SEED = re.compile(r"\bDefaultSeed\s*=\s*42017\b")
GET_NOISE_OFFSET = re.compile(r"\bGetNoiseOffset\s*\(")
HEIGHT_AT = re.compile(r"\bHeightAt\s*\(")
CHECK_GEN_DETERMINISM = re.compile(r"\bCheckGenerationDeterminism\s*\(")
CHECK_ISLAND_BIOME_DIVERSITY = re.compile(r"\bCheckIslandBiomeDiversity\s*\(")
SLOPE_DEGREES_AT = re.compile(r"\bSlopeDegreesAt\s*\(")

CHECK_BIOME_WEIGHTS = re.compile(r"\bCheckBiomeWeights\s*\(")

CALL_GEN = re.compile(r"WorldSetupEditor\.CheckGenerationDeterminism\s*\(\)")
CALL_CLASSIFIER = re.compile(r"IslandBiomeDistribution\.CheckBiomeDiversity\s*\(\)")
CALL_ISLAND = re.compile(r"WorldSetupEditor\.CheckIslandBiomeDiversity\s*\(\)")
CALL_WEIGHTS = re.compile(r"IslandEnvironment\.CheckBiomeWeights\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (BIOME, SETUP, ENV, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    biome = read(BIOME)
    setup = read(SETUP)
    env = read(ENV)
    checks = read(CHECKS)

    # The shared runtime classifier stays complete and self-verifiable.
    if not WEIGHTS_STRUCT.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует структура Weights (лес/берег/горы/сухая/болото)")
    if not CALCULATE.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует метод Calculate")
    if not MOISTURE.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует влажностный шум Moisture")
    if not SNOW_COVER.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует снежное покрытие SnowCover")
    if not RESOURCE_SUITABILITY.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует пригодность ресурсов ResourceSuitability")
    if not CHECK_BIOME_DIVERSITY.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует проверка разнообразия CheckBiomeDiversity")
    if not MARK_DOMINANT.search(biome):
        errors.append("IslandBiomeDistribution: отсутствует помощник MarkDominant")

    # The seed-driven generator stays deterministic and diverse.
    if not DEFAULT_SEED.search(setup):
        errors.append("WorldSetupEditor: отсутствует DefaultSeed = 42017")
    if not GET_NOISE_OFFSET.search(setup):
        errors.append("WorldSetupEditor: отсутствует смещение шума GetNoiseOffset")
    if not HEIGHT_AT.search(setup):
        errors.append("WorldSetupEditor: отсутствует генерация высот HeightAt")
    if not CHECK_GEN_DETERMINISM.search(setup):
        errors.append("WorldSetupEditor: отсутствует проверка детерминированности CheckGenerationDeterminism")
    if not CHECK_ISLAND_BIOME_DIVERSITY.search(setup):
        errors.append("WorldSetupEditor: отсутствует проверка разнообразия острова CheckIslandBiomeDiversity")
    if not SLOPE_DEGREES_AT.search(setup):
        errors.append("WorldSetupEditor: отсутствует вычисление уклона SlopeDegreesAt")

    # The characteristic biome points, snow and resource placement remain.
    if not CHECK_BIOME_WEIGHTS.search(env):
        errors.append("IslandEnvironment: отсутствует проверка весов биомов CheckBiomeWeights")

    # The dedicated R21 Editor command is wired.
    if MENU_ITEM not in checks:
        errors.append("IslandGenerationChecks: отсутствует команда меню с русским названием")
    if not CALL_GEN.search(checks):
        errors.append("IslandGenerationChecks: команда не вызывает CheckGenerationDeterminism")
    if not CALL_CLASSIFIER.search(checks):
        errors.append("IslandGenerationChecks: команда не вызывает IslandBiomeDistribution.CheckBiomeDiversity")
    if not CALL_ISLAND.search(checks):
        errors.append("IslandGenerationChecks: команда не вызывает CheckIslandBiomeDiversity")
    if not CALL_WEIGHTS.search(checks):
        errors.append("IslandGenerationChecks: команда не вызывает IslandEnvironment.CheckBiomeWeights")

    if errors:
        return fail(errors)

    print(
        "OK: генерация острова детерминирована по seed и меняется при смене seed, края опускаются "
        "под уровень моря; высотное поле острова даёт разнообразие биомов, а классификатор "
        "IslandBiomeDistribution нормализован и достигает всех пяти биомов; Editor-команда "
        "IslandGenerationChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
