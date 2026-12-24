using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R77: character death and game-process recovery. Death
    // (health to zero), the inventory drop into a recoverable bag, the death
    // journal, the respawn at the sleeping bag or the initial spawn, the bag
    // cooldown and the server-approved network respawn were already
    // implemented. The missing part was a targeted verification: this command
    // validates the deterministic contract without touching scenes, Build
    // Settings or saves. The live Unity runtime and an actual death → respawn
    // session still need Play Mode on the Mac and on devices.
    public static class DeathRespawnChecks
    {
        [MenuItem("Island Survival/Проверить смерть персонажа и восстановление игрового процесса")]
        public static void ValidateDeathRespawn()
        {
            // Item definitions must stay valid so the death drop resolves.
            ItemCatalog.CheckDefinitions();
            // Death restores fixed vitals and clears bleeding and rest.
            SurvivalVitals.CheckDeathRespawnContract();
            // Death drops exactly the carried inventory into a recoverable bag
            // and records a bounded-expiry journal entry.
            var deathRoot = new GameObject("Проверка потери инвентаря при смерти");
            try { deathRoot.AddComponent<PlayerInventory>().CheckDeathDropSave(); }
            finally { Object.DestroyImmediate(deathRoot); }
            // The death journal is replayed exactly once and never duplicated.
            DropPersistence.CheckDeathJournalRecovery();
            // Respawn anchors: the sleeping-bag cooldown commits with the death,
            // and a blocked spot is bypassed instead of respawning into geometry.
            var respawnRoot = new GameObject("Проверка точки возрождения");
            try
            {
                var controller = respawnRoot.AddComponent<PlayerController>();
                controller.CheckRespawnCooldownCommit();
                controller.CheckRespawnClearance();
            }
            finally { Object.DestroyImmediate(respawnRoot); }
            // In networked play only a genuinely dead peer is approved to respawn.
            SandboxNetwork.CheckPeerRespawnApproval();

            EditorUtility.DisplayDialog("Проверка смерти персонажа и восстановления игрового процесса",
                "Проверены смерть при нулевом здоровье, потеря инвентаря в мешок с записью журнала, " +
                "восстановление показателей и очистка кровотечения/отдыха при возрождении, " +
                "точка возрождения у спального мешка с перезарядкой и обходом занятого места, " +
                "а также серверное одобрение возрождения в сетевой игре. " +
                "Фактическая смерть и возрождение подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
