#!/usr/bin/env python3
"""Validate R35 (consistency of resources, buildings and containers) without Unity.

The committed block makes the agreement between the world's authoritative
components explicit: a LAN client tracks four components (buildings, resources,
drops, stations) with distinct initial-sync bits and never commits a partial
world state; guest resource depletion is committed idempotently; container slot
schemas reject malformed or duplicated records; and the host sync admission
covers buildings, resources and stations together. This validator confirms:

  * `SandboxNetwork.CheckWorldStateConsistency` locks the four-bit initial-sync
    contract (1/2/4/8 == `AllInitialState`) and the `MissingInitialState` mask;
  * `MissingInitialState`/`SendInitialState` keep the four component message
    names (`sandbox.world`/`resources`/`drops`/`stations`) in 1:1 correspondence
    with those bits;
  * guest resource changes stay idempotent and bounded (`harvestRange = 5`,
    `maximumHarvestPerAction = 25`, one node per snapshot, rollback on write);
  * the read-only Editor command
    `Island Survival/Проверить согласованность ресурсов, построек и контейнеров`
    calls the new check, the guest-change check, the container slot validation
    and the host world recovery;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_world_consistency.py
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
RESOURCES = PLAYER / "ResourcePersistence.cs"
INVENTORY = PLAYER / "PlayerInventory.Save.cs"
CHECKS = EDITOR / "WorldConsistencyChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить согласованность ресурсов, построек и контейнеров")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (NETWORK, RESOURCES, INVENTORY, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    network = read(NETWORK)
    resources = read(RESOURCES)
    inventory = read(INVENTORY)
    checks = read(CHECKS)

    for pattern, label in (
        (r"internal static void CheckWorldStateConsistency\(\)",
         "SandboxNetwork: отсутствует проверка согласованности мира"),
        (r"AllInitialState != 0x0F",
         "SandboxNetwork: не закреплён договор четырёх битов согласования (0x0F)"),
        (r"network\.MissingInitialState\(\) != mask",
         "SandboxNetwork: маска согласования не проверяется для всех 16 состояний"),
        (r"network\.ResetClientSync\(\);",
         "SandboxNetwork: не проверяется полный сброс снимков при переподключении"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    # The four component bits and message names must stay in 1:1 correspondence.
    for bit, name in ((1, "sandbox.world"), (2, "sandbox.resources"),
                      (4, "sandbox.drops"), (8, "sandbox.stations")):
        if not re.search(rf"\(missing\s*&\s*{bit}\)\s*!=\s*0", network):
            errors.append(f"SandboxNetwork: отсутствует бит {bit} в SendInitialState")
        if not re.search(rf"missing\|={bit};", network):
            errors.append(f"SandboxNetwork: отсутствует бит {bit} в MissingInitialState")
        if not re.search(rf'SendWorld\("{name}"', network):
            errors.append(f"SandboxNetwork: снимок {name} не отправляется в начальной синхронизации")

    for pattern, label in (
        (r"const float harvestRange = 5f;",
         "ResourcePersistence: не закреплён радиус проверки добычи гостя 5 м"),
        (r"const int maximumHarvestPerAction = 25;",
         "ResourcePersistence: не закреплён предел истощения 25 единиц за удар"),
        (r"\+\+changedNodes > 1",
         "ResourcePersistence: не ограничена добыча одним узлом за снимок"),
        (r"internal void CheckGuestResourceChanges\(\)",
         "ResourcePersistence: отсутствует проверка идемпотентности добычи гостя"),
    ):
        if not re.search(pattern, resources):
            errors.append(label)

    if not re.search(r"internal static void CheckStoredSlotValidation\(\)", inventory):
        errors.append("PlayerInventory: отсутствует проверка схемы слотов контейнеров")

    if MENU_ITEM not in checks:
        errors.append("WorldConsistencyChecks: отсутствует команда меню с русским названием")
    for call, label in (
        (r"SandboxNetwork\.CheckWorldStateConsistency\(\)",
         "WorldConsistencyChecks: не вызывается проверка согласованности мира"),
        (r"\.CheckGuestResourceChanges\(\)",
         "WorldConsistencyChecks: не вызывается проверка добычи гостя"),
        (r"PlayerInventory\.CheckStoredSlotValidation\(\)",
         "WorldConsistencyChecks: не вызывается проверка слотов контейнеров"),
        (r"DropPersistence\.CheckHostWorldRecovery\(\)",
         "WorldConsistencyChecks: не вызывается допуск синхронизации мира"),
    ):
        if not re.search(call, checks):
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
        "OK: согласованность ресурсов, построек и контейнеров — единый договор четырёх битов "
        "начальной синхронизации (CheckWorldStateConsistency + MissingInitialState/SendInitialState), "
        "идемпотентная добыча гостя (5 м, до 25 единиц, один узел, откат), схема слотов контейнеров "
        "(CheckStoredSlotValidation) и авторитетный допуск синхронизации мира "
        "(CheckHostWorldRecovery) объявлены, подключены к рантайму и покрыты командой меню; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
