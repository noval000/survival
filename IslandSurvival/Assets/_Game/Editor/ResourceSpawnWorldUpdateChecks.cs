using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R25: resource spawning and world object updates.
    // Resource spawning is implemented as the deterministic location loot grant
    // (IslandLocations.SpawnLoot) on top of the natural material nodes; world
    // object updates are the resource respawn clock (ResourcePersistence) and
    // the distance streaming (IslandObjectVisibility). This command validates
    // the deterministic contract without touching scenes, Build Settings or
    // saves: the loot catalogue is complete and spawnable, the gathering clamp
    // keeps small grants collectable, depleted resources respawn on schedule
    // and the visibility registry stays within its budget.
    public static class ResourceSpawnWorldUpdateChecks
    {
        [MenuItem("Island Survival/Проверить появление ресурсов и обновление объектов мира")]
        public static void ValidateResourceSpawnAndWorldUpdate()
        {
            LocationCatalog.CheckLocationCatalog();
            IslandLocations.CheckLootSpawnContract();
            ResourcePersistence.CheckResourceRespawn();
            IslandObjectVisibility.CheckVisibilityBudget();

            var root = new GameObject("Проверка обновления объектов мира");
            try
            {
                var resources = root.AddComponent<ResourcePersistence>();
                resources.CheckRespawnSave();
                resources.CheckRespawnOverlapBuffer();
            }
            finally { Object.DestroyImmediate(root); }

            EditorUtility.DisplayDialog("Проверка появления ресурсов и обновления объектов мира",
                "Проверены выдача содержимого локаций (детерминированное размещение и сбор малых выдач), " +
                "восстановление исчерпанных ресурсов (срок и занятость площадки) и потоковая видимость " +
                "объектов мира. Фактическое появление и обновление подтверждаются в Unity на Mac.",
                "ОК");
        }
    }
}
