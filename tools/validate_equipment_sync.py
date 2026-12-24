#!/usr/bin/env python3
"""Validate R34 (movement, state and equipment sync) without Unity.

The committed block makes the equipped gear set part of the LAN pose, so peers
show the same worn gear and the host can apply armor to incoming melee/raid
damage. The runtime and the Editor check share one source of truth:

  * `PoseSample` carries the five gear slots (head/body/legs/feet/backpack) in
    addition to position, rotation, health and the selected quickbar item;
  * `EncodeGear`/`DecodeGear`/`ValidGearInSlot` encode and validate the set, and
    `Receive` applies it to the peer avatar through `CharacterBody.SetGear`;
  * `GearCatalog.ArmorRatingOf` is the single armor total used by both
    `PlayerInventory.ArmorRating` and the host's `PeerArmorRating`, and
    `ReduceDamageByArmor`/`SendVitalsState`/`ApplyRaidDamage` apply it to
    incoming damage;
  * the deterministic check `SandboxNetwork.CheckEquipmentSync` asserts the pose
    round-trip, armor reduction and the gear overlay on the avatar;
  * the read-only Editor command
    `Island Survival/Проверить синхронизацию перемещения, состояния и экипировки`
    calls that check;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_equipment_sync.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

NETWORK = PLAYER / "SandboxNetwork.cs"
CATALOG = PLAYER / "GearCatalog.cs"
INVENTORY = PLAYER / "PlayerInventory.cs"
CHECKS = EDITOR / "EquipmentSyncChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить синхронизацию перемещения, состояния и экипировки")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (NETWORK, CATALOG, INVENTORY, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    network = read(NETWORK)
    catalog = read(CATALOG)
    inventory = read(INVENTORY)
    checks = read(CHECKS)

    for pattern, label in (
        (r"private const int PoseBytes = sizeof\(ulong\) \+ 8 \* sizeof\(float\) \+ sizeof\(int\) \+ GearCatalog\.SlotCount \* sizeof\(int\);",
         "SandboxNetwork: поза не расширена набором экипировки"),
        (r"public int gearHead;", "SandboxNetwork: поза не несёт слот Head"),
        (r"public int gearBackpack;", "SandboxNetwork: поза не несёт слот Backpack"),
        (r"public GearKind\?\[\] GearSet\(\)", "SandboxNetwork: отсутствует восстановление набора экипировки"),
        (r"internal static GearKind\? DecodeGear\(int value, EquipSlot slot\)",
         "SandboxNetwork: отсутствует декодирование экипировки"),
        (r"internal static int EncodeGear\(GearKind\? kind\)",
         "SandboxNetwork: отсутствует кодирование экипировки"),
        (r"private static bool ValidGearInSlot\(int value, int slot\)",
         "SandboxNetwork: отсутствует проверка слота экипировки"),
        (r"private readonly Dictionary<ulong,GearKind\?\[\]> peerGear=new\(\);",
         "SandboxNetwork: отсутствует набор экипировки peer"),
        (r"peerGear\[id\] = gearSet;", "SandboxNetwork: набор экипировки peer не сохраняется"),
        (r"body\.SetGear\(gearSet\);", "SandboxNetwork: экипировка peer не применяется к аватару"),
        (r"private int PeerArmorRating\(ulong id\)",
         "SandboxNetwork: отсутствует показатель брони peer"),
        (r"internal static float ReduceDamageByArmor\(float damage,int armorRating\)",
         "SandboxNetwork: отсутствует снижение урона бронёй"),
        (r"damage = ReduceDamageByArmor\(damage, PeerArmorRating\(target\)\);",
         "SandboxNetwork: урон по peer не снижается бронёй"),
        (r"internal static void CheckEquipmentSync\(\)",
         "SandboxNetwork: отсутствует проверка синхронизации экипировки"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    for pattern, label in (
        (r"public static int ArmorRatingOf\(GearKind\?\[\] equipped\)",
         "GearCatalog: отсутствует единый источник суммы брони"),
    ):
        if not re.search(pattern, catalog):
            errors.append(label)

    if not re.search(r"public int ArmorRating => GearCatalog\.ArmorRatingOf\(equippedGear\);", inventory):
        errors.append("PlayerInventory: ArmorRating не использует единый источник GearCatalog.ArmorRatingOf")

    if MENU_ITEM not in checks:
        errors.append("EquipmentSyncChecks: отсутствует команда меню с русским названием")
    if not re.search(r"SandboxNetwork\.CheckEquipmentSync\(\)", checks):
        errors.append("EquipmentSyncChecks: не вызывается проверка синхронизации экипировки")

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
        "OK: синхронизация экипировки (поза несёт набор GearCatalog, Encode/Decode/ValidGearInSlot), "
        "снижение входящего урона бронёй на хосте (PeerArmorRating + ReduceDamageByArmor в SendVitalsState/ApplyRaidDamage), "
        "наложение набора на аватар (CharacterBody.SetGear), единый источник суммы брони (GearCatalog.ArmorRatingOf) "
        "и детерминированная проверка CheckEquipmentSync объявлены, подключены к рантайму и покрыты командой меню; "
        "GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
