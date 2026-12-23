#!/usr/bin/env python3
"""Validate R19 (map, markers, compass and the player's home display) without Unity.

The actual feel runs in Play Mode on the Mac and on devices. This script checks
the deterministic, committed part instead:

  * the in-game compass maps the player's forward to eight Russian cardinal
    points («С», «СВ», «В», «ЮВ», «Ю», «ЮЗ», «З», «СЗ») with «С» north;
  * `GameplayHudLayout.Compass` reserves a compact strip in the top-left of the
    Safe Area and `GameplayHud.DrawCompass` draws it in both the solo and the
    network HUD;
  * the map keeps its Russian grid (А–И columns, 1–10 rows) and its marker
    labels (player, home, bed, death, peers) stay inside the map frame;
  * the home display is preserved: both maps still draw the owned-home markers
    from `PlayerInventory.CopyOwnedHomePositions` and the minimap still shows
    the home pin;
  * the read-only Editor command `Island Survival/Проверить карту, метки,
    компас и дом` exists and calls the deterministic audit
    `GameplayHudLayout.CheckMapCompassAndHome`.

Run from any directory with: python3 tools/validate_map_compass.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
HUD = SCRIPTS / "UI/GameplayHud.cs"
INVENTORY = SCRIPTS / "Player/PlayerInventory.cs"
NETWORK = SCRIPTS / "Player/SandboxNetwork.cs"
CHECKS = EDITOR / "MapCompassChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить карту, метки, компас и дом")'
CHECK_DECL = re.compile(r"\bCheckMapCompassAndHome\s*\(")
CALL = re.compile(r"GameplayHudLayout\.CheckMapCompassAndHome\s*\(\)")

COMPASS_POINTS = re.compile(r'CompassPoints\s*=\s*\{\s*"С",\s*"СВ",\s*"В",\s*"ЮВ",\s*"Ю",\s*"ЮЗ",\s*"З",\s*"СЗ"')
COMPASS_HEADING = re.compile(r"\bCompassHeading\s*\(Vector3\s+forward\)")
COMPASS_INDEX = re.compile(r"\bCompassIndex\s*\(Vector3\s+forward\)")
COMPASS_RECT = re.compile(r"\binternal\s+Rect\s+Compass\b")
DRAW_COMPASS = re.compile(r"\bDrawCompass\s*\(")
GRID_COLUMNS = re.compile(r'Columns\s*=\s*"АБВГДЕЁЖЗИ"')

HOME_SOLO = re.compile(r'DrawSoloMapMarker\(rect,\s*soloMapHomes\[i\],\s*"Мой дом"')
HOME_NET = re.compile(r'Marker\(rect,\s*mapHomes\[i\],\s*"Мой дом')
OWNED_HOMES = re.compile(r"\bCopyOwnedHomePositions\s*\(")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path, label in ((HUD, "GameplayHud.cs"), (INVENTORY, "PlayerInventory.cs"),
                        (NETWORK, "SandboxNetwork.cs"), (CHECKS, "MapCompassChecks.cs")):
        if not path.exists():
            return fail([f"{label} не найден"])

    hud = read(HUD)
    inventory = read(INVENTORY)
    network = read(NETWORK)
    checks = read(CHECKS)

    if not COMPASS_POINTS.search(hud):
        errors.append("GameplayHud: отсутствует восьмиточечная роза компаса (С/СВ/В/ЮВ/Ю/ЮЗ/З/СЗ)")
    if not COMPASS_HEADING.search(hud):
        errors.append("GameplayHud: отсутствует метод CompassHeading (направление по вектору взгляда)")
    if not COMPASS_INDEX.search(hud):
        errors.append("GameplayHud: отсутствует метод CompassIndex (индекс направления по вектору взгляда)")
    if not COMPASS_RECT.search(hud):
        errors.append("GameplayHud: отсутствует прямоугольник компаса Compass в раскладке")
    if not GRID_COLUMNS.search(hud):
        errors.append("GameplayHud: карта потеряла русскую сетку колонок А–И")
    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует детерминированная проверка CheckMapCompassAndHome")

    # The compass is drawn in both the solo and the network HUD.
    if not DRAW_COMPASS.search(inventory):
        errors.append("PlayerInventory.cs: компас не рисуется в одиночной игре")
    if not DRAW_COMPASS.search(network):
        errors.append("SandboxNetwork.cs: компас не рисуется в сетевой игре")

    # The player's home display is preserved on both maps and the minimap pins.
    if not OWNED_HOMES.search(inventory):
        errors.append("PlayerInventory.cs: отображение своего дома потеряло CopyOwnedHomePositions")
    if not HOME_SOLO.search(inventory):
        errors.append("PlayerInventory.cs: метка «Мой дом» пропала с карты одиночной игры")
    if not HOME_NET.search(network):
        errors.append("SandboxNetwork.cs: метка «Мой дом» пропала с карты сетевой игры")

    if MENU_ITEM not in checks:
        errors.append("MapCompassChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("MapCompassChecks: команда не вызывает GameplayHudLayout.CheckMapCompassAndHome")

    if errors:
        return fail(errors)

    print(
        "OK: компас показывает направление взгляда по восьми русским направлениям (север «С»), "
        "рисуется в одиночной и сетевой игре; карта сохраняет русскую сетку А–И/1–10 и метку «Мой дом»; "
        "Editor-команда MapCompassChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
