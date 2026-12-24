#!/usr/bin/env python3
"""Validate R40 (long-duration network test with several players) without Unity.

The committed block makes the soak contract explicit: a long session with many
players must not accumulate state, leak per-peer bookkeeping, or permanently
throttle anyone. This validator confirms:

  * `SandboxNetwork.CheckLongSessionStability` asserts the deterministic soak
    contract — action budgets replenish and clamp to their burst over long idle,
    host bookkeeping stays bounded by connected peers across join/leave churn,
    combat receipts stay monotonic and bounded, and many pose samples round-trip
    exactly;
  * the read-only Editor command
    `Island Survival/Проверить длительный сетевой тест` calls the new check and
    the related consistency/reconnect/combat/conservation checks;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_long_session_stability.py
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
CHECKS = EDITOR / "LongSessionStabilityChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить длительный сетевой тест")'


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
        (r"internal static void CheckLongSessionStability\(\)",
         "SandboxNetwork: отсутствует проверка длительного сетевого теста"),
        (r"Лимит .* исчерпан преждевременно",
         "SandboxNetwork: не проверяется пополнение лимита действий после простоя"),
        (r"Долгий простой накопил неограниченный запас",
         "SandboxNetwork: не проверяется ограничение накопленного запаса лимита"),
        (r"Смена игроков за длительную сессию оставила состояние peer",
         "SandboxNetwork: не проверяется отсутствие накопления состояния при смене игроков"),
        (r"Длинная цепочка боевого урона нарушила монотонность здоровья",
         "SandboxNetwork: не проверяется монотонность боевого урона в длинной сессии"),
        (r"Поза LAN дрейфует в длинной последовательности сэмплов",
         "SandboxNetwork: не проверяется точность поз в длинной последовательности"),
        (r"private bool AllPeerBookkeepingReleased\(\)",
         "SandboxNetwork: отсутствует сводка отсутствия состояния peer"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("LongSessionStabilityChecks: отсутствует команда меню с русским названием")
    for call, label in (
        (r"SandboxNetwork\.CheckLongSessionStability\(\)",
         "LongSessionStabilityChecks: не вызывается проверка длительного сетевого теста"),
        (r"SandboxNetwork\.CheckWorldStateConsistency\(\)",
         "LongSessionStabilityChecks: не вызывается проверка согласованности мира"),
        (r"SandboxNetwork\.CheckPoorInternetReconnect\(\)",
         "LongSessionStabilityChecks: не вызывается проверка сброса при переподключении"),
        (r"SandboxNetwork\.CheckCombatReceiptValidation\(\)",
         "LongSessionStabilityChecks: не вызывается проверка квитанций боевого урона"),
        (r"\.CheckInventoryConservation\(\)",
         "LongSessionStabilityChecks: не вызывается проверка сохранности предметов"),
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
        "OK: длительный сетевой тест с несколькими игроками — пополняемые и ограниченные "
        "лимиты действий, отсутствие накопления состояния при смене игроков, монотонность "
        "боевого урона, точность поз в длинной последовательности, согласованность мира, "
        "чистый сброс при переподключении и сохранность предметов объявлены и покрыты "
        "детерминированной проверкой CheckLongSessionStability и командой меню "
        "'Проверить длительный сетевой тест'; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
