using System;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of R19: the map, its markers, the compass and the
    // player's home display. The in-game compass maps the player's forward to
    // one of eight Russian cardinal points (with «С» north, matching the
    // north-up map) and stays clear of every permanent control; map squares use
    // the Russian grid (А–И columns, 1–10 rows); and marker labels (player,
    // home, bed, death, peers) stay inside the map frame. Like the other
    // release checks this validates the deterministic contract without touching
    // scenes, Build Settings or saves; the actual feel still requires Play Mode
    // on the Mac and on devices.
    public static class MapCompassChecks
    {
        [MenuItem("Island Survival/Проверить карту, метки, компас и дом")]
        public static void ValidateMapCompassAndHome()
        {
            GameplayHudLayout.CheckMapCompassAndHome();

            EditorUtility.DisplayDialog("Проверка карты, меток, компаса и дома",
                "Проверены карта, метки, компас и отображение своего дома: компас показывает направление " +
                "взгляда по восьми русским направлениям с севером «С», клетки карты именуются по русской " +
                "сетке (А–И, 1–10), а метки (вы, дом, спальник, последняя смерть, игроки) проецируются " +
                "внутрь карты. Фактическое отображение подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
