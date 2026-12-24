using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public static class CharacterModelChecks
    {
        [MenuItem("Island Survival/Проверить модели персонажей, рук, экипировки и анимаций")]
        public static void Check()
        {
            CharacterBody.CheckCharacterBodyContract();
            HandModel.CheckHandContract();
            GearVisual.CheckGearContract();
            Debug.Log("Проверка моделей персонажа, кисти, экипировки и фаз движения завершена.");
        }
    }
}
