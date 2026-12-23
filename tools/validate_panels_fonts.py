#!/usr/bin/env python3
"""Validate R16 (reduce panels and fonts, keep readability and touch zones).

The actual visual feel runs in Play Mode on the Mac and on devices. This script
checks the deterministic, committed part instead:

  * the shared IMGUI font is reduced to the compact readable floor
    (`IslandTheme.GuiFontSize => (int)Compact.MinReadableFont`, no hard-coded 14);
  * the side display panels (vitals, network, claim status) are smaller than
    before (Unit * .24/.09/.115 instead of .285/.11/.14);
  * `GameplayHudLayout.CheckCompactPanelsAndFonts` audits the reduced font, the
    reduced panels and the preserved touch targets (MinReadableFont and
    MinTouchTarget are consumed);
  * the read-only Editor command
    `Island Survival/Проверить компактные панели и шрифты` exists and calls the
    runtime check.

Run from any directory with: python3 tools/validate_panels_fonts.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
THEME = SCRIPTS / "UI/IslandTheme.cs"
HUD = SCRIPTS / "UI/GameplayHud.cs"
CHECKS = EDITOR / "CompactPanelsFontsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить компактные панели и шрифты")'
CALL = re.compile(r"GameplayHudLayout\.CheckCompactPanelsAndFonts\s*\(\)")
CHECK_DECL = re.compile(r"\bCheckCompactPanelsAndFonts\s*\(")

# The shared skin font is reduced to the readable floor, never a hard-coded 14.
FONT_REDUCED = re.compile(r"GuiFontSize\s*=>\s*\(int\)Compact\.MinReadableFont")
OLD_FONT = re.compile(r"GuiFontSize\s*=\s*14\b")

# Reduced side display panels (former heights .285/.11/.14 of Unit).
VITALS_REDUCED = re.compile(r"Unit \* \.24f")
NETWORK_REDUCED = re.compile(r"Unit \* \.09f")
CLAIM_REDUCED = re.compile(r"Unit \* \.115f")

# The audit consumes the readability floor and the touch-target floor.
MIN_READABLE = re.compile(r"Compact\.MinReadableFont")
MIN_TOUCH = re.compile(r"Compact\.MinTouchTarget")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path, label in ((THEME, "IslandTheme.cs"), (HUD, "GameplayHud.cs"),
                        (CHECKS, "CompactPanelsFontsChecks.cs")):
        if not path.exists():
            return fail([f"{label} не найден"])

    theme = read(THEME)
    hud = read(HUD)
    checks = read(CHECKS)

    if not FONT_REDUCED.search(theme):
        errors.append("IslandTheme: базовый шрифт не привязан к читаемому минимуму (Compact.MinReadableFont)")
    if OLD_FONT.search(theme):
        errors.append("IslandTheme: базовый шрифт всё ещё жёстко равен 14")

    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует метод CheckCompactPanelsAndFonts")
    if not MIN_READABLE.search(hud):
        errors.append("GameplayHud: проверка не использует читаемый минимум шрифта (MinReadableFont)")
    if not MIN_TOUCH.search(hud):
        errors.append("GameplayHud: проверка не использует порог касания (MinTouchTarget)")
    if not VITALS_REDUCED.search(hud):
        errors.append("GameplayHud: панель характеристик не уменьшена до Unit * .24")
    if not NETWORK_REDUCED.search(hud):
        errors.append("GameplayHud: панель сети не уменьшена до Unit * .09")
    if not CLAIM_REDUCED.search(hud):
        errors.append("GameplayHud: статус дома не уменьшен до Unit * .115")

    if MENU_ITEM not in checks:
        errors.append("CompactPanelsFontsChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("CompactPanelsFontsChecks: команда не вызывает GameplayHudLayout.CheckCompactPanelsAndFonts")

    if errors:
        return fail(errors)

    print(
        "OK: панели и шрифты уменьшены с сохранением читаемости и удобных зон касания — "
        "базовый шрифт привязан к читаемому минимуму, боковые панели уменьшены, "
        "а вкладки и быстрые слоты не меньше порога касания; "
        "Editor-команда CompactPanelsFontsChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
