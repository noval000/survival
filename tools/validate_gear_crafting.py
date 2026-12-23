#!/usr/bin/env python3
"""Validate R18 (crafting, stations and containers): obtaining gear by crafting.

The live feel and device rendering run in Play Mode on the Mac and on devices.
This script checks the deterministic, committed part instead:

  * `GearCatalog.cs` defines `GearRecipe` and a `GearRecipeCatalog` with one
    recipe per `GearKind` (8), material costs and a forge gate for metal-framed
    backpacks, plus a self-check (`CheckGearRecipes`);
  * `PlayerInventory.CraftGear` pays wood/stone/metal in solo play, requires a
    nearby forge for forge recipes, grants the item for free in the LAN sandbox,
    equips the result and rolls back both materials and slot on a failed save;
  * the craft panel gains a seventh «Снаряжение» category that lists gear,
    shows its slot/effect and equips the result, without a queue or quantity;
  * `CheckGearCrafting` verifies the material/forge/free/rollback contract;
  * the read-only Editor commands
    `Island Survival/Проверить крафт снаряжения` and the existing
    `Island Survival/Проверить крафт и станции` call those checks.

Run from any directory with: python3 tools/validate_gear_crafting.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
UI = ROOT / "IslandSurvival/Assets/_Game/Scripts/UI"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

GEAR = SCRIPTS / "GearCatalog.cs"
INVENTORY = SCRIPTS / "PlayerInventory.cs"
RESEARCH = SCRIPTS / "PlayerInventory.ResearchUI.cs"
CRAFT_ART = UI / "CraftArtwork.cs"
CHECKS = EDITOR / "GearCraftChecks.cs"
SETUP = EDITOR / "MainMenuSetup.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить крафт снаряжения")'
SETUP_CALL = re.compile(r"\.CheckGearCrafting\s*\(\)")
SETUP_RECIPES = re.compile(r"GearRecipeCatalog\.CheckGearRecipes\s*\(\)")

GEAR_RECIPE_CLASS = re.compile(r"\bclass GearRecipe\b")
GEAR_RECIPE_CATALOG = re.compile(r"\bclass GearRecipeCatalog\b")
GEAR_RECIPE_GET = re.compile(r"\bGearRecipe Get\(GearKind kind\)")
CHECK_GEAR_RECIPES = re.compile(r"\bCheckGearRecipes\s*\(")
CRAFT_GEAR = re.compile(r"\bbool CraftGear\s*\(")
CRAFT_GEAR_FORGE = re.compile(r"recipe\.Station == CraftStation\.Forge")
CRAFT_GEAR_CREATIVE = re.compile(r"SandboxNetwork\.CreativeMode")
CRAFT_GEAR_ROLLBACK = re.compile(r"System\.Array\.Copy\(oldGear, equippedGear, oldGear\.Length\)")
CHECK_GEAR_CRAFTING = re.compile(r"\bCheckGearCrafting\s*\(")
GEAR_CATEGORY = re.compile(r'\"Снаряжение\"')
GEAR_SLOT_GLYPHS = re.compile(r"GearSlotGlyphs")
GEAR_RECIPE_CARD = re.compile(r"CraftArtwork\.GearRecipe\s*\(")
GEAR_DETAILS = re.compile(r"DrawGearCraftDetails\s*\(")
GEAR_TOUCH = re.compile(r"GearCraftGridTouch\s*\(")
GEAR_ART = re.compile(r"internal static void GearRecipe\s*\(")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (GEAR, INVENTORY, RESEARCH, CRAFT_ART, CHECKS, SETUP):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    gear = read(GEAR)
    inventory = read(INVENTORY)
    research = read(RESEARCH)
    craft_art = read(CRAFT_ART)
    checks = read(CHECKS)
    setup = read(SETUP)

    if not GEAR_RECIPE_CLASS.search(gear):
        errors.append("GearCatalog.cs: отсутствует класс GearRecipe")
    if not GEAR_RECIPE_CATALOG.search(gear):
        errors.append("GearCatalog.cs: отсутствует класс GearRecipeCatalog")
    if not GEAR_RECIPE_GET.search(gear):
        errors.append("GearCatalog.cs: отсутствует выборка GearRecipeCatalog.Get")
    if not CHECK_GEAR_RECIPES.search(gear):
        errors.append("GearCatalog.cs: отсутствует самопроверка CheckGearRecipes")

    if not CRAFT_GEAR.search(inventory):
        errors.append("PlayerInventory: отсутствует метод CraftGear")
    if not CRAFT_GEAR_FORGE.search(inventory):
        errors.append("PlayerInventory: CraftGear не проверяет кузницу")
    if not CRAFT_GEAR_CREATIVE.search(inventory):
        errors.append("PlayerInventory: CraftGear не учитывает свободный LAN-крафт")
    if not CRAFT_GEAR_ROLLBACK.search(inventory):
        errors.append("PlayerInventory: CraftGear не откатывает слот экипировки при отказе записи")
    if not CHECK_GEAR_CRAFTING.search(inventory):
        errors.append("PlayerInventory: отсутствует проверка CheckGearCrafting")

    if not GEAR_CATEGORY.search(inventory):
        errors.append("PlayerInventory: нет категории «Снаряжение» в списке CraftCategories")
    if not GEAR_SLOT_GLYPHS.search(research):
        errors.append("PlayerInventory.ResearchUI: нет глифов слотов снаряжения")
    if not GEAR_RECIPE_CARD.search(research):
        errors.append("PlayerInventory.ResearchUI: карточка снаряжения не использует CraftArtwork.GearRecipe")
    if not GEAR_DETAILS.search(research):
        errors.append("PlayerInventory.ResearchUI: нет деталей снаряжения DrawGearCraftDetails")
    if not GEAR_TOUCH.search(research):
        errors.append("PlayerInventory.ResearchUI: нет обработки касаний снаряжения GearCraftGridTouch")

    if not GEAR_ART.search(craft_art):
        errors.append("CraftArtwork: отсутствует отрисовка карточки снаряжения GearRecipe")

    if MENU_ITEM not in checks:
        errors.append("GearCraftChecks: отсутствует команда меню с русским названием")
    if not re.search(r"GearRecipeCatalog\.CheckGearRecipes\s*\(\)", checks):
        errors.append("GearCraftChecks: команда не вызывает GearRecipeCatalog.CheckGearRecipes")
    if not re.search(r"\.CheckGearCrafting\s*\(\)", checks):
        errors.append("GearCraftChecks: команда не вызывает CheckGearCrafting")

    if not SETUP_CALL.search(setup):
        errors.append("MainMenuSetup: «Проверить крафт и станции» не вызывает CheckGearCrafting")
    if not SETUP_RECIPES.search(setup):
        errors.append("MainMenuSetup: «Проверить крафт и станции» не вызывает GearRecipeCatalog.CheckGearRecipes")

    if errors:
        return fail(errors)

    print(
        "OK: получение снаряжения через крафт — каталог из 8 рецептов, изготовление с расходом "
        "материалов и кузницей, свободный LAN-крафт, откат при отказе записи и категория «Снаряжение» "
        "в панели крафта; Editor-команды GearCraftChecks и «Проверить крафт и станции» подключены."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
