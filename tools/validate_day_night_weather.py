#!/usr/bin/env python3
"""Validate R27 (day/night cycle, weather and atmospheric effects) without Unity.

The actual sky, fog, rain/snow and lighting run on the Mac (Unity 6000.3.29f1).
This script checks the deterministic, committed part instead:

  * `IslandAtmosphere` keeps the world clock that wraps to a 24-hour day and
    derives the daylight factor (`clock`/`elevation`/`day`), the sun rotation
    and direction, the air temperature and the Russian weather labels;
  * `IslandAtmosphere.CheckDayNightCycle` validates the clock wrap, the
    day/night alternation, the sun sweep and 24-hour return, the temperature
    day/night profile and the exact weather labels;
  * `IslandAtmosphere.CheckWeatherCalculation` (existing) still validates the
    weather cycle states (rain/storm/fog/wind/snow/heat) and temperature range;
  * `IslandAtmosphere.CheckAtmosphereAndEnvironment` (existing) still validates
    the fog, sky, sun and coastal water ranges;
  * `SandboxNetwork.CheckClockSync` (existing) still validates the LAN clock
    range and smooth correction;
  * the read-only Editor command
    `Island Survival/Проверить цикл дня и ночи, погоду и атмосферные эффекты`
    exists and calls all four checks.

Run from any directory with: python3 tools/validate_day_night_weather.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

ATMOSPHERE = SCRIPTS / "IslandAtmosphere.cs"
NETWORK = SCRIPTS / "SandboxNetwork.cs"
CHECKS = EDITOR / "DayNightWeatherChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить цикл дня и ночи, погоду и атмосферные эффекты")'

# IslandAtmosphere day/night primitives and contract.
CLOCK_WRAP = re.compile(r"Mathf\.Repeat\(worldHours,24f\)")
ELEVATION = re.compile(r"Mathf\.Sin\(\(clock-6f\)\*Mathf\.PI/12f\)")
DAYLIGHT = re.compile(r"Mathf\.SmoothStep\(0,1,Mathf\.InverseLerp\(-\.12f,\.25f,elevation\)\)")
SUN_ROTATION = re.compile(r"\bCalculateSunRotation\s*\(")
SUN_DIRECTION = re.compile(r"\bCalculateSunDirection\s*\(")
AIR_TEMPERATURE = re.compile(r"\bCalculateAirTemperature\s*\(")
CHECK_DAY_NIGHT = re.compile(r"\bCheckDayNightCycle\s*\(")
CHECK_WEATHER = re.compile(r"\bCheckWeatherCalculation\s*\(")
CHECK_ENV = re.compile(r"\bCheckAtmosphereAndEnvironment\s*\(")

# Russian weather labels (UI is Russian per project rules).
LABEL_STORM = re.compile(r'"Шторм"')
LABEL_RAIN = re.compile(r'"Дождь"')
LABEL_FOG = re.compile(r'"Туман"')
LABEL_WIND = re.compile(r'"Ветрено"')
LABEL_CLEAR = re.compile(r'"Ясно"')
LABEL_SNOW = re.compile(r'"Снег"')

# SandboxNetwork LAN clock sync.
CHECK_CLOCK_SYNC = re.compile(r"\bCheckClockSync\s*\(")
SET_NETWORK_CLOCK = re.compile(r"\bSetNetworkClock\s*\(")
CORRECT_CLOCK = re.compile(r"\bCorrectClock\s*\(")
CLOCK_MESSAGE = re.compile(r'"sandbox\.clock"')

# Editor command wiring.
CALL_DAY_NIGHT = re.compile(r"IslandAtmosphere\.CheckDayNightCycle\s*\(\)")
CALL_WEATHER = re.compile(r"IslandAtmosphere\.CheckWeatherCalculation\s*\(\)")
CALL_ENV = re.compile(r"IslandAtmosphere\.CheckAtmosphereAndEnvironment\s*\(\)")
CALL_CLOCK = re.compile(r"SandboxNetwork\.CheckClockSync\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (ATMOSPHERE, NETWORK, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    atmosphere = read(ATMOSPHERE)
    network = read(NETWORK)
    checks = read(CHECKS)

    for pattern, label in (
        (CLOCK_WRAP, "IslandAtmosphere: часы не замыкаются на 24 часа (Mathf.Repeat(worldHours,24f))"),
        (ELEVATION, "IslandAtmosphere: отсутствует высота солнца (elevation)"),
        (DAYLIGHT, "IslandAtmosphere: отсутствует дневной фактор (day)"),
        (SUN_ROTATION, "IslandAtmosphere: отсутствует CalculateSunRotation"),
        (SUN_DIRECTION, "IslandAtmosphere: отсутствует CalculateSunDirection"),
        (AIR_TEMPERATURE, "IslandAtmosphere: отсутствует CalculateAirTemperature"),
        (CHECK_DAY_NIGHT, "IslandAtmosphere: отсутствует проверка CheckDayNightCycle"),
        (CHECK_WEATHER, "IslandAtmosphere: отсутствует проверка CheckWeatherCalculation"),
        (CHECK_ENV, "IslandAtmosphere: отсутствует проверка CheckAtmosphereAndEnvironment"),
    ):
        if not pattern.search(atmosphere):
            errors.append(label)

    for pattern, label in (
        (LABEL_STORM, "IslandAtmosphere: отсутствует подпись погоды «Шторм»"),
        (LABEL_RAIN, "IslandAtmosphere: отсутствует подпись погоды «Дождь»"),
        (LABEL_FOG, "IslandAtmosphere: отсутствует подпись погоды «Туман»"),
        (LABEL_WIND, "IslandAtmosphere: отсутствует подпись погоды «Ветрено»"),
        (LABEL_CLEAR, "IslandAtmosphere: отсутствует подпись погоды «Ясно»"),
        (LABEL_SNOW, "IslandAtmosphere: отсутствует подпись погоды «Снег»"),
    ):
        if not pattern.search(atmosphere):
            errors.append(label)

    for pattern, label in (
        (CHECK_CLOCK_SYNC, "SandboxNetwork: отсутствует проверка CheckClockSync"),
        (SET_NETWORK_CLOCK, "SandboxNetwork: отсутствует SetNetworkClock"),
        (CORRECT_CLOCK, "SandboxNetwork: отсутствует CorrectClock"),
        (CLOCK_MESSAGE, "SandboxNetwork: отсутствует сообщение синхронизации часов sandbox.clock"),
    ):
        if not pattern.search(network):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("DayNightWeatherChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (CALL_DAY_NIGHT, "DayNightWeatherChecks: не вызывается IslandAtmosphere.CheckDayNightCycle"),
        (CALL_WEATHER, "DayNightWeatherChecks: не вызывается IslandAtmosphere.CheckWeatherCalculation"),
        (CALL_ENV, "DayNightWeatherChecks: не вызывается IslandAtmosphere.CheckAtmosphereAndEnvironment"),
        (CALL_CLOCK, "DayNightWeatherChecks: не вызывается SandboxNetwork.CheckClockSync"),
    ):
        if not pattern.search(checks):
            errors.append(label)

    if errors:
        return fail(errors)

    print(
        "OK: цикл дня и ночи (замыкание на 24 часа, чередование дня и ночи, движение и "
        "возврат солнца, температура), погода (русские подписи и цикл состояний) и "
        "атмосферные эффекты (туман, небо, солнце, береговая вода) покрыты "
        "детерминированными проверками, сетовой синхронизацией часов и командой меню."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
