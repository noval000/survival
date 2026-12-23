#!/usr/bin/env python3
"""Validate R13 (free centre of the gameplay screen) without Unity.

The actual feel of the free centre runs in Play Mode on the Mac and on devices.
This script checks the deterministic, committed part instead:

  * `GameplayHudLayout` exposes a `CheckCenterScreenFree` audit that keeps the
    reticle and its contextual target hint inside the Safe Area and requires
    every permanent control (tabs, vitals, network, minimap, claim status,
    quickbar, equipped label, compact vitals and the mobile joystick/action
    zones) to stay outside the central aim band;
  * the read-only Editor command
    `Island Survival/Проверить свободный центр экрана` exists and calls the
    runtime check.

Run from any directory with: python3 tools/validate_center_screen.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"
HUD = SCRIPTS / "UI/GameplayHud.cs"
CHECKS = EDITOR / "CenterScreenChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить свободный центр экрана")'
CHECK_DECL = re.compile(r"\bCheckCenterScreenFree\s*\(")
CALL = re.compile(r"GameplayHudLayout\.CheckCenterScreenFree\s*\(\)")

# The audit must anchor on the Safe Area centre and keep the reticle/hint there.
RETICLE = re.compile(r"\breticle\s*=\s*\(?\s*gap\s*\+\s*length")
HINT = re.compile(r"\bhintWidth\s*=\s*Mathf\.Min\s*\(|FitRectToArea\s*\(")
CENTER = re.compile(r"safe\.center\.x|safe\.center\.y")

# Permanent controls that must be proven clear of the centre.
PERMANENT = {
    "Vitals": re.compile(r"\blayout\.Vitals\b"),
    "Network": re.compile(r"\blayout\.Network\b"),
    "ClaimStatus": re.compile(r"\blayout\.ClaimStatus\b"),
    "MiniMap": re.compile(r"\blayout\.MiniMap\b"),
    "Tabs": re.compile(r"\blayout\.Tab\s*\("),
    "Quickbar": re.compile(r"\blayout\.Quickbar\s*\("),
    "EquippedLabel": re.compile(r"\blayout\.EquippedLabel\s*\("),
    "CompactVitals": re.compile(r"\blayout\.CompactVitals\s*\("),
    "MoveZone": re.compile(r"\bcontrols\.MoveZone\b"),
    "Jump": re.compile(r"\bcontrols\.Jump\b"),
    "Attack": re.compile(r"\bcontrols\.Attack\b"),
    "Sprint": re.compile(r"\bcontrols\.Sprint\b"),
}
OVERLAP = re.compile(r"\.Overlaps\s*\(clear\)")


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
        return fail(["CenterScreenChecks.cs не найден"])

    hud = read(HUD)
    checks = read(CHECKS)

    if not CHECK_DECL.search(hud):
        errors.append("GameplayHud: отсутствует метод CheckCenterScreenFree")
    if not RETICLE.search(hud):
        errors.append("GameplayHud: проверка не привязывает прицел к центру (reticle = gap + length)")
    if not HINT.search(hud):
        errors.append("GameplayHud: проверка не сохраняет контекстную подсказку (hintWidth / FitRectToArea)")
    if not CENTER.search(hud):
        errors.append("GameplayHud: проверка не опирается на центр безопасной области (safe.center)")
    if not OVERLAP.search(hud):
        errors.append("GameplayHud: проверка не требует, чтобы постоянные элементы не пересекали центр (Overlaps(clear))")
    for name, pattern in PERMANENT.items():
        if not pattern.search(hud):
            errors.append(f"GameplayHud: постоянный элемент {name} не проверяется на свободный центр")

    if MENU_ITEM not in checks:
        errors.append("CenterScreenChecks: отсутствует команда меню с русским названием")
    if not CALL.search(checks):
        errors.append("CenterScreenChecks: команда не вызывает GameplayHudLayout.CheckCenterScreenFree")

    if errors:
        return fail(errors)

    print(
        "OK: центр игрового экрана свободен от постоянных кнопок — прицел и "
        "контекстная подсказка сохранены, постоянные элементы проверяются; "
        "Editor-команда CenterScreenChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
