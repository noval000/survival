"""Dependency-free regression checks for the long-duration network test contract (R40).

The soak loop lives in C# (`SandboxNetwork.cs`) and runs on the LAN host, so it
cannot be executed without Unity here. These checks pin the committed contract
instead: replenishing and bounded action budgets over long idle, host bookkeeping
bounded by connected peers across join/leave churn, monotonic combat receipts,
exact pose round-trips over many samples, the deterministic
`CheckLongSessionStability` check, the read-only Editor command, and the static
validator that enforces the declarations and unique GUIDs.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
NETWORK = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/SandboxNetwork.cs"
CHECKS = ROOT / "IslandSurvival/Assets/_Game/Editor/LongSessionStabilityChecks.cs"


class LongSessionStabilityTests(unittest.TestCase):
    def test_long_session_soak_surface(self) -> None:
        text = NETWORK.read_text(encoding="utf-8")
        for token in (
            "internal static void CheckLongSessionStability()",
            "Долгий простой накопил неограниченный запас",
            "Смена игроков за длительную сессию оставила состояние peer",
            "Длинная цепочка боевого урона нарушила монотонность здоровья",
            "Поза LAN дрейфует в длинной последовательности сэмплов",
            "private bool AllPeerBookkeepingReleased()",
        ):
            self.assertIn(token, text)

    def test_editor_command_wires_the_check(self) -> None:
        text = CHECKS.read_text(encoding="utf-8")
        self.assertIn(
            'MenuItem("Island Survival/Проверить длительный сетевой тест")',
            text,
        )
        for token in (
            "SandboxNetwork.CheckLongSessionStability();",
            "SandboxNetwork.CheckWorldStateConsistency();",
            "SandboxNetwork.CheckPoorInternetReconnect();",
            "SandboxNetwork.CheckCombatReceiptValidation();",
        ):
            self.assertIn(token, text)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_long_session_stability.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
