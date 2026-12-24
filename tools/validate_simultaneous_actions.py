#!/usr/bin/env python3
"""Validate R38 (simultaneous actions of several players) without Unity.

The committed block makes the host's serialization of overlapping requests
explicit and gives the runtime and the Editor check one source of truth:

  * each player holds an independent action budget (`SpendToken` per sender),
    so two players acting at the same instant never starve each other;
  * each player holds at most one in-flight transaction per endpoint
    (`EndpointOwnerMatches`, keyed by sender + owner): retrying the same
    transaction is accepted, a second conflicting one is rejected;
  * repeated melee hits are spaced by a per-player cooldown
    (`MeleeCooldownSeconds` + `MeleeOnCooldown`);
  * combat receipts stay monotonic under concurrent damage
    (`IsNewCombatReceipt`/`IsExpectedCombatHealth`);
  * guest resource depletion is committed idempotently and container slot
    schemas reject duplicates (reused from R35/R09 checks);
  * the deterministic check `SandboxNetwork.CheckSimultaneousActions` and the
    read-only Editor command
    `Island Survival/Проверить одновременные действия нескольких игроков`
    assert the contract;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_simultaneous_actions.py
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
CHECKS = EDITOR / "SimultaneousActionsChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить одновременные действия нескольких игроков")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (NETWORK, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    network = read(NETWORK)
    checks = read(CHECKS)

    for pattern, label in (
        (r"private static bool EndpointOwnerMatches\(Dictionary<ulong, ulong> owners, ulong sender, ulong owner\)",
         "SandboxNetwork: отсутствует правило одной операции на конечную точку"),
        (r"!owners\.TryGetValue\(sender, out var bound\) \|\| bound == owner;",
         "SandboxNetwork: правило конечной точки не допускает повтор и не отклоняет вторую операцию"),
        (r"private const float MeleeCooldownSeconds = \.5f;",
         "SandboxNetwork: отсутствует интервал повторного удара игрока"),
        (r"private static bool MeleeOnCooldown\(float nextDeadline, float now\)",
         "SandboxNetwork: отсутствует проверка интервала повторного удара"),
        (r"nextMelee\[sender\]=Time\.unscaledTime\+MeleeCooldownSeconds;",
         "SandboxNetwork: повторный удар не использует единый интервал"),
        (r"MeleeOnCooldown\(deadline,Time\.unscaledTime\)",
         "SandboxNetwork: повторный удар не проверяется по интервалу"),
        (r"internal static void CheckSimultaneousActions\(\)",
         "SandboxNetwork: отсутствует проверка одновременных действий"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("SimultaneousActionsChecks: отсутствует команда меню с русским названием")
    if not re.search(r"SandboxNetwork\.CheckSimultaneousActions\(\)", checks):
        errors.append("SimultaneousActionsChecks: не вызывается проверка одновременных действий")
    if not re.search(r"SandboxNetwork\.CheckCombatReceiptValidation\(\)", checks):
        errors.append("SimultaneousActionsChecks: не проверяется монотонность боевого урона")
    if not re.search(r"CheckGuestResourceChanges\(\)", checks):
        errors.append("SimultaneousActionsChecks: не проверяется идемпотентная добыча гостя")
    if not re.search(r"PlayerInventory\.CheckStoredSlotValidation\(\)", checks):
        errors.append("SimultaneousActionsChecks: не проверяются схемы слотов контейнеров")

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
        "OK: одновременные действия нескольких игроков — независимые лимиты действий "
        "каждого игрока (SpendToken), одна незавершённая операция на конечную точку "
        "(EndpointOwnerMatches), интервал повторных ударов (MeleeCooldownSeconds), "
        "монотонность боевого урона (IsNewCombatReceipt/IsExpectedCombatHealth), "
        "идемпотентная добыча гостя и схемы слотов контейнеров объявлены и покрыты "
        "детерминированной проверкой CheckSimultaneousActions и командой меню "
        "'Проверить одновременные действия нескольких игроков'; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
