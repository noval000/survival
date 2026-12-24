using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "movement, state and equipment
    // sync" (R34): the LAN pose carries position, rotation, health, the selected
    // quickbar item and the equipped gear set; the host applies each peer's armor
    // to incoming melee/raid damage; and the peer avatar renders the synchronized
    // set. Like the appearance and co-op checks, a live transport and a second
    // device cannot run on the VPS, so this command validates the contracts on the
    // Mac and keeps the runtime-only parts explicit: actual two-device movement,
    // health and equipment replication still needs Play Mode on the Mac and devices.
    public static class EquipmentSyncChecks
    {
        [MenuItem("Island Survival/Проверить синхронизацию перемещения, состояния и экипировки")]
        public static void Check()
        {
            // Equipment set encode/decode in the pose, armor reduction of incoming
            // damage and the peer avatar gear overlay.
            SandboxNetwork.CheckEquipmentSync();
            // State (health) merge: client poses never restore host-accepted damage.
            SandboxNetwork.CheckPeerHealthMerge();
            // Combat receipts that keep authoritative health monotonic.
            SandboxNetwork.CheckCombatReceiptValidation();
            // The gear catalog the synchronized set is built from.
            GearCatalog.CheckGearCatalog();

            EditorUtility.DisplayDialog("Проверка синхронизации перемещения, состояния и экипировки",
                "Проверены перенос экипировки в сетевой позе, снижение входящего урона бронёй на хосте, " +
                "отображение синхронизированного набора на аватаре, монотонное здоровье и квитанции боевого урона. " +
                "Фактическая синхронизация между двумя и более устройствами подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
