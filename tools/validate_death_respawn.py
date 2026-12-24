#!/usr/bin/env python3
"""Validate R77 (character death and game-process recovery) without Unity.

Death (health to zero), the inventory drop into a recoverable bag, the death
journal, the respawn at the sleeping bag or the initial spawn, the bag cooldown
and the server-approved network respawn were already implemented. The missing
part was a targeted verification. The deterministic, committed part checked here
is:

  * `SurvivalVitals` declares the respawn contract (`RespawnHealth`,
    `RespawnHunger`, `RespawnThirst`, `RespawnStamina`, `DeathNoticeDuration`,
    `RespawnRetrySeconds`), the `RestoreAfterRespawn` helper used by `Respawn`,
    and the Editor check `CheckDeathRespawnContract`;
  * `PlayerController` shares `SleepingBagCooldownSeconds` between `TryRespawn`
    and `CheckRespawnCooldownCommit`;
  * `PlayerInventory` shares `DeathDropExpirySeconds` between `DropOnDeath` and
    `CheckDeathDropSave`;
  * the read-only Editor command
    `Island Survival/Проверить смерть персонажа и восстановление игрового процесса`
    exists and calls the death/respawn checks.

Run from any directory with: python3 tools/validate_death_respawn.py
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
CHECKS = EDITOR / "DeathRespawnChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить смерть персонажа и восстановление игрового процесса")'

# SurvivalVitals death/respawn contract.
RESPAWN_HEALTH = re.compile(r"internal const float RespawnHealth=100f;")
RESPAWN_HUNGER = re.compile(r"internal const float RespawnHunger=65f;")
RESPAWN_THIRST = re.compile(r"internal const float RespawnThirst=65f;")
RESPAWN_STAMINA = re.compile(r"internal const float RespawnStamina=100f;")
DEATH_NOTICE = re.compile(r"internal const float DeathNoticeDuration=8f;")
RESPAWN_RETRY = re.compile(r"internal const float RespawnRetrySeconds=1f;")
RESTORE_AFTER = re.compile(r"internal static void RestoreAfterRespawn\(SurvivalVitals vitals\)")
RESPAWN_RESTORE_CALL = re.compile(r"RestoreAfterRespawn\(this\);")
RESPAWN_NOTICE_CALL = re.compile(r"deathNoticeUntil=Time\.unscaledTime\+DeathNoticeDuration;")
RESPAWN_RETRY_CALL = re.compile(r"deathRetryAt=Time\.unscaledTime\+RespawnRetrySeconds;")
CHECK_DEATH_RESPAWN = re.compile(r"internal static void CheckDeathRespawnContract\(\)")

# PlayerController sleeping-bag cooldown.
BAG_COOLDOWN = re.compile(r"internal const long SleepingBagCooldownSeconds = 300;")
BAG_COOLDOWN_RUNTIME = re.compile(r"BagReadyAt=now\+SleepingBagCooldownSeconds;")
BAG_COOLDOWN_CHECK = re.compile(r"SleepingBagCooldownSeconds-1")

# PlayerInventory death-drop expiry.
DROP_EXPIRY = re.compile(r"internal const long DeathDropExpirySeconds = 1800;")
DROP_EXPIRY_RUNTIME = re.compile(r"\+ DeathDropExpirySeconds")
DROP_EXPIRY_CHECK = re.compile(r"now\+DeathDropExpirySeconds")

# Editor command calls.
CALL_DEATH_RESPAWN = re.compile(r"SurvivalVitals\.CheckDeathRespawnContract\(\)")
CALL_DEATH_DROP = re.compile(r"\.CheckDeathDropSave\(\)")
CALL_JOURNAL = re.compile(r"DropPersistence\.CheckDeathJournalRecovery\(\)")
CALL_COOLDOWN = re.compile(r"controller\.CheckRespawnCooldownCommit\(\)")
CALL_CLEARANCE = re.compile(r"controller\.CheckRespawnClearance\(\)")
CALL_PEER_RESPAWN = re.compile(r"SandboxNetwork\.CheckPeerRespawnApproval\(\)")


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (VITALS, CONTROLLER, INVENTORY, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    vitals = read(VITALS)
    controller = read(CONTROLLER)
    inventory = read(INVENTORY)
    checks = read(CHECKS)

    for pattern, label in (
        (RESPAWN_HEALTH, "SurvivalVitals: отсутствует RespawnHealth=100"),
        (RESPAWN_HUNGER, "SurvivalVitals: отсутствует RespawnHunger=65"),
        (RESPAWN_THIRST, "SurvivalVitals: отсутствует RespawnThirst=65"),
        (RESPAWN_STAMINA, "SurvivalVitals: отсутствует RespawnStamina=100"),
        (DEATH_NOTICE, "SurvivalVitals: отсутствует DeathNoticeDuration=8"),
        (RESPAWN_RETRY, "SurvivalVitals: отсутствует RespawnRetrySeconds=1"),
        (RESTORE_AFTER, "SurvivalVitals: отсутствует RestoreAfterRespawn"),
        (RESPAWN_RESTORE_CALL, "SurvivalVitals: Respawn не вызывает RestoreAfterRespawn"),
        (RESPAWN_NOTICE_CALL, "SurvivalVitals: Respawn не использует DeathNoticeDuration"),
        (RESPAWN_RETRY_CALL, "SurvivalVitals: Respawn не использует RespawnRetrySeconds"),
        (CHECK_DEATH_RESPAWN, "SurvivalVitals: отсутствует CheckDeathRespawnContract"),
    ):
        if not pattern.search(vitals):
            errors.append(label)

    for pattern, label in (
        (BAG_COOLDOWN, "PlayerController: отсутствует SleepingBagCooldownSeconds=300"),
        (BAG_COOLDOWN_RUNTIME, "PlayerController: TryRespawn не использует перезарядку спальника"),
        (BAG_COOLDOWN_CHECK, "PlayerController: проверка перезарядки не использует константу"),
    ):
        if not pattern.search(controller):
            errors.append(label)

    for pattern, label in (
        (DROP_EXPIRY, "PlayerInventory: отсутствует DeathDropExpirySeconds=1800"),
        (DROP_EXPIRY_RUNTIME, "PlayerInventory: DropOnDeath не использует срок жизни выпавших предметов"),
        (DROP_EXPIRY_CHECK, "PlayerInventory: проверка потери не использует срок жизни выпавших предметов"),
    ):
        if not pattern.search(inventory):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("DeathRespawnChecks: отсутствует команда меню с русским названием")
    for pattern, label in (
        (CALL_DEATH_RESPAWN, "DeathRespawnChecks: не вызывается SurvivalVitals.CheckDeathRespawnContract"),
        (CALL_DEATH_DROP, "DeathRespawnChecks: не вызывается CheckDeathDropSave"),
        (CALL_JOURNAL, "DeathRespawnChecks: не вызывается CheckDeathJournalRecovery"),
        (CALL_COOLDOWN, "DeathRespawnChecks: не вызывается CheckRespawnCooldownCommit"),
        (CALL_CLEARANCE, "DeathRespawnChecks: не вызывается CheckRespawnClearance"),
        (CALL_PEER_RESPAWN, "DeathRespawnChecks: не вызывается CheckPeerRespawnApproval"),
    ):
        if not pattern.search(checks):
            errors.append(label)

    if errors:
        return fail(errors)

    print(
        "OK: смерть (нулевое здоровье), потеря инвентаря в мешок с записью журнала, "
        "восстановление показателей при возрождении, перезарядка спального мешка, "
        "обход занятой точки и серверное одобрение возрождения объявлены, подключены "
        "и покрыты детерминированными проверками и командой меню."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
