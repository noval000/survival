using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "simultaneous actions of
    // several players" (R38): the host serializes every overlapping request so
    // no two players duplicate or lose an item. Each player holds an independent
    // action budget, at most one in-flight transaction per endpoint (retries of
    // the same one are accepted), repeated melee hits are spaced by a per-player
    // cooldown, and combat receipts stay monotonic under concurrent damage.
    // Guest resource depletion is committed idempotently (one node, at most 25
    // units, within 5 m) so two players harvesting the same node cannot overdraw
    // it, and container slot schemas reject duplicated records before they can
    // corrupt a simultaneous transfer. Like the other multiplayer checks, the
    // live transport and a second device cannot run on the VPS, so this command
    // validates the contracts on the Mac and keeps the runtime-only parts
    // explicit: actual simultaneous play on two or more devices still needs Play
    // Mode on the Mac and devices.
    public static class SimultaneousActionsChecks
    {
        [MenuItem("Island Survival/Проверить одновременные действия нескольких игроков")]
        public static void Check()
        {
            // The per-player serialization contract for overlapping actions.
            SandboxNetwork.CheckSimultaneousActions();

            // Monotonic combat receipts under concurrent damage.
            SandboxNetwork.CheckCombatReceiptValidation();

            // Melee request validation (direction, damage and rate limits).
            SandboxNetwork.CheckMeleeValidation();

            // Guest-reported resource depletion is idempotent: one node per
            // snapshot, at most 25 units per hit, within 5 m, and rolled back
            // when the host write fails — so simultaneous harvesting cannot
            // overdraw a node or lose a resource.
            var resourceRoot = new GameObject("Проверка одновременной добычи ресурсов LAN");
            try { resourceRoot.AddComponent<ResourcePersistence>().CheckGuestResourceChanges(); }
            finally { Object.DestroyImmediate(resourceRoot); }

            // Container slot schemas reject malformed, duplicated or oversized
            // records before a simultaneous transfer can corrupt a session.
            PlayerInventory.CheckStoredSlotValidation();

            EditorUtility.DisplayDialog("Проверка одновременных действий нескольких игроков",
                "Проверены независимые лимиты действий каждого игрока, одна незавершённая операция на конечную точку, " +
                "интервал повторных ударов, монотонность боевого урона, идемпотентная фиксация добычи гостя и схемы " +
                "слотов контейнеров без дублей и потерь. Фактические одновременные действия двух и более устройств " +
                "подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
