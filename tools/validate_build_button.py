#!/usr/bin/env python3
"""Validate R14 (one «Построить» button with a compact construction selection).

The actual one-tap build flow runs in Play Mode on the Mac and on devices. This
script checks the deterministic, committed part instead:

  * `HouseBuilder` keeps a single «Построить» control — the build tab — and the
    placement checkmark replaces attack in the same touch rectangle;
  * the five construction pieces are presented as a compact, comfortably
    tappable selection inside the right build panel (card height at or above
    the 44 px touch floor on the smallest supported landscape);
  * `ConstructionHudLayout.CheckSingleBuildButton` audits the tab size (a
    primary thumb action) and the compact card geometry;
  * the read-only Editor command
    `Island Survival/Проверить одну кнопку «Построить»` exists and calls the
    runtime check.

Run from any directory with: python3 tools/validate_build_button.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
HUD = SCRIPTS / "UI/GameplayHud.cs"
BUILDER = SCRIPTS / "Player/HouseBuilder.cs"
CHECKS = EDITOR / "BuildButtonChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить одну кнопку «Построить»")'
CHECK_DECL = re.compile(r"\bCheckSingleBuildButton\s*\(")
CALL = re.compile(r"ConstructionHudLayout\.CheckSingleBuildButton\s*\(\)")

# The tab becomes a close action when the picker or placement is active.
BUILD_TAB = re.compile(r'GameplayHud\.Tab\(ToggleRect,\s*Active\s*\?\s*"Закрыть"\s*:\s*"Построить"')
PLACE_ACTION = re.compile(r'HudArtwork\.Placement\(PlaceRect,\s*RotateRect,\s*CanConfirm\)')
ATTACK_TARGET = re.compile(r'PlaceRect\s*=>\s*MobileControls\.ToGuiSafeArea\(MobileControls\.Layout\.Attack,\s*Screen\.height\)')

# Five compact construction cards fill the right build panel.
PIECE_NAMES = re.compile(r'"Фундамент",\s*"Стена",\s*"Проём",\s*"Дверь",\s*"Крыша"')
SELECTION_LOOP = re.compile(r"for\s*\(int\s+i\s*=\s*0;\s*i\s*<\s*Names\.Length;\s*i\+\+\)")
CARD_ROW = re.compile(r"layout\.Right\(i\)")

# The card height meets the 44 px touch floor on 1136x640 (0.069 * 640 = 44.2).
# R30 shifted the cards down below the new panel heading; the height is unchanged.
CARD_HEIGHT = re.compile(r"Right\(int\s+index\)\s*=>\s*R\(\.796f,\s*\.251f\s*\+\s*index\s*\*\s*\.072f,\s*\.187f,\s*\.069f\)")

# The audit must treat the tab as a primary action and the cards as touch targets.
PRIMARY = re.compile(r"IslandTheme\.Compact\.MinPrimaryAction")
TOUCH = re.compile(r"IslandTheme\.Compact\.MinTouchTarget")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path, label in ((HUD, "GameplayHud.cs"), (BUILDER, "HouseBuilder.cs"),
                        (CHECKS, "BuildButtonChecks.cs")):
        if not path.exists():
            return fail([f"{label} не найден"])

    hud = read(HUD)
    builder = read(BUILDER)
    checks = read(CHECKS)

    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует метод CheckSingleBuildButton")
    if not PRIMARY.search(hud):
        errors.append("GameplayHud: проверка не требует главный размер кнопки «Построить» (MinPrimaryAction)")
    if not TOUCH.search(hud):
        errors.append("GameplayHud: проверка не требует порог касания карточек (MinTouchTarget)")
    if not CARD_HEIGHT.search(hud):
        errors.append("GameplayHud: высота карточки выбора меньше компактного порога касания")

    if not BUILD_TAB.search(builder):
        errors.append("HouseBuilder: нет единственной вкладки «Построить»")
    if not PLACE_ACTION.search(builder) or not ATTACK_TARGET.search(builder):
        errors.append("HouseBuilder: галочка должна заменять удар в той же зоне касания")
    if 'ConstructionArtwork.Command(PlaceRect' in builder or 'if (confirm && CanConfirm) Place();' not in builder:
        errors.append("HouseBuilder: дублирование кнопки или отсутствует проверка разрешения установки")
    build_labels = builder.count('"Построить"')
    if build_labels != 1:
        errors.append(f"HouseBuilder: ожидалась ровно одна кнопка «Построить», найдено {build_labels}")
    if not PIECE_NAMES.search(builder):
        errors.append("HouseBuilder: отсутствуют пять конструкций (Фундамент/Стена/Проём/Дверь/Крыша)")
    if not SELECTION_LOOP.search(builder) or not CARD_ROW.search(builder):
        errors.append("HouseBuilder: компактный выбор не рисует пять карточек через layout.Right(i)")

    if MENU_ITEM not in checks:
        errors.append("BuildButtonChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("BuildButtonChecks: команда не вызывает ConstructionHudLayout.CheckSingleBuildButton")

    if errors:
        return fail(errors)

    print(
        "OK: одна кнопка «Построить» открывает компактный выбор из пяти конструкций — "
        "галочка заменяет удар, карточки компактны и не меньше "
        "порога касания; Editor-команда BuildButtonChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
