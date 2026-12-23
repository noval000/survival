#!/usr/bin/env python3
"""Validate the unified compact-minimalist interface style (R11) without Unity.

The visual acceptance of the style runs on the Mac and on devices. This script
checks the deterministic, committed part instead:

  * the compact metric tokens live once in `IslandTheme.Compact` with sane
    values (touch-target floor, readable-font floor, panel-ratio caps, corner
    radius band);
  * the tokens are actually consumed by the read-only Editor command
    `Island Survival/Проверить единый компактный стиль интерфейса`;
  * the style is unified — screens draw through the shared `IslandTheme` /
    `IslandArt` system, only the theme resolves fonts, and no screen declares
    its own static palette colour.

Run from any directory with: python3 tools/validate_ui_compact_style.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
THEME = SCRIPTS / "UI/IslandTheme.cs"
CHECKS = EDITOR / "CompactStyleChecks.cs"

# Files allowed to own colours/fonts: the shared palette/art system and the two
# procedural (non-UI) generators. Everything else must stay theme-neutral.
ART_FILES = {
    "UI/IslandTheme.cs",
    "UI/IslandArt.cs",
    "UI/IslandButton.cs",
    "UI/HudArtwork.cs",
    "UI/CraftArtwork.cs",
    "UI/SystemArtwork.cs",
    "UI/StationArtwork.cs",
    "UI/InventoryArtwork.cs",
    "UI/ConstructionArtwork.cs",
    "UI/ConnectionArtwork.cs",
    "Player/IslandAudio.cs",
    "Player/IslandAtmosphere.cs",
}

# Only the theme may resolve fonts; screens use IslandTheme.RegularFont/BoldFont.
FONT_ALLOWLIST = {"UI/IslandTheme.cs"}

# Screens that must visibly use the shared theme (not bypass it).
# The MainMenu presentation lives in its partial files; the state-only
# MainMenu.cs part legitimately holds no drawing code and is not listed.
SCREEN_FILES = [
    "UI/MainMenu.Access.cs",
    "UI/MainMenu.Presentation.cs",
    "UI/GameplayHud.cs",
    "Player/SurvivalVitals.cs",
    "Player/PlayerInventory.cs",
    "Player/PlayerInventory.Panel.cs",
    "Player/PlayerInventory.Storage.cs",
    "Player/PlayerInventory.ResearchUI.cs",
    "Player/HouseBuilder.cs",
    "Player/GamePause.cs",
    "Player/ResourceGatherer.cs",
    "Player/MobileControls.cs",
]

FIELD = re.compile(
    r"\b(MinTouchTarget|MinPrimaryAction|MinReadableFont|"
    r"MaxPanelWidthRatio|MaxPanelHeightRatio|MinCornerRadius|MaxCornerRadius)"
    r"\s*=\s*([0-9]*\.?[0-9]+)f"
)
# A screen declaring its own static palette colour is a divergent style.
STATIC_COLOR = re.compile(r"\bstatic\s+(?:readonly\s+)?Color\b")
FONT_LOAD = re.compile(r"Resources\.Load<Font>|GetBuiltinResource<Font>|LegacyRuntime")
MENU_ITEM = re.compile(
    r'MenuItem\("Island Survival/Проверить единый компактный стиль интерфейса"\)'
)


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def compact_tokens(text: str) -> dict[str, float]:
    return {name: float(value) for name, value in FIELD.findall(text)}


def rel(path: Path) -> str:
    return path.relative_to(SCRIPTS).as_posix()


def main() -> int:
    errors: list[str] = []

    if not THEME.exists() or not CHECKS.exists():
        print("Ошибка: не найдены IslandTheme.cs или CompactStyleChecks.cs.")
        return 1

    # --- Token contract ------------------------------------------------------
    tokens = compact_tokens(read(THEME))
    required = {
        "MinTouchTarget", "MinPrimaryAction", "MinReadableFont",
        "MaxPanelWidthRatio", "MaxPanelHeightRatio", "MinCornerRadius",
        "MaxCornerRadius",
    }
    for name in sorted(required - tokens.keys()):
        errors.append(f"IslandTheme.Compact: отсутствует токен {name}")

    if required <= tokens.keys():
        if not 40.0 <= tokens["MinTouchTarget"] <= 56.0:
            errors.append(f"IslandTheme.Compact: MinTouchTarget вне [40, 56]: {tokens['MinTouchTarget']}")
        if tokens["MinPrimaryAction"] < tokens["MinTouchTarget"]:
            errors.append("IslandTheme.Compact: MinPrimaryAction < MinTouchTarget")
        if not 10.0 <= tokens["MinReadableFont"] <= 18.0:
            errors.append(f"IslandTheme.Compact: MinReadableFont вне [10, 18]: {tokens['MinReadableFont']}")
        if not 0.5 < tokens["MaxPanelWidthRatio"] < 1.0:
            errors.append(f"IslandTheme.Compact: MaxPanelWidthRatio вне (0.5, 1): {tokens['MaxPanelWidthRatio']}")
        if not 0.5 < tokens["MaxPanelHeightRatio"] < 1.0:
            errors.append(f"IslandTheme.Compact: MaxPanelHeightRatio вне (0.5, 1): {tokens['MaxPanelHeightRatio']}")
        if not 2.0 <= tokens["MinCornerRadius"] <= tokens["MaxCornerRadius"] <= 24.0:
            errors.append("IslandTheme.Compact: неверный диапазон радиуса скругления")

    # --- Tokens are consumed by the Editor command ---------------------------
    checks_text = read(CHECKS)
    if not MENU_ITEM.search(checks_text):
        errors.append("CompactStyleChecks: отсутствует команда меню с русским названием")
    for name in sorted(required):
        if not re.search(rf"IslandTheme\.Compact\.{name}\b", checks_text):
            errors.append(f"CompactStyleChecks: токен {name} не используется проверкой")

    # --- Unified typography and palette -------------------------------------
    font_files: list[str] = []
    palette_files: list[str] = []
    for path in sorted(SCRIPTS.rglob("*.cs")):
        name = rel(path)
        text = read(path)
        if name not in FONT_ALLOWLIST and FONT_LOAD.search(text):
            font_files.append(name)
        if name not in ART_FILES and STATIC_COLOR.search(text):
            palette_files.append(name)

    for name in font_files:
        errors.append(f"{name}: экран подключает собственный шрифт — используйте IslandTheme")
    for name in palette_files:
        errors.append(f"{name}: экран задаёт собственную палитру — используйте IslandTheme/IslandArt")

    # --- Screens actually use the shared theme ------------------------------
    for name in SCREEN_FILES:
        path = SCRIPTS / name
        if not path.exists():
            errors.append(f"{name}: экранный файл отсутствует")
            continue
        text = read(path)
        if "IslandTheme" not in text and "IslandArt" not in text:
            errors.append(f"{name}: экран не использует общую тему IslandTheme/IslandArt")

    # --- Report -------------------------------------------------------------
    if errors:
        print(f"{len(errors)} problem(s) found:")
        for error in errors:
            print("  " + error)
        return 1

    print(
        "OK: единый компактный стиль — "
        f"{len(tokens)} токенов IslandTheme.Compact корректны, "
        "палитра и типографика едины, экраны используют общую тему; "
        "Editor-команда CompactStyleChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
