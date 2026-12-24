#!/usr/bin/env python3
"""Validate R29 (crafting, queues, material consumption and storage).

The live craft loop, queue, material spend and storage transfers run in Play Mode
on the Mac and on devices. This script checks the deterministic, committed part:

  * `ItemCatalog.cs` exposes a self-check `RecipeCatalog.CheckRecipes` that
    validates every regular recipe (valid output, non-negative wood/stone/metal,
    positive finite duration, known station) and keeps the forge/research gates
    declared (WoodenSpear/RaidGrenade/RaidCharge = forge; BuildingHammer/
    WoodenSpear/WoodenStorage = research);
  * `PlayerInventory.CheckCraftQueueStorage` fills the previously uncovered
    edges of the contract: the metal-spending path (Lockpick), the fixed 5-job
    queue limit (a sixth job is rejected without consuming materials) and the
    output-blocked guard (a full inventory keeps the finished item instead of
    losing it);
  * the existing `CheckCraftAndWearSave` (wood/stone craft, queue order, cancel,
    wear, forge gate) and `CheckStorageSave` (12/30/48-slot storage, transfers,
    quick transfer) cover the rest;
  * the read-only Editor command
    `Island Survival/Проверить крафт, очереди, расход материалов и хранение`
    (`CraftQueueStorageChecks.cs`) calls all of the above.

Run from any directory with: python3 tools/validate_craft_queue_storage.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

ITEM_CATALOG = SCRIPTS / "ItemCatalog.cs"
INVENTORY = SCRIPTS / "PlayerInventory.cs"
CHECKS = EDITOR / "CraftQueueStorageChecks.cs"
CHECKS_META = EDITOR / "CraftQueueStorageChecks.cs.meta"

MENU_ITEM = 'MenuItem("Island Survival/Проверить крафт, очереди, расход материалов и хранение")'
GUID_RE = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.M)

CHECK_RECIPES = re.compile(r"\bCheckRecipes\s*\(")
FORGE_GATED = re.compile(r"ForgeGatedRecipes")
RESEARCH_GATED = re.compile(r"ResearchGatedRecipes")

CHECK_QUEUE = re.compile(r"\bCheckCraftQueueStorage\s*\(")
METAL_PATH = re.compile(r"RecipeCatalog\.Get\(ResourceKind\.Lockpick\)")
QUEUE_LIMIT = re.compile(r"QueueLimit")
OUTPUT_BLOCKED = re.compile(r"outputBlocked")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (ITEM_CATALOG, INVENTORY, CHECKS, CHECKS_META):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    item_catalog = read(ITEM_CATALOG)
    inventory = read(INVENTORY)
    checks = read(CHECKS)
    meta = read(CHECKS_META)

    if not CHECK_RECIPES.search(item_catalog):
        errors.append("ItemCatalog.cs: отсутствует самопроверка RecipeCatalog.CheckRecipes")
    if not FORGE_GATED.search(item_catalog):
        errors.append("ItemCatalog.cs: CheckRecipes не закрепляет рецепты кузницы (ForgeGatedRecipes)")
    if not RESEARCH_GATED.search(item_catalog):
        errors.append("ItemCatalog.cs: CheckRecipes не закрепляет рецепты исследования (ResearchGatedRecipes)")

    if not CHECK_QUEUE.search(inventory):
        errors.append("PlayerInventory: отсутствует проверка CheckCraftQueueStorage")
    if not METAL_PATH.search(inventory):
        errors.append("PlayerInventory: CheckCraftQueueStorage не проверяет расход металла (Lockpick)")
    if not QUEUE_LIMIT.search(inventory):
        errors.append("PlayerInventory: CheckCraftQueueStorage не проверяет лимит очереди (QueueLimit)")
    if not OUTPUT_BLOCKED.search(inventory):
        errors.append("PlayerInventory: CheckCraftQueueStorage не проверяет блокировку выдачи (outputBlocked)")

    if MENU_ITEM not in checks:
        errors.append("CraftQueueStorageChecks: отсутствует команда меню с русским названием")
    if not re.search(r"RecipeCatalog\.CheckRecipes\s*\(\)", checks):
        errors.append("CraftQueueStorageChecks: команда не вызывает RecipeCatalog.CheckRecipes")
    if not re.search(r"\.CheckCraftAndWearSave\s*\(\)", checks):
        errors.append("CraftQueueStorageChecks: команда не вызывает CheckCraftAndWearSave")
    if not re.search(r"\.CheckCraftQueueStorage\s*\(\)", checks):
        errors.append("CraftQueueStorageChecks: команда не вызывает CheckCraftQueueStorage")
    if not re.search(r"\.CheckStorageSave\s*\(\)", checks):
        errors.append("CraftQueueStorageChecks: команда не вызывает CheckStorageSave")

    guid_match = GUID_RE.search(meta)
    if not guid_match:
        errors.append("CraftQueueStorageChecks.cs.meta: отсутствует guid")

    if errors:
        return fail(errors)

    print(
        "OK: крафт, очереди, расход материалов и хранение — каталог рецептов, металлический "
        "расход, лимит очереди, блокировка выдачи при заполненном инвентаре, существующие "
        "проверки крафта/износа и хранилища; Editor-команда CraftQueueStorageChecks подключена."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
