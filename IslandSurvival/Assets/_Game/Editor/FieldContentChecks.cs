using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

internal static class FieldContentChecks
{
    [MenuItem("Island Survival/Проверить экспедиции")]
    private static void Run()
    {
        PlayerInventory.CheckFieldContent();
        Debug.Log("Проверены модели, исследование, возврат материалов, откат добычи и бесплатный крафт");
    }
}
