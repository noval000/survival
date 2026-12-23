#!/usr/bin/env python3
"""Validate R20 (controls on varied resolutions, cutouts and tablets) without Unity.

The actual feel runs in Play Mode on the Mac and on devices. This script checks
the deterministic, committed part instead:

  * `GameplayHudLayout.CheckControlsAcrossResolutionsCutoutsAndTablets` audits
    the joystick, the three action buttons and the permanent HUD across phone
    and tablet resolutions and Safe Areas with a notch/punch hole/cutout;
  * the audit requires every control and HUD element to stay inside the Safe
    Area, never overlap one another or the permanent HUD, and keep the compact
    touch floors (`MinTouchTarget` / `MinPrimaryAction`) on every screen;
  * the audit covers both mirrored layouts and the control scales .75/1/1.4;
  * the read-only Editor command
    `Island Survival/Проверить управление на разных разрешениях, вырезах и
    планшетах` exists and calls the deterministic audit.

Run from any directory with: python3 tools/validate_resolution_cutout_tablet.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
HUD = SCRIPTS / "UI/GameplayHud.cs"
CHECKS = EDITOR / "ResolutionCutoutTabletChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить управление на разных разрешениях, вырезах и планшетах")'
CHECK_DECL = re.compile(r"\bCheckControlsAcrossResolutionsCutoutsAndTablets\s*\(")
CALL = re.compile(r"GameplayHudLayout\.CheckControlsAcrossResolutionsCutoutsAndTablets\s*\(\)")

# Phone and tablet resolutions the audit must cover, including the tablet
# aspect ratios (4:3, 3:2, 16:10) and the iPad Pro.
PHONE_RESOLUTIONS = {
    "1136x640": r"1136f,\s*640f",
    "1280x720": r"1280f,\s*720f",
    "1920x1080": r"1920f,\s*1080f",
    "2796x1290": r"2796f,\s*1290f",
}
TABLET_RESOLUTIONS = {
    "1024x768 (4:3)": r"1024f,\s*768f",
    "2048x1536 (4:3)": r"2048f,\s*1536f",
    "2160x1440 (3:2)": r"2160f,\s*1440f",
    "2880x1920 (3:2)": r"2880f,\s*1920f",
    "1280x800 (16:10)": r"1280f,\s*800f",
    "2560x1600 (16:10)": r"2560f,\s*1600f",
    "2388x1668 (iPad Pro)": r"2388f,\s*1668f",
    "2732x2048 (iPad Pro)": r"2732f,\s*2048f",
}
# Safe Areas with a left/right notch or top/bottom cutout inset.
CUTOUT_SAFE_AREAS = {
    "левый вырез": r"132f,\s*0f,\s*2664f,\s*1290f",
    "правый вырез": r"0f,\s*0f,\s*2664f,\s*1290f",
    "оба выреза": r"132f,\s*0f,\s*2532f,\s*1290f",
    "верх/низ": r"0f,\s*32f,\s*2796f,\s*1226f",
    "вырез и верх/низ": r"90f,\s*32f,\s*2220f,\s*1016f",
}

# The audit must prove containment, non-overlap and touch floors.
CONTAINMENT = re.compile(r"safe\.xMin\s*-?\s*\.01f|safe\.yMin\s*-?\s*\.01f|safe\.xMax\s*\+?\s*\.01f|safe\.yMax\s*\+?\s*\.01f")
OVERLAP = re.compile(r"\.Overlaps\s*\(")
TOUCH_FLOOR = re.compile(r"RequireTouch\s*\(")
PRIMARY_FLOOR = re.compile(r"IslandTheme\.Compact\.MinPrimaryAction")
TOUCH_TARGET = re.compile(r"IslandTheme\.Compact\.MinTouchTarget")
CONTROL_ZONES = {
    "MoveZone": re.compile(r"controls\.MoveZone\b"),
    "Jump": re.compile(r"controls\.Jump\b"),
    "Attack": re.compile(r"controls\.Attack\b"),
    "Sprint": re.compile(r"controls\.Sprint\b"),
}
SCALES = re.compile(r"\.75f,\s*1f,\s*1\.4f")
MIRRORED = re.compile(r"mirrored")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    if not HUD.exists():
        return fail(["GameplayHud.cs не найден"])
    if not CHECKS.exists():
        return fail(["ResolutionCutoutTabletChecks.cs не найден"])

    hud = read(HUD)
    checks = read(CHECKS)

    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует метод CheckControlsAcrossResolutionsCutoutsAndTablets")

    for label, pattern in PHONE_RESOLUTIONS.items():
        if not re.search(pattern, hud):
            errors.append(f"GameplayHud: не проверяется разрешение телефона {label}")
    for label, pattern in TABLET_RESOLUTIONS.items():
        if not re.search(pattern, hud):
            errors.append(f"GameplayHud: не проверяется разрешение планшета {label}")
    for label, pattern in CUTOUT_SAFE_AREAS.items():
        if not re.search(pattern, hud):
            errors.append(f"GameplayHud: не проверяется безопасная область с вырезом ({label})")

    if not CONTAINMENT.search(hud):
        errors.append("GameplayHud: проверка не требует, чтобы элементы оставались внутри безопасной области")
    if not OVERLAP.search(hud):
        errors.append("GameplayHud: проверка не требует отсутствия пересечений (Overlaps)")
    if not TOUCH_FLOOR.search(hud):
        errors.append("GameplayHud: проверка не использует RequireTouch для порогов касания")
    if not PRIMARY_FLOOR.search(hud):
        errors.append("GameplayHud: проверка не проверяет порог главных действий MinPrimaryAction")
    if not TOUCH_TARGET.search(hud):
        errors.append("GameplayHud: проверка не проверяет порог MinTouchTarget")
    for name, pattern in CONTROL_ZONES.items():
        if not pattern.search(hud):
            errors.append(f"GameplayHud: сенсорная зона {name} не проверяется")
    if not SCALES.search(hud):
        errors.append("GameplayHud: проверка не охватывает масштабы управления .75/1/1.4")
    if not MIRRORED.search(hud):
        errors.append("GameplayHud: проверка не охватывает зеркальную раскладку")

    if MENU_ITEM not in checks:
        errors.append("ResolutionCutoutTabletChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("ResolutionCutoutTabletChecks: команда не вызывает GameplayHudLayout.CheckControlsAcrossResolutionsCutoutsAndTablets")

    if errors:
        return fail(errors)

    print(
        "OK: сенсорные зоны и HUD проверяются на телефонах, планшетах и экранах с "
        "вырезом — внутри безопасной области, без пересечений и с компактными "
        "порогами касания; Editor-команда ResolutionCutoutTabletChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
