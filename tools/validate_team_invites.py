#!/usr/bin/env python3
"""Validate R37 (invitations, cooperative connection and group markers) without Unity.

The committed block makes the team model and its network/marker integration
explicit and gives the runtime and the Editor check one source of truth:

  * `PlayerTeam` (PlayerTeam.cs) defines the six tiers Solo/Duo/Trio/Squad/
    Group/Clan with hard caps, the roster invariants and the invitation
    lifecycle (invite -> accept/decline/expire, leave, kick, disband);
  * `SandboxNetwork` holds the host-authoritative roster, syncs it as
    `sandbox.teamState1`, accepts guest `teamAccept1`/`teamDecline1`/`teamLeave1`
    decisions, and renders teammates as dedicated group markers
    (`TeamMapLabel`/`TeamStatusLabel`/`IslandTheme.Team`/`IsTeammate`);
  * the deterministic checks `PlayerTeam.CheckTeamContract` and
    `SandboxNetwork.CheckTeamInvites` assert the model, the wire snapshot and the
    marker formatting;
  * the read-only Editor command
    `Island Survival/Проверить приглашения, совместное подключение и групповые метки`
    calls that check;
  * all new .meta sidecars carry unique Unity GUIDs.

Run from any directory with: python3 tools/validate_team_invites.py
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from validate_game_models import validate_meta_guids

ROOT = Path(__file__).resolve().parents[1]
PLAYER = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player"
EDITOR = ROOT / "IslandSurvival/Assets/_Game/Editor"

TEAM = PLAYER / "PlayerTeam.cs"
NETWORK = PLAYER / "SandboxNetwork.cs"
CHECKS = EDITOR / "TeamInvitesChecks.cs"

MENU_ITEM = 'MenuItem("Island Survival/Проверить приглашения, совместное подключение и групповые метки")'


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def fail(errors: list[str]) -> int:
    print(f"{len(errors)} problem(s) found:")
    for error in errors:
        print("  " + error)
    return 1


def main() -> int:
    errors: list[str] = []
    for path in (TEAM, NETWORK, CHECKS):
        if not path.exists():
            return fail([f"{path.name} не найден"])

    team = read(TEAM)
    network = read(NETWORK)
    checks = read(CHECKS)

    for pattern, label in (
        (r"public enum TeamMode \{ Solo = 1, Duo = 2, Trio = 3, Squad = 4, Group = 8, Clan = 16 \}",
         "PlayerTeam: отсутствуют шесть режимов команд Solo/Duo/Trio/Squad/Group/Clan"),
        (r"public sealed class TeamRoster",
         "PlayerTeam: отсутствует реестр состава команды"),
        (r"public sealed class TeamInvite",
         "PlayerTeam: отсутствует модель приглашения"),
        (r"public static int MaxMembers\(TeamMode mode\)",
         "PlayerTeam: отсутствует предел состава команды"),
        (r"public static string ModeLabel\(TeamMode mode\)",
         "PlayerTeam: отсутствуют русские подписи режимов"),
        (r"public static TeamInvite CreateInvite\(TeamRoster roster, string leader, string invitee, double now\)",
         "PlayerTeam: отсутствует создание приглашения"),
        (r"public static bool Accept\(TeamRoster roster, TeamInvite invite, string invitee, double now\)",
         "PlayerTeam: отсутствует принятие приглашения"),
        (r"public static void Leave\(TeamRoster roster, string player\)",
         "PlayerTeam: отсутствует выход из команды"),
        (r"internal static void CheckTeamContract\(\)",
         "PlayerTeam: отсутствует проверка договора команд"),
    ):
        if not re.search(pattern, team):
            errors.append(label)

    for pattern, label in (
        (r"internal static string TeamMapLabel\(ulong id, string square\)",
         "SandboxNetwork: отсутствует подпись соратника на карте"),
        (r"internal static string TeamStatusLabel\(ulong id, string square, float distance, string healthText\)",
         "SandboxNetwork: отсутствует строка статуса соратника"),
        (r"teammate \? IslandTheme\.Team : Color\.green",
         "SandboxNetwork: цвет соратника не берётся из IslandTheme.Team"),
        (r"internal bool IsTeammate\(ulong clientId\)",
         "SandboxNetwork: отсутствует определение соратника"),
        (r"internal bool RequestTeamInvite\(ulong targetClientId\)",
         "SandboxNetwork: отсутствует приглашение со стороны хоста"),
        (r"Register\(\"sandbox\.teamState1\",ReceiveTeamState\);",
         "SandboxNetwork: не зарегистрирован снимок команды"),
        (r"Register\(\"sandbox\.teamAccept1\",ReceiveTeamAccept\);",
         "SandboxNetwork: не зарегистрировано принятие приглашения"),
        (r"Register\(\"sandbox\.teamLeave1\",ReceiveTeamLeave\);",
         "SandboxNetwork: не зарегистрирован выход из команды"),
        (r"internal static void CheckTeamInvites\(\)",
         "SandboxNetwork: отсутствует проверка командных меток"),
    ):
        if not re.search(pattern, network):
            errors.append(label)

    if MENU_ITEM not in checks:
        errors.append("TeamInvitesChecks: отсутствует команда меню с русским названием")
    if not re.search(r"SandboxNetwork\.CheckTeamInvites\(\)", checks):
        errors.append("TeamInvitesChecks: не вызывается проверка командных меток")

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
        "OK: приглашения, совместное подключение и групповые метки — "
        "шесть режимов команд, реестр состава и жизненный цикл приглашений "
        "(PlayerTeam), авторитетный снимок и решения гостей (SandboxNetwork), "
        "метки соратников на карте и в статусе, детерминированные проверки "
        "CheckTeamContract/CheckTeamInvites и команда меню "
        "'Проверить приглашения, совместное подключение и групповые метки' "
        "объявлены и покрыты; GUID уникальны."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
