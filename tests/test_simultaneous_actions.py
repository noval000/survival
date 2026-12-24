"""Dependency-free regression checks for the simultaneous-actions contract (R38).

The serialization of overlapping player actions lives in C# (`SandboxNetwork.cs`)
and runs on the LAN host, so it cannot be executed without Unity here. These
checks pin the committed contract instead: the one-transaction-per-endpoint rule,
the per-player melee cooldown, the deterministic `CheckSimultaneousActions`
check, the read-only Editor command, and the static validator that enforces the
declarations and unique GUIDs.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
NETWORK = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/SandboxNetwork.cs"
CHECKS = ROOT / "IslandSurvival/Assets/_Game/Editor/SimultaneousActionsChecks.cs"


class SimultaneousActionsTests(unittest.TestCase):
    def test_endpoint_ownership_and_cooldown_surface(self) -> None:
        text = NETWORK.read_text(encoding="utf-8")
        for token in (
            "private static bool EndpointOwnerMatches(Dictionary<ulong, ulong> owners, ulong sender, ulong owner)",
            "private const float MeleeCooldownSeconds = .5f;",
            "private static bool MeleeOnCooldown(float nextDeadline, float now)",
            "nextMelee[sender]=Time.unscaledTime+MeleeCooldownSeconds;",
            "internal static void CheckSimultaneousActions()",
        ):
            self.assertIn(token, text)

    def test_editor_command_wires_the_check(self) -> None:
        text = CHECKS.read_text(encoding="utf-8")
        self.assertIn(
            'MenuItem("Island Survival/Проверить одновременные действия нескольких игроков")',
            text,
        )
        for token in (
            "SandboxNetwork.CheckSimultaneousActions();",
            "SandboxNetwork.CheckCombatReceiptValidation();",
            "SandboxNetwork.CheckMeleeValidation();",
            "CheckGuestResourceChanges();",
            "PlayerInventory.CheckStoredSlotValidation();",
        ):
            self.assertIn(token, text)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_simultaneous_actions.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
