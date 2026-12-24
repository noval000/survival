using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "resources, buildings and
    // containers stay consistent" (R35): a LAN client never commits a partial
    // world state, guest resource depletion is committed idempotently with
    // proximity and per-hit limits, container slot schemas reject malformed or
    // duplicated records, and the authoritative host sync admission covers
    // buildings, resources, drops and stations together. Like the scene, menu,
    // save and co-op checks, the live Unity transport and a second device cannot
    // run on the VPS, so this command validates the contracts on the Mac and
    // keeps the runtime-only parts explicit: actual two-device convergence of
    // resources, buildings and containers still needs Play Mode on the Mac and
    // devices.
    public static class WorldConsistencyChecks
    {
        [MenuItem("Island Survival/Проверить согласованность ресурсов, построек и контейнеров")]
        public static void ValidateWorldConsistency()
        {
            // The shared initial-sync contract that keeps the four world
            // components (buildings/resources/drops/stations) in agreement.
            SandboxNetwork.CheckWorldStateConsistency();

            // Guest-reported resource depletion is idempotent: one node per
            // snapshot, at most 25 units per hit, within 5 m, and rolled back
            // when the host write fails.
            var resourceRoot = new GameObject("Проверка изменений ресурсов LAN");
            try { resourceRoot.AddComponent<ResourcePersistence>().CheckGuestResourceChanges(); }
            finally { Object.DestroyImmediate(resourceRoot); }

            // Container slot schemas reject malformed, duplicated or oversized
            // records before they can corrupt a live session.
            PlayerInventory.CheckStoredSlotValidation();

            // Authoritative sync admission for buildings, resources, drops and
            // stations/containers (snapshot and delta idempotency, limits,
            // host/guest conflict and door lock merge).
            DropPersistence.CheckHostWorldRecovery();

            EditorUtility.DisplayDialog("Проверка согласованности ресурсов, построек и контейнеров",
                "Проверены единый договор начальной синхронизации четырёх компонентов мира, " +
                "идемпотентная фиксация добычи ресурсов гостя (один узел, до 25 единиц, 5 м, откат записи), " +
                "схема слотов контейнеров без дублей и потерь и авторитетный допуск синхронизации построек, ресурсов и станций. " +
                "Фактическая согласованность между двумя и более устройствами подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
