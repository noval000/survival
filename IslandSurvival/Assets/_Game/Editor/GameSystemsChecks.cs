using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "game systems must not error
    // out or lose items". Item moves build on Add/Remove/FreeFor, so those
    // primitives are checked first; the higher-level systems (crafting and wear,
    // storage transfers, death drops, dropped-item recovery) then verify that no
    // item is lost or duplicated end to end. The live Unity runtime, a real
    // device and an actual play session cannot run on the VPS, so the command
    // validates the contracts on the Mac and keeps the runtime-only parts
    // explicit: an actual gathering → storing → crafting → dying → picking up
    // session still needs Play Mode on the Mac and on devices.
    public static class GameSystemsChecks
    {
        [MenuItem("Island Survival/Проверить игровые системы на ошибки и потерю предметов")]
        public static void ValidateGameSystems()
        {
            // Item definitions must stay valid or every system breaks.
            ItemCatalog.CheckDefinitions();

            // Foundation: Add/Remove/FreeFor conserve items and respect limits.
            var foundationRoot = new GameObject("Проверка сохранности предметов инвентаря");
            try { foundationRoot.AddComponent<PlayerInventory>().CheckInventoryConservation(); }
            finally { Object.DestroyImmediate(foundationRoot); }

            // Crafting consumes materials and issues the output without loss.
            var craftRoot = new GameObject("Проверка крафта и износа");
            try { craftRoot.AddComponent<PlayerInventory>().CheckCraftAndWearSave(); }
            finally { Object.DestroyImmediate(craftRoot); }

            // Storage transfers move items between inventory and containers atomically.
            var storageRoot = new GameObject("Проверка переносов хранилища");
            try { storageRoot.AddComponent<PlayerInventory>().CheckStorageSave(); }
            finally { Object.DestroyImmediate(storageRoot); }

            // Sorting conserves every stack and its wear.
            var sortRoot = new GameObject("Проверка сортировки инвентаря");
            try { sortRoot.AddComponent<PlayerInventory>().CheckInventorySort(); }
            finally { Object.DestroyImmediate(sortRoot); }

            // Death drops exactly the carried inventory into a recoverable bag.
            var deathRoot = new GameObject("Проверка потери инвентаря при смерти");
            try { deathRoot.AddComponent<PlayerInventory>().CheckDeathDropSave(); }
            finally { Object.DestroyImmediate(deathRoot); }

            // Pickup is idempotent and dropped items are restored, never lost.
            PlayerInventory.CheckPickupRecovery();
            DropPersistence.CheckDeathJournalRecovery();
            DropPersistence.CheckHostWorldRecovery();

            EditorUtility.DisplayDialog("Проверка игровых систем на ошибки и потерю предметов",
                "Проверены сохранность предметов при добавлении/удалении и расчёте свободного места, " +
                "крафт и износ, переносы хранилищ, сортировка, потеря инвентаря при смерти и восстановление выброшенных предметов. " +
                "Фактическое поведение систем подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
