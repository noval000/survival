using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R29 (crafting, queues, material consumption and
    // storage). Crafting, the 5-slot queue, wood/stone/metal spending, the
    // research/forge gates and storage (12/30/48-slot containers, names, quick
    // transfer) were already implemented and partially covered by R09/R18. The
    // missing piece was a single deterministic contract for the whole surface:
    // the regular recipe catalog, the metal-spending path, the fixed queue limit
    // and the output-blocked guard that keeps a full inventory from losing the
    // finished item. Live behaviour still requires Play Mode on the Mac and on
    // devices; the command validates the deterministic contracts there.
    public static class CraftQueueStorageChecks
    {
        [MenuItem("Island Survival/Проверить крафт, очереди, расход материалов и хранение")]
        public static void ValidateCraftQueueStorage()
        {
            RecipeCatalog.CheckRecipes();

            var craftRoot = new GameObject("Проверка крафта, очереди и расхода материалов");
            craftRoot.SetActive(false); // Keep Awake from loading the real profile.
            try
            {
                var inventory = craftRoot.AddComponent<PlayerInventory>();
                inventory.CheckCraftAndWearSave();
                inventory.CheckCraftQueueStorage();
            }
            finally { Object.DestroyImmediate(craftRoot); }

            var storageRoot = new GameObject("Проверка хранения и переносов");
            storageRoot.SetActive(false);
            try
            {
                var inventory = storageRoot.AddComponent<PlayerInventory>();
                inventory.CheckStorageSave();
            }
            finally { Object.DestroyImmediate(storageRoot); }

            EditorUtility.DisplayDialog("Проверка крафта, очередей, расхода материалов и хранения",
                "Проверены каталог рецептов, постановка в очередь, лимит очереди, расход дерева/камня/металла, " +
                "блокировка выдачи при заполненном инвентаре, отмена заданий, износ инструментов и переносы " +
                "между инвентарём и хранилищами. Фактическое поведение подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
