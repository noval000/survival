#!/usr/bin/env python3
"""Validate R36 (base and team owner rights) without Unity.

The committed block makes the ownership model explicit and gives the runtime and
the Editor check one source of truth for who may build, open and manage a base:

  * `PlayerInventory.ClaimRightFor`/`IsClaimOwner`/`LockOpensFor` define the
    three tiers (owner / team member / stranger) and the lock-open rule;
  * `CanAccessClaim`, `CopyOwnedHomePositions` and `CanOpenLock` use those
    helpers, and `OwnsClaim` (claim lock management) uses `IsClaimOwner`;
  * the deterministic check `PlayerInventory.CheckOwnerRights` asserts the full
    rights matrix and the "my home" ownership distinction;
  * the read-only Editor command
    `Island Survival/Проверить права владельцев баз и команд`
    calls that check;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_owner_rights.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

INVENTORY = PLAYER / "PlayerInventory.cs"
STORAGE = PLAYER / "PlayerInventory.Storage.cs"
CHECKS = EDITOR / "OwnerRightsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить права владельцев баз и команд")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (INVENTORY, STORAGE, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    inventory = read(INVENTORY)
    storage = read(STORAGE)
    checks = read(CHECKS)

    for pattern, label in (
        (r"internal enum ClaimRight \{ None = 0, Member = 1, Owner = 2 \}",
         "PlayerInventory: отсутствует трёхуровневая модель прав"),
        (r"internal static ClaimRight ClaimRightFor\(string owner, string\[\] authorized, string player\)",
         "PlayerInventory: отсутствует единый источник прав"),
        (r"internal static bool IsClaimOwner\(string owner, string player\)",
         "PlayerInventory: отсутствует проверка владельца"),
        (r"internal static bool LockOpensFor\(LockData data, string player\)",
         "PlayerInventory: отсутствует правило открытия замка"),
        (r"internal void CheckOwnerRights\(\)",
         "PlayerInventory: отсутствует проверка прав владельцев"),
    ):
        if not re.search(pattern, inventory):
            errors.append(label)

    for pattern, label in (
        (r"return ClaimRightFor\(access\.owner, access\.authorized, player\) != ClaimRight\.None;",
         "PlayerInventory: CanAccessClaim не использует единый источник прав"),
        (r"IsClaimOwner\(access\.owner, owner\) && count < destination\.Length",
         "PlayerInventory: дом владельца не определяется единым источником"),
        (r"return LockOpensFor\(data, databasePlayer\);",
         "PlayerInventory: CanOpenLock не использует правило открытия замка"),
    ):
        if not re.search(pattern, inventory):
            errors.append(label)

    if not re.search(r"IsClaimOwner\(access\.owner, identity\)", storage):
        errors.append("PlayerInventory.Storage: OwnsClaim не использует единый источник владельца")

    if MENU_ITEM not in checks:
        errors.append("OwnerRightsChecks: отсутствует команда меню с русским названием")
    if not re.search(r"\.CheckOwnerRights\(\)", checks):
        errors.append("OwnerRightsChecks: не вызывается проверка прав владельцев")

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
        "OK: права владельцев баз и команд — единый источник прав "
        "(ClaimRightFor/IsClaimOwner/LockOpensFor), подключённый к CanAccessClaim, "
        "CopyOwnedHomePositions, CanOpenLock и OwnsClaim, детерминированная проверка "
        "CheckOwnerRights и команда меню 'Проверить права владельцев баз и команд' "
        "объявлены и покрыты; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
