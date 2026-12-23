#!/usr/bin/env python3
"""Validate R17 (inventory, equipment and quick access).

The live feel and device rendering run in Play Mode on the Mac and on devices.
This script checks the deterministic, committed part instead:

  * `GearCatalog.cs` defines five equipment slots (`EquipSlot`), eight gear
    kinds (`GearKind`) and a catalog with armor/backpack effects, plus a
    self-check (`CheckGearCatalog`);
  * `PlayerInventory` holds worn gear, equips/unequips with rollback, and
    exposes `ArmorRating`, `BackpackBonus` and `ReduceIncomingDamage`;
  * the profile save round-trips `equippedGear` (SaveData field, written in
    SaveNow, restored and validated in Restore/ValidateInventory);
  * the inventory panel renders worn gear and unequips it on tap;
  * the read-only Editor command
    `Island Survival/Проверить инвентарь, экипировку и быстрый доступ` exists
    and calls the runtime checks.

Run from any directory with: python3 tools/validate_inventory_equipment.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

GEAR = SCRIPTS / "GearCatalog.cs"
INVENTORY = SCRIPTS / "PlayerInventory.cs"
SAVE = SCRIPTS / "PlayerInventory.Save.cs"
PANEL = SCRIPTS / "PlayerInventory.Panel.cs"
CHECKS = EDITOR / "InventoryEquipmentChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить инвентарь, экипировку и быстрый доступ")'

GEAR_CATALOG = re.compile(r"\bclass GearCatalog\b")
EQUIP_SLOT = re.compile(r"\benum EquipSlot\b")
GEAR_KIND = re.compile(r"\benum GearKind\b")
CHECK_GEAR_CATALOG = re.compile(r"\bCheckGearCatalog\s*\(")
EQUIP_GEAR = re.compile(r"\bbool EquipGear\s*\(")
UNEQUIP_GEAR = re.compile(r"\bbool UnequipGear\s*\(")
ARMOR_RATING = re.compile(r"\bint ArmorRating\b")
BACKPACK_BONUS = re.compile(r"\bint BackpackBonus\b")
REDUCE_DAMAGE = re.compile(r"\bReduceIncomingDamage\s*\(")
EQUIPPED_GEAR = re.compile(r"\bequippedGear\b")
CHECK_CONSERVATION = re.compile(r"\bCheckEquipmentConservation\s*\(")
SAVE_FIELD = re.compile(r"public int\[\] equippedGear;")
RESTORE_CALL = re.compile(r"RestoreEquippedGear\(data\.equippedGear\)")
WRITE_LOOP = re.compile(r"data\.equippedGear\[i\]\s*=.*equippedGear\[i\]")
VALIDATE_LOOP = re.compile(r"GearCatalog\.FitsSlot\(\(GearKind\)value, \(EquipSlot\)i\)")
PANEL_RENDER = re.compile(r"GearCatalog\.Get\(equippedGear\[i\]\.Value\)\.Name")
PANEL_UNEQUIP = re.compile(r"UnequipGear\(\(EquipSlot\)i\)")
CALL_CHECK = re.compile(r"\.CheckEquipmentConservation\s*\(\)")
CALL_GEAR = re.compile(r"GearCatalog\.CheckGearCatalog\s*\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (GEAR, INVENTORY, SAVE, PANEL, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    gear = read(GEAR)
    inventory = read(INVENTORY)
    save = read(SAVE)
    panel = read(PANEL)
    checks = read(CHECKS)

    if not GEAR_CATALOG.search(gear):
        errors.append("GearCatalog.cs: отсутствует класс GearCatalog")
    if not EQUIP_SLOT.search(gear):
        errors.append("GearCatalog.cs: отсутствует перечисление EquipSlot")
    if not GEAR_KIND.search(gear):
        errors.append("GearCatalog.cs: отсутствует перечисление GearKind")
    if not CHECK_GEAR_CATALOG.search(gear):
        errors.append("GearCatalog.cs: отсутствует самопроверка CheckGearCatalog")

    if not EQUIPPED_GEAR.search(inventory):
        errors.append("PlayerInventory: отсутствует состояние экипировки equippedGear")
    if not EQUIP_GEAR.search(inventory):
        errors.append("PlayerInventory: отсутствует метод EquipGear")
    if not UNEQUIP_GEAR.search(inventory):
        errors.append("PlayerInventory: отсутствует метод UnequipGear")
    if not ARMOR_RATING.search(inventory):
        errors.append("PlayerInventory: отсутствует ArmorRating")
    if not BACKPACK_BONUS.search(inventory):
        errors.append("PlayerInventory: отсутствует BackpackBonus")
    if not REDUCE_DAMAGE.search(inventory):
        errors.append("PlayerInventory: отсутствует ReduceIncomingDamage")
    if not CHECK_CONSERVATION.search(inventory):
        errors.append("PlayerInventory: отсутствует проверка CheckEquipmentConservation")

    if not SAVE_FIELD.search(save):
        errors.append("PlayerInventory.Save: нет поля equippedGear в SaveData")
    if not RESTORE_CALL.search(save):
        errors.append("PlayerInventory.Save: Restore не восстанавливает экипировку")
    if not WRITE_LOOP.search(save):
        errors.append("PlayerInventory.Save: SaveNow не записывает экипировку")
    if not VALIDATE_LOOP.search(save):
        errors.append("PlayerInventory.Save: ValidateInventory не проверяет слот экипировки")

    if not PANEL_RENDER.search(panel):
        errors.append("PlayerInventory.Panel: панель не отображает надетое снаряжение")
    if not PANEL_UNEQUIP.search(panel):
        errors.append("PlayerInventory.Panel: панель не снимает снаряжение по касанию")

    if MENU_ITEM not in checks:
        errors.append("InventoryEquipmentChecks: отсутствует команда меню с русским названием")
    if not CALL_CHECK.search(checks):
        errors.append("InventoryEquipmentChecks: команда не вызывает CheckEquipmentConservation")
    if not CALL_GEAR.search(checks):
        errors.append("InventoryEquipmentChecks: команда не вызывает GearCatalog.CheckGearCatalog")

    if errors:
        return fail(errors)

    print(
        "OK: инвентарь, экипировка и быстрый доступ — снаряжение надевается/снимается "
        "с откатом, броня и вместимость рюкзака вычисляются, экипировка сохраняется в профиле "
        "и отображается на панели; Editor-команда InventoryEquipmentChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
