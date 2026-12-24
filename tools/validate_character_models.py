#!/usr/bin/env python3
"""Validate R31 (character, hand, gear models and animations) without Unity.

Until authored rigged meshes and animation clips are imported (docs/3d-assets.md),
the committed block is a deterministic procedural fallback: a humanoid body, a
first-person hand, procedural gear shapes for the eight crafted items and a
procedural walk pose, all sharing one source of truth between runtime and the
Editor checks. This validator confirms:

  * `CharacterBody` declares the body proportions and the walk pose
    (`TotalHeight`, `ArmSwing`/`LegSwing`, `CheckCharacterBodyContract`) and is
    wired into the remote avatar instead of the old capsule;
  * `HandModel` replaces the first-person sphere with a palm + fingers hand;
  * `GearVisual` maps every `GearKind` to its `EquipSlot` shape and grows the
    backpacks with their bonus;
  * the read-only Editor command
    `Island Survival/Проверить модели персонажей, рук, экипировки и анимаций`
    calls the three contract checks;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_character_models.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

BODY = PLAYER / "CharacterBody.cs"
HAND = PLAYER / "HandModel.cs"
GEAR = PLAYER / "GearVisual.cs"
CATALOG = PLAYER / "GearCatalog.cs"
NETWORK = PLAYER / "SandboxNetwork.cs"
TOOLVIEW = PLAYER / "ToolView.cs"
CHECKS = EDITOR / "CharacterModelChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить модели персонажей, рук, экипировки и анимаций")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (BODY, HAND, GEAR, CATALOG, NETWORK, TOOLVIEW, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    body = read(BODY)
    hand = read(HAND)
    gear = read(GEAR)
    catalog = read(CATALOG)
    network = read(NETWORK)
    toolview = read(TOOLVIEW)
    checks = read(CHECKS)

    for pattern, label in (
        (r"internal const float TotalHeight = 1.8f;", "CharacterBody: отсутствует TotalHeight=1.8"),
        (r"internal const float ArmSwingAmplitude = 0.55f;", "CharacterBody: отсутствует амплитуда рук"),
        (r"internal const float LegSwingAmplitude = 0.45f;", "CharacterBody: отсутствует амплитуда ног"),
        (r"internal static float ArmSwing\(float phase, float blend\)", "CharacterBody: отсутствует ArmSwing"),
        (r"internal static float LegSwing\(float phase, float blend\)", "CharacterBody: отсутствует LegSwing"),
        (r"internal void Build\(\)", "CharacterBody: отсутствует Build"),
        (r"internal void ApplyPose\(float blend, float phase\)", "CharacterBody: отсутствует ApplyPose"),
        (r"internal void SetGear\(GearKind\?\[\] equipped\)", "CharacterBody: отсутствует SetGear"),
        (r"GearVisual\.Attach\(transform, kind\.Value\)", "CharacterBody: SetGear не использует GearVisual.Attach"),
        (r"internal static void CheckCharacterBodyContract\(\)", "CharacterBody: отсутствует проверка договора"),
    ):
        if not re.search(pattern, body):
            errors.append(label)

    for pattern, label in (
        (r"internal const int FingerCount = 4;", "HandModel: отсутствует FingerCount=4"),
        (r"internal static GameObject Create\(Transform parent, Material skin, bool firstPerson\)",
         "HandModel: отсутствует Create"),
        (r"internal static void CheckHandContract\(\)", "HandModel: отсутствует проверка договора"),
    ):
        if not re.search(pattern, hand):
            errors.append(label)

    gear_kinds = re.findall(r"\bClothCap\b|\bClothJacket\b|\bClothPants\b|\bClothBoots\b|"
                            r"\bSmallPack\b|\bMediumPack\b|\bLargePack\b|\bHikingPack\b", catalog)
    gear_cases = re.findall(r"case GearKind\.\w+:", gear)
    if len(set(gear_kinds)) != 8:
        errors.append("GearCatalog: перечисление GearKind содержит не 8 предметов")
    if len(gear_cases) != 8 or len(set(gear_cases)) != 8:
        errors.append(f"GearVisual: не покрыты все 8 предметов снаряжения ({len(gear_cases)})")

    for pattern, label in (
        (r"internal static GearShape Shape\(GearKind kind\)", "GearVisual: отсутствует Shape"),
        (r"internal static Vector3 Offset\(EquipSlot slot\)", "GearVisual: отсутствует Offset"),
        (r"internal static GameObject Attach\(Transform body, GearKind kind\)", "GearVisual: отсутствует Attach"),
        (r"internal static void CheckGearContract\(\)", "GearVisual: отсутствует проверка договора"),
        (r"shape\.Slot != definition\.Slot", "GearVisual: не сверяется слот снаряжения"),
        (r"previousBackpack", "GearVisual: не проверяется рост рюкзаков"),
    ):
        if not re.search(pattern, gear):
            errors.append(label)

    if re.search(r"CreatePrimitive\(PrimitiveType\.Capsule\)", network):
        errors.append("SandboxNetwork: аватар всё ещё создаётся капсулой")
    for pattern, label in (
        (r"avatar\.AddComponent<CharacterBody>\(\)", "SandboxNetwork: аватар не использует CharacterBody"),
        (r"body\.Build\(\);", "SandboxNetwork: тело аватара не строится"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if re.search(r"CreatePrimitive\(PrimitiveType\.Sphere\)", toolview):
        errors.append("ToolView: кисть всё ещё создаётся сферой")
    if not re.search(r"HandModel\.Create\(pivot, skin, true\)", toolview):
        errors.append("ToolView: кисть не использует HandModel.Create")

    if MENU_ITEM not in checks:
        errors.append("CharacterModelChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (r"CharacterBody\.CheckCharacterBodyContract\(\)", "CharacterModelChecks: не вызывается проверка тела"),
        (r"HandModel\.CheckHandContract\(\)", "CharacterModelChecks: не вызывается проверка кисти"),
        (r"GearVisual\.CheckGearContract\(\)", "CharacterModelChecks: не вызывается проверка снаряжения"),
    ):
        if not re.search(pattern, checks):
            errors.append(label)

    meta_paths = list((ROOT / "IslandSurvival/Assets").rglob("*.meta"))
    try:
        guids = validate_meta_guids(meta_paths)
    except (OSError, UnicodeError, ValueError) as error:
        errors.append(f"Ошибка метаданных Unity: {error}")
    else:
        print(f"Уникальные GUID метаданных: {len(guids)}")

    if errors:
        return fail(errors)

    print(
        "OK: процедурная модель персонажа (тело + поза ходьбы), кисть от первого лица, "
        "формы восьми предметов снаряжения и команда меню объявлены, подключены к рантайму "
        "и покрыты детерминированными проверками; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
