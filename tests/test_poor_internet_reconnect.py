"""Dependency-free regression checks for the poor-internet reconnect contract (R39).

The reconnect loop lives in C# (`SandboxNetwork.cs`) and runs on the LAN client,
so it cannot be executed without Unity here. These checks pin the committed
contract instead: the bounded retry interval, the full session reset on every
reconnect (transaction state, endpoint owners, team, world snapshots), the
idempotency under repeated drops, the deterministic `CheckPoorInternetReconnect`
check, the read-only Editor command, and the static validator that enforces the
declarations and unique GUIDs.
"""
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
NETWORK = ROOT / "IslandSurvival/Assets/_Game/Scripts/Player/SandboxNetwork.cs"
CHECKS = ROOT / "IslandSurvival/Assets/_Game/Editor/PoorInternetReconnectChecks.cs"


class PoorInternetReconnectTests(unittest.TestCase):
    def test_reconnect_reset_surface(self) -> None:
        text = NETWORK.read_text(encoding="utf-8")
        for token in (
            "internal static void CheckPoorInternetReconnect()",
            "network.ResetClientSync();",
            "Переподключение при плохом интернете сохранило состояние прошлой сессии",
            "Повторный сброс при переподключении LAN не идемпотентен",
            "internal static void CheckReconnectScheduling()",
        ):
            self.assertIn(token, text)

    def test_editor_command_wires_the_check(self) -> None:
        text = CHECKS.read_text(encoding="utf-8")
        self.assertIn(
            'MenuItem("Island Survival/Проверить переподключение при плохом интернете")',
            text,
        )
        for token in (
            "SandboxNetwork.CheckReconnectScheduling();",
            "SandboxNetwork.CheckWorldStateConsistency();",
            "SandboxNetwork.CheckPoorInternetReconnect();",
        ):
            self.assertIn(token, text)

    def test_static_validator_passes(self) -> None:
        result = subprocess.run(
            [sys.executable, "tools/validate_poor_internet_reconnect.py"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
