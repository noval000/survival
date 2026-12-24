using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "long-duration network test
    // with several players" (R40): a session that runs for a long time with many
    // players must not accumulate state, leak per-peer bookkeeping, or permanently
    // throttle anyone. The checks assert the soak contract that can run without a
    // live transport — action budgets replenish and clamp over long idle, host
    // bookkeeping stays bounded by connected peers across join/leave churn, combat
    // receipts and world snapshots stay monotonic and consistent, and item moves
    // stay conserved. The actual soak run (several devices, hours of play, and
    // memory/CPU/network observation) cannot run on the VPS, so this command keeps
    // the runtime-only parts explicit: it still needs Play Mode on the Mac and
    // devices.
    public static class LongSessionStabilityChecks
    {
        [MenuItem("Island Survival/Проверить длительный сетевой тест")]
        public static void Check()
        {
            // The long-session soak contract: replenishing/bounded action budgets,
            // peer churn without leaks, monotonic combat receipts and exact pose
            // round-trips over many samples (R40).
            SandboxNetwork.CheckLongSessionStability();

            // World snapshots stay consistent over the session: four components,
            // distinct bits, acceptance clears exactly its own bit and reconnect
            // clears all four (R35).
            SandboxNetwork.CheckWorldStateConsistency();

            // A long session with a flapping link keeps resetting cleanly so a
            // stale transaction or snapshot never leaks into the next attempt (R39).
            SandboxNetwork.CheckPoorInternetReconnect();

            // Combat receipts stay monotonic under a long series of hits.
            SandboxNetwork.CheckCombatReceiptValidation();

            // Item conservation foundation: Add/Remove/FreeFor never lose,
            // duplicate or overflow an item across any number of moves.
            var inventoryRoot = new GameObject("Проверка сохранности предметов длительной сессии");
            try { inventoryRoot.AddComponent<PlayerInventory>().CheckInventoryConservation(); }
            finally { Object.DestroyImmediate(inventoryRoot); }

            EditorUtility.DisplayDialog("Проверка длительного сетевого теста",
                "Проверены пополняемые и ограниченные лимиты действий каждого игрока, отсутствие накопления " +
                "состояния при смене игроков, монотонность боевого урона, точность поз в длинной последовательности, " +
                "согласованность снимков мира, чистый сброс при переподключении и сохранность предметов. " +
                "Фактический длительный сетевой тест с несколькими игроками (часы игры, наблюдение памяти/ЦП/сети) " +
                "подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
