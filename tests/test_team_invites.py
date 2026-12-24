"""Dependency-free regression checks for the team/invitation contract (R37).

The team model lives in C# (`PlayerTeam.cs`) and is integrated into the LAN
host (`SandboxNetwork.cs`), so it cannot be executed without Unity here. These
checks pin the committed contract instead: the six team tiers and their caps and
Russian labels, the marker/wiring surface, and the static validator that
enforces the declarations and unique GUIDs.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TEAM = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/PlayerTeam.cs"
NETWORK = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/SandboxNetwork.cs"


class TeamInvitesTests(unittest.TestCase):
    def test_mode_caps_and_labels(self) -> None:
        text = TEAM.read_text(encoding="utf-8")
        for mode, cap, label in (
            ("Solo", 1, "Соло"),
            ("Duo", 2, "Дуэт"),
            ("Trio", 3, "Трио"),
            ("Squad", 4, "Отряд"),
            ("Group", 8, "Группа"),
            ("Clan", 16, "Клан"),
        ):
            self.assertIn(f"case TeamMode.{mode}: return {cap};", text)
            self.assertIn(f'case TeamMode.{mode}: return "{label}";', text)

    def test_invitation_lifecycle_surface(self) -> None:
        text = TEAM.read_text(encoding="utf-8")
        for token in (
            "public static TeamInvite CreateInvite(TeamRoster roster, string leader, string invitee, double now)",
            "public static bool Accept(TeamRoster roster, TeamInvite invite, string invitee, double now)",
            "public static void Leave(TeamRoster roster, string player)",
            "public static bool Kick(TeamRoster roster, string actor, string target)",
            "internal static void CheckTeamContract()",
        ):
            self.assertIn(token, text)

    def test_network_group_markers(self) -> None:
        text = NETWORK.read_text(encoding="utf-8")
        for token in (
            'Register("sandbox.teamState1",ReceiveTeamState);',
            'Register("sandbox.teamAccept1",ReceiveTeamAccept);',
            'Register("sandbox.teamLeave1",ReceiveTeamLeave);',
            "internal static string TeamMapLabel(ulong id, string square)",
            "internal static string TeamStatusLabel(ulong id, string square, float distance, string healthText)",
            "internal bool IsTeammate(ulong clientId)",
            "internal bool RequestTeamInvite(ulong targetClientId)",
            "internal static void CheckTeamInvites()",
        ):
            self.assertIn(token, text)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_team_invites.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
