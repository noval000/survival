#!/usr/bin/env python3
"""Validate R15 (no duplicate buttons; actions shown by situation) without Unity.

The actual feel runs in Play Mode on the Mac and on devices. This script checks
the deterministic, committed part instead:

  * the map has a single tappable entry — the «Карта» tab — and the minimap is a
    read-only display (`MapHit` no longer counts the minimap, and neither the solo
    map nor the network map draws a clickable `GUI.Button` over the minimap);
  * `GameplayHudLayout.CheckNoDuplicateButtons` audits the six distinct navigation
    tabs, the single map entry and the situational action lane (station placement/
    consume and pickup) staying clear of permanent controls, the quickbar and the
    mobile thumb zones;
  * the context actions (research/forge near a station, storage open near a
    container, station placement, consume, pickup) remain guarded by situation;
  * the read-only Editor command
    `Island Survival/Проверить отсутствие дублирующих кнопок` exists and calls the
    runtime check.

Run from any directory with: python3 tools/validate_no_duplicate_buttons.py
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
CHECKS = EDITOR / "NoDuplicateButtonsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить отсутствие дублирующих кнопок")'
CHECK_DECL = re.compile(r"\bCheckNoDuplicateButtons\s*\(")
CALL = re.compile(r"GameplayHudLayout\.CheckNoDuplicateButtons\s*\(\)")

# Single map entry: MapHit resolves only to the map tab, not the minimap.
MAP_HIT_TAB = re.compile(r"\bMapHit\(Vector2\s+point\)\s*=>\s*Tab\(HudTab\.Map\)\.Contains\(point\)")
MINIMAP_BUTTON = re.compile(r"GUI\.Button\(\s*layout\.MiniMap\s*,")

# The minimap stays drawn as a display, in both solo and network HUDs.
MINIMAP_DISPLAY_SOLO = re.compile(r"GameplayHud\.MiniMap\(layout\.MiniMap,\s*soloMapTexture")
MINIMAP_DISPLAY_NET = re.compile(r"GameplayHud\.MiniMap\(layout\.MiniMap,\s*mapTexture")

# The situational lane and the single-entry contract are exercised by the audit.
SITUATIONAL = re.compile(r"\bhud\.StationAction\s*\(|construction\.Pickup")
TABS_DISTINCT = re.compile(r"hud\.Tab\(\(HudTab\)i\)\.Overlaps\(hud\.Tab\(\(HudTab\)j\)\)")
SINGLE_MAP = re.compile(r"hud\.Tab\(HudTab\.Map\)\.Overlaps\(hud\.MiniMap\)")

# Context actions are shown only by situation.
GUARDS = {
    "NearStation": re.compile(r"\bNearStation\s*\("),
    "FindStorage": re.compile(r"\bFindStorage\s*\("),
    "StationSelected": re.compile(r"\bStationSelected\b"),
    "ConsumableSelected": re.compile(r"\bConsumableSelected\b"),
    "FindDropped": re.compile(r"\bFindDropped\s*\("),
}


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
                        (NETWORK, "SandboxNetwork.cs"), (CHECKS, "NoDuplicateButtonsChecks.cs")):
        if not path.exists():
            return fail([f"{label} не найден"])

    hud = read(HUD)
    inventory = read(INVENTORY)
    network = read(NETWORK)
    checks = read(CHECKS)

    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует метод CheckNoDuplicateButtons")
    if not MAP_HIT_TAB.search(hud):
        errors.append("GameplayHud: MapHit должен ссылаться только на вкладку «Карта» (единая точка входа)")
    if not TABS_DISTINCT.search(hud):
        errors.append("GameplayHud: проверка не требует различия шести вкладок навигации")
    if not SINGLE_MAP.search(hud):
        errors.append("GameplayHud: проверка не требует, чтобы мини-карта не дублировала кнопку карты")
    if not SITUATIONAL.search(hud):
        errors.append("GameplayHud: проверка не охватывает ситуативные действия (установка/использование, подбор)")

    # The minimap is a read-only display: no clickable button over it anywhere.
    for path, label in ((INVENTORY, "PlayerInventory.cs"), (NETWORK, "SandboxNetwork.cs")):
        if MINIMAP_BUTTON.search(read(path)):
            errors.append(f"{label}: мини-карта остаётся кликабельной кнопкой (дублирует вкладку «Карта»)")
    if not MINIMAP_DISPLAY_SOLO.search(inventory):
        errors.append("PlayerInventory.cs: мини-карта одиночной игры больше не рисуется как индикатор")
    if not MINIMAP_DISPLAY_NET.search(network):
        errors.append("SandboxNetwork.cs: мини-карта сетевой игры больше не рисуется как индикатор")

    for name, pattern in GUARDS.items():
        if not pattern.search(inventory):
            errors.append(f"PlayerInventory.cs: ситуативное действие {name} больше не связано с условием")

    if MENU_ITEM not in checks:
        errors.append("NoDuplicateButtonsChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("NoDuplicateButtonsChecks: команда не вызывает GameplayHudLayout.CheckNoDuplicateButtons")

    if errors:
        return fail(errors)

    print(
        "OK: у карты одна точка входа (вкладка «Карта»), мини-карта — только индикатор; "
        "шесть вкладок навигации различны, ситуативные действия (установка/использование, подбор) "
        "остаются по ситуации и не пересекаются с постоянными элементами; "
        "Editor-команда NoDuplicateButtonsChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
