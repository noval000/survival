#!/usr/bin/env python3
"""Validate R12 (gameplay action buttons on the right) without Unity.

The actual thumb reach and comfort run in Play Mode on the Mac and on devices.
This script checks the deterministic, committed part instead:

  * the three action buttons (attack/jump/sprint) are laid out on the right
    side of the default right-handed control layout while the joystick stays on
    the left — mirrored flips them horizontally;
  * the read-only Editor command
    `Island Survival/Проверить расположение кнопок действий справа` exists and
    calls the runtime check;
  * the runtime check consumes the compact touch-target tokens
    `IslandTheme.Compact.MinPrimaryAction` and `MinTouchTarget`.

Run from any directory with: python3 tools/validate_action_buttons_right.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
CONTROLS = SCRIPTS / "Player/MobileControls.cs"
CHECKS = EDITOR / "ActionButtonsRightChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить расположение кнопок действий справа")'
CHECK_DECL = re.compile(r"\bCheckActionButtonsRight\s*\(")
CALL = re.compile(r"MobileControls\.CheckActionButtonsRight\s*\(\)")
MIN_PRIMARY = re.compile(r"IslandTheme\.Compact\.MinPrimaryAction")
MIN_TOUCH = re.compile(r"IslandTheme\.Compact\.MinTouchTarget")

# The default (non-mirrored) branch must anchor the action buttons on the right
# (xMax) and the joystick home on the left (xMin); mirrored is the reflection.
OUTER_RIGHT = re.compile(
    r"edge\s*=\s*mirrored\s*\?\s*safe\.xMin\s*:\s*safe\.xMax\s*;\s*"
    r"float\s+inward\s*=\s*mirrored\s*\?\s*unit\s*:\s*-unit"
)
HOME_LEFT = re.compile(
    r"Home\s*=\s*new\s+Vector2\(\s*mirrored\s*\?\s*safe\.xMax\s*-\s*unit\s*\*\s*\.23f"
    r"\s*:\s*safe\.xMin\s*\+\s*unit\s*\*\s*\.23f"
)


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    if not CONTROLS.exists():
        return fail(["MobileControls.cs не найден"])
    if not CHECKS.exists():
        return fail(["ActionButtonsRightChecks.cs не найден"])

    controls = read(CONTROLS)
    checks = read(CHECKS)

    if not CHECK_DECL.search(controls):
        errors.append("MobileControls: отсутствует метод CheckActionButtonsRight")
    if not OUTER_RIGHT.search(controls) or any(
        name + " = Around(new Vector2(edge + inward * " not in controls
        for name in ("Attack", "Jump", "Sprint", "Rotate")
    ):
        errors.append("MobileControls: кнопки действий не закреплены справа в обычной раскладке")
    if not HOME_LEFT.search(controls):
        errors.append("MobileControls: джойстик не закреплён слева в обычной раскладке")
    if not MIN_PRIMARY.search(controls):
        errors.append("MobileControls: проверка не использует IslandTheme.Compact.MinPrimaryAction")
    if not MIN_TOUCH.search(controls):
        errors.append("MobileControls: проверка не использует IslandTheme.Compact.MinTouchTarget")

    if MENU_ITEM not in checks:
        errors.append("ActionButtonsRightChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("ActionButtonsRightChecks: команда не вызывает MobileControls.CheckActionButtonsRight")

    if errors:
        return fail(errors)

    print(
        "OK: игровые кнопки действий закреплены справа, джойстик слева; "
        "Editor-команда и проверка компактных зон касания подключены."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
