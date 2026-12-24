#!/usr/bin/env python3
"""Validate R26 (character needs, eating, rest and healing) without Unity.

Needs (hunger/thirst/stamina decay and the climate/comfort model), eating
(berries, cooked berries, water) and healing (bandage that also stops bleeding)
already existed. The missing part was an explicit «отдых» action: the sleeping
bag was only a respawn anchor, so rest now recovers health and stamina near a
placed bag while food and water keep draining. The deterministic, committed part
checked here is:

  * `SurvivalVitals` declares the rest contract (`CanRest`, `NearRestPlace`,
    `RestHealthPerSecond`, `RestStaminaPerSecond`, `RestProximity`), the transient
    `Resting` state, the toggle (`TryToggleRest`/`EndRest`), the tick
    (`TickRest`) and the Editor checks (`CheckRestContract`, `CheckRestTick`,
    `CheckRestRecovery`);
  * `PlayerController` keeps the player from sprinting/jumping while resting;
  * `PlayerInventory` wires the «Отдых»/«Встать» context action (touch and the
    `E` key) onto the same action slot the consume action uses;
  * the read-only Editor command
    `Island Survival/Проверить потребности, питание, отдых и лечение` exists and
    calls the needs/eating/healing/rest checks;
  * the food/water/bandage/sleeping-bag items stay declared with Russian names.

Run from any directory with: python3 tools/validate_character_needs.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

VITALS = SCRIPTS / "SurvivalVitals.cs"
CONTROLLER = SCRIPTS / "PlayerController.cs"
INVENTORY = SCRIPTS / "PlayerInventory.cs"
CATALOG = SCRIPTS / "ItemCatalog.cs"
CHECKS = EDITOR / "CharacterNeedsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить потребности, питание, отдых и лечение")'

# SurvivalVitals rest contract.
RESTING = re.compile(r"public bool Resting\s*\{get;private set;\}")
REST_PROXIMITY = re.compile(r"internal const float RestProximity=3f;")
REST_HEALTH = re.compile(r"internal const float RestHealthPerSecond=1\.5f;")
REST_STAMINA = re.compile(r"internal const float RestStaminaPerSecond=25f;")
CAN_REST = re.compile(r"internal static bool CanRest\(")
NEAR_REST = re.compile(r"internal static bool NearRestPlace\(")
CAN_REST_HERE = re.compile(r"public bool CanRestHere\(\)")
END_REST = re.compile(r"public void EndRest\(\)")
TRY_TOGGLE_REST = re.compile(r"public bool TryToggleRest\(\)")
TICK_REST = re.compile(r"private void TickRest\(")
CHECK_REST_CONTRACT = re.compile(r"internal static void CheckRestContract\(\)")
CHECK_REST_TICK = re.compile(r"internal void CheckRestTick\(")
CHECK_REST_RECOVERY = re.compile(r"internal void CheckRestRecovery\(")

# PlayerController gating.
GATE_REST = re.compile(r"!vitals\.Resting")

# PlayerInventory wiring.
REST_RECT = re.compile(r"private Rect RestRect\s*=>")
REST_SELECTED = re.compile(r"private void RestSelected\(\)")
TOGGLE_CALL = re.compile(r"\.TryToggleRest\(\)")
REST_LABEL = re.compile(r'"Отдых"')
WAKE_LABEL = re.compile(r'"Встать"')
REST_KEY = re.compile(r"keyboard\.eKey\.wasPressedThisFrame\)RestSelected\(\)")
REST_TOUCH = re.compile(r"RestRect\.Contains\(point\)")

# Existing needs/eating/healing wiring.
CONSUMABLE_APPLY = re.compile(r"private bool TryApplyConsumable\(")
BANDAGE = re.compile(r"public bool Bandage\(\)")
NOURISH = re.compile(r"public void Nourish\(")

# Russian item names.
BERRY_NAME = re.compile(r'"Ягоды"')
COOKED_NAME = re.compile(r'"Запечённые ягоды"')
WATER_NAME = re.compile(r'"Питьевая вода"')
BANDAGE_NAME = re.compile(r'"Бинт"')
BAG_NAME = re.compile(r'"Спальный мешок"')

# Editor command calls.
CALL_REST_CONTRACT = re.compile(r"SurvivalVitals\.CheckRestContract\(\)")
CALL_REST_RECOVERY = re.compile(r"vitals\.CheckRestRecovery\(controller,\s*inventory\)")
CALL_CONSUMABLE = re.compile(r"inventory\.CheckConsumableCommit\(vitals\)")
CALL_WOUND = re.compile(r"vitals\.CheckWound\(inventory\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (VITALS, CONTROLLER, INVENTORY, CATALOG, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    vitals = read(VITALS)
    controller = read(CONTROLLER)
    inventory = read(INVENTORY)
    catalog = read(CATALOG)
    checks = read(CHECKS)

    for pattern, label in (
        (RESTING, "SurvivalVitals: отсутствует состояние Resting"),
        (REST_PROXIMITY, "SurvivalVitals: отсутствует RestProximity=3"),
        (REST_HEALTH, "SurvivalVitals: отсутствует RestHealthPerSecond=1.5"),
        (REST_STAMINA, "SurvivalVitals: отсутствует RestStaminaPerSecond=25"),
        (CAN_REST, "SurvivalVitals: отсутствует условие CanRest"),
        (NEAR_REST, "SurvivalVitals: отсутствует близость NearRestPlace"),
        (CAN_REST_HERE, "SurvivalVitals: отсутствует CanRestHere"),
        (END_REST, "SurvivalVitals: отсутствует EndRest"),
        (TRY_TOGGLE_REST, "SurvivalVitals: отсутствует TryToggleRest"),
        (TICK_REST, "SurvivalVitals: отсутствует тик TickRest"),
        (CHECK_REST_CONTRACT, "SurvivalVitals: отсутствует проверка CheckRestContract"),
        (CHECK_REST_TICK, "SurvivalVitals: отсутствует проверка CheckRestTick"),
        (CHECK_REST_RECOVERY, "SurvivalVitals: отсутствует проверка CheckRestRecovery"),
    ):
        if not pattern.search(vitals):
            errors.append(label)

    if not GATE_REST.search(controller):
        errors.append("PlayerController: отдых не блокирует бег/прыжок")

    for pattern, label in (
        (REST_RECT, "PlayerInventory: отсутствует зона RestRect"),
        (REST_SELECTED, "PlayerInventory: отсутствует обработчик RestSelected"),
        (TOGGLE_CALL, "PlayerInventory: не вызывается TryToggleRest"),
        (REST_LABEL, "PlayerInventory: отсутствует подпись «Отдых»"),
        (WAKE_LABEL, "PlayerInventory: отсутствует подпись «Встать»"),
        (REST_KEY, "PlayerInventory: клавиша E не вызывает отдых"),
        (REST_TOUCH, "PlayerInventory: касание зоны отдыха не обрабатывается"),
        (CONSUMABLE_APPLY, "PlayerInventory: отсутствует TryApplyConsumable"),
    ):
        if not pattern.search(inventory):
            errors.append(label)

    for pattern, label in (
        (BANDAGE, "SurvivalVitals: отсутствует лечение Bandage"),
        (NOURISH, "SurvivalVitals: отсутствует питание Nourish"),
    ):
        if not pattern.search(vitals):
            errors.append(label)

    for pattern, label in (
        (BERRY_NAME, "ItemCatalog: отсутствует «Ягоды»"),
        (COOKED_NAME, "ItemCatalog: отсутствуют «Запечённые ягоды»"),
        (WATER_NAME, "ItemCatalog: отсутствует «Питьевая вода»"),
        (BANDAGE_NAME, "ItemCatalog: отсутствует «Бинт»"),
        (BAG_NAME, "ItemCatalog: отсутствует «Спальный мешок»"),
    ):
        if not pattern.search(catalog):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("CharacterNeedsChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (CALL_REST_CONTRACT, "CharacterNeedsChecks: не вызывается SurvivalVitals.CheckRestContract"),
        (CALL_REST_RECOVERY, "CharacterNeedsChecks: не вызывается CheckRestRecovery"),
        (CALL_CONSUMABLE, "CharacterNeedsChecks: не вызывается CheckConsumableCommit"),
        (CALL_WOUND, "CharacterNeedsChecks: не вызывается CheckWound"),
    ):
        if not pattern.search(checks):
            errors.append(label)

    if errors:
        return fail(errors)

    print(
        "OK: потребности (голод/жажда/выносливость и климат), питание (ягоды/запечённые "
        "ягоды/вода), лечение (бинт) и отдых (восстановление здоровья и сил у спального "
        "мешка) объявлены, подключены и покрыты детерминированными проверками и командой меню."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
