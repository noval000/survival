using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of R26: character needs, eating, rest and healing.
    // Needs (hunger, thirst, stamina and the climate/comfort model), eating
    // (berries, cooked berries, water), healing (bandage that also stops
    // bleeding) were already implemented. The missing part was an explicit
    // «отдых» action: the sleeping bag was only a respawn anchor, so rest now
    // recovers health and stamina near a placed bag while food and water keep
    // draining. This command validates the deterministic contract without
    // touching scenes, Build Settings or saves; actual feel still needs Play
    // Mode on the Mac and devices.
    public static class CharacterNeedsChecks
    {
        [MenuItem("Island Survival/Проверить потребности, питание, отдых и лечение")]
        public static void ValidateCharacterNeeds()
        {
            ItemCatalog.CheckDefinitions();
            SurvivalVitals.CheckRestContract();
            SurvivalVitals.CheckThermalComfort();
            SurvivalVitals.CheckShelterExposure();
            SurvivalVitals.CheckShelterRaycast();

            var root = new GameObject("Проверка потребностей, питания, отдыха и лечения");
            try
            {
                var inventory = root.AddComponent<PlayerInventory>();
                var vitals = root.AddComponent<SurvivalVitals>();
                var controller = root.AddComponent<PlayerController>();

                // Needs: hunger/thirst/stamina decay and the climate/comfort model.
                inventory.CheckSurvivalTickSave();
                vitals.CheckMeleeStaminaSave(inventory);
                // Eating and healing: food, water and the bandage.
                inventory.CheckConsumableCommit(vitals);
                vitals.CheckWound(inventory);
                // Rest: the sleeping bag now also recovers health and stamina.
                vitals.CheckRestRecovery(controller, inventory);
                // The sleeping bag's respawn anchor and cooldown stay intact.
                inventory.CheckSleepingBagCommit(controller);
                controller.CheckRespawnCooldownCommit();
                controller.CheckRespawnClearance();
            }
            finally { Object.DestroyImmediate(root); }

            EditorUtility.DisplayDialog("Проверка потребностей, питания, отдыха и лечения",
                "Проверены расход и сохранение голода, жажды и выносливости, климат и комфорт, " +
                "употребление ягод, запечённых ягод и воды, лечение бинтом и остановка кровотечения, " +
                "а также новый отдых у спального мешка (восстановление здоровья и сил с расходом пищи). " +
                "Фактическое состояние подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
