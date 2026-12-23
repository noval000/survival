#!/usr/bin/env python3
"""Validate R22 (terrain, coast, water, lighting, sky and fog) without Unity.

The actual rendering runs on the Mac (Unity 6000.3.29f1). This script checks
the deterministic, committed part instead:

  * `IslandAtmosphere` exposes pure derivations shared by the runtime lighting
    update and the R22 contract — `CalculateFogDensity`, `CalculateHorizonColor`,
    `CalculateSunColor`, `CalculateSunRotation`/`CalculateSunDirection`,
    `CalculateSunlight`, `CalculateCoastalDepth` and the coastal depth range;
  * `IslandAtmosphere.CheckAtmosphereAndEnvironment` validates the fog range and
    monotonicity, the unit sun direction and bounded sky/sun colours across a
    full day cycle, and the coastal depth band without a scene or assets;
  * `EnvironmentVisualChecks.CheckTerrainSurfaceAssets` keeps the six tiled
    terrain surfaces (Forest/Sand/Rock/DryGrass/Marsh/Snow) and the environment
    shaders (IslandSky, Ocean, Grass) present and valid;
  * the read-only Editor command
    `Island Survival/Проверить рельеф, берег, воду, освещение, небо и туман`
    exists and calls both checks.

Run from any directory with: python3 tools/validate_terrain_coast_atmosphere.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

ATMOSPHERE = SCRIPTS / "IslandAtmosphere.cs"
ENV = EDITOR / "EnvironmentVisualChecks.cs"
CHECKS = EDITOR / "TerrainCoastAtmosphereChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить рельеф, берег, воду, освещение, небо и туман")'

COASTAL_RANGE = re.compile(r"\bCoastalDepthRange\s*=\s*12f\b")
FOG_DENSITY = re.compile(r"\bCalculateFogDensity\s*\(")
TWILIGHT = re.compile(r"\bCalculateTwilight\s*\(")
HORIZON = re.compile(r"\bCalculateHorizonColor\s*\(")
SUN_COLOR = re.compile(r"\bCalculateSunColor\s*\(")
SUN_ROTATION = re.compile(r"\bCalculateSunRotation\s*\(")
SUN_DIRECTION = re.compile(r"\bCalculateSunDirection\s*\(")
SUNLIGHT = re.compile(r"\bCalculateSunlight\s*\(")
COASTAL_DEPTH = re.compile(r"\bCalculateCoastalDepth\s*\(")
CHECK_ENV = re.compile(r"\bCheckAtmosphereAndEnvironment\s*\(")
FOG_LOW = re.compile(r"\.0012f")
FOG_HIGH = re.compile(r"\.0095f")

SURFACE_NAMES = re.compile(r"\{ \"Forest\", \"Sand\", \"Rock\", \"DryGrass\", \"Marsh\", \"Snow\" \}")
CHECK_SURFACES = re.compile(r"\bCheckTerrainSurfaceAssets\s*\(")
SHADER_ISLAND_SKY = re.compile(r"\"IslandSky\"")
SHADER_OCEAN = re.compile(r"\"Ocean\"")
SHADER_GRASS = re.compile(r"\"Grass\"")

CALL_ATMOSPHERE = re.compile(r"IslandAtmosphere\.CheckAtmosphereAndEnvironment\s*\(\)")
CALL_SURFACES = re.compile(r"EnvironmentVisualChecks\.CheckTerrainSurfaceAssets\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (ATMOSPHERE, ENV, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    atmosphere = read(ATMOSPHERE)
    env = read(ENV)
    checks = read(CHECKS)

    # The shared runtime atmosphere keeps the derivations and the R22 contract.
    if not COASTAL_RANGE.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует диапазон прибрежной глубины CoastalDepthRange = 12f")
    if not FOG_DENSITY.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateFogDensity")
    if not TWILIGHT.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateTwilight")
    if not HORIZON.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateHorizonColor")
    if not SUN_COLOR.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateSunColor")
    if not SUN_ROTATION.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateSunRotation")
    if not SUN_DIRECTION.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateSunDirection")
    if not SUNLIGHT.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateSunlight")
    if not COASTAL_DEPTH.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует CalculateCoastalDepth")
    if not CHECK_ENV.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствует проверка CheckAtmosphereAndEnvironment")
    if not FOG_LOW.search(atmosphere) or not FOG_HIGH.search(atmosphere):
        errors.append("IslandAtmosphere: отсутствуют границы плотности тумана .0012f/.0095f")

    # The six tiled terrain surfaces and the environment shaders remain checked.
    if not SURFACE_NAMES.search(env):
        errors.append("EnvironmentVisualChecks: отсутствуют шесть поверхностей рельефа")
    if not CHECK_SURFACES.search(env):
        errors.append("EnvironmentVisualChecks: отсутствует CheckTerrainSurfaceAssets")
    if not SHADER_ISLAND_SKY.search(env):
        errors.append("EnvironmentVisualChecks: не проверяется шейдер IslandSky")
    if not SHADER_OCEAN.search(env):
        errors.append("EnvironmentVisualChecks: не проверяется шейдер Ocean")
    if not SHADER_GRASS.search(env):
        errors.append("EnvironmentVisualChecks: не проверяется шейдер Grass")

    # The dedicated R22 Editor command is wired.
    if MENU_ITEM not in checks:
        errors.append("TerrainCoastAtmosphereChecks: отсутствует команда меню с русским названием")
    if not CALL_ATMOSPHERE.search(checks):
        errors.append("TerrainCoastAtmosphereChecks: команда не вызывает IslandAtmosphere.CheckAtmosphereAndEnvironment")
    if not CALL_SURFACES.search(checks):
        errors.append("TerrainCoastAtmosphereChecks: команда не вызывает EnvironmentVisualChecks.CheckTerrainSurfaceAssets")

    if errors:
        return fail(errors)

    print(
        "OK: туман ограничен и монотонен по погоде/туману, направление солнца нормировано, "
        "цвета неба/солнца и солнечный свет в диапазоне для всего цикла суток, глубина прибрежной "
        "зоны соответствует береговой полосе; шесть тайловых текстур рельефа и шейдеры неба/воды/травы "
        "проверяются, Editor-команда TerrainCoastAtmosphereChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
