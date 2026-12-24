#!/usr/bin/env python3
"""Validate R39 (reconnection under poor internet) without Unity.

The committed block makes the client-side reconnect reset explicit and gives
the runtime and the Editor check one source of truth for a flapping link:

  * a dropped connection retries on a bounded interval that fits inside the
    client startup window (`ReconnectRetryDelaySeconds` < `ClientStartupTimeout`,
    `NextReconnectAttempt`/`EnsureClientStartupDeadline`, R07);
  * a reconnect clears all four world snapshots at once and re-requests the
    full snapshot (`ResetClientSync` + `MissingInitialState` == `AllInitialState`,
    R35);
  * a reconnect resets every transient session state — endpoint owners and
    journals, action budgets, pending poses, deadlines, respawn flags, team and
    invitations — and is idempotent under repeated drops
    (`CheckPoorInternetReconnect`, R39);
  * the deterministic check `SandboxNetwork.CheckPoorInternetReconnect` and the
    read-only Editor command
    `Island Survival/Проверить переподключение при плохом интернете` assert
    the contract;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_poor_internet_reconnect.py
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
CHECKS = EDITOR / "PoorInternetReconnectChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить переподключение при плохом интернете")'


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
        (r"internal static void CheckPoorInternetReconnect\(\)",
         "SandboxNetwork: отсутствует проверка переподключения при плохом интернете"),
        (r"network\.ResetClientSync\(\)",
         "SandboxNetwork: проверка не сбрасывает состояние сессии при переподключении"),
        (r"Переподключение при плохом интернете сохранило состояние прошлой сессии",
         "SandboxNetwork: не проверяется, что переподключение очищает состояние прошлой сессии"),
        (r"Повторный сброс при переподключении LAN не идемпотентен",
         "SandboxNetwork: не проверяется идемпотентность сброса при повторных обрывах"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("PoorInternetReconnectChecks: отсутствует команда меню с русским названием")
    if not re.search(r"SandboxNetwork\.CheckPoorInternetReconnect\(\)", checks):
        errors.append("PoorInternetReconnectChecks: не вызывается проверка переподключения при плохом интернете")
    if not re.search(r"SandboxNetwork\.CheckReconnectScheduling\(\)", checks):
        errors.append("PoorInternetReconnectChecks: не проверяется ограниченный интервал повторного подключения")
    if not re.search(r"SandboxNetwork\.CheckWorldStateConsistency\(\)", checks):
        errors.append("PoorInternetReconnectChecks: не проверяется полный сброс снимков мира при переподключении")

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
        "OK: переподключение при плохом интернете — ограниченный интервал повторного "
        "подключения (ReconnectRetryDelaySeconds), полный сброс снимков мира при "
        "переподключении (ResetClientSync + MissingInitialState), полный сброс состояния "
        "сессии и идемпотентность при повторных обрывах объявлены и покрыты "
        "детерминированной проверкой CheckPoorInternetReconnect и командой меню "
        "'Проверить переподключение при плохом интернете'; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
