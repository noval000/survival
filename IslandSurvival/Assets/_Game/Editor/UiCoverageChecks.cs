using System;
using System.Reflection;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only coverage audit that closes the R30 mobile redesign: it confirms,
    // in one place, that every required screen group is wired to the shared
    // visual components (surfaces, headings, cards, system windows and notices)
    // and that those components and each screen's drawing entry point still
    // exist. The per-marker source coverage is validated without Unity by
    // tools/validate_ui_coverage.py; here the contract is checked through
    // reflection plus the deterministic surface/window/layout audits, without
    // touching scenes, Build Settings or saves. The actual visual feel still
    // requires Play Mode on the Mac and on devices.
    public static class UiCoverageChecks
    {
        [MenuItem("Island Survival/Проверить охват всех экранов")]
        public static void ValidateUiCoverage()
        {
            CheckCoverageContract();
            IslandArt.CheckRuntimeSurfaceContract();
            SystemArtwork.CheckSystemWindowContract();
            GameplayHudLayout.CheckLayout();
            ConstructionHudLayout.CheckLayout();
            GameplayHudLayout.CheckMapCompassAndHome();
            PlayerInventory.CheckInventoryPanelLayout();
            MainMenu.CheckResponsiveLayout();

            EditorUtility.DisplayDialog("Проверка охвата всех экранов",
                "Семь групп экранов (меню и вход/серверы/настройки; HUD и контекстные действия; " +
                "инвентарь, экипировка и быстрые слоты; крафт, рецепты и очереди; строительство и выбор " +
                "конструкции; станции и контейнеры; карта, пауза, уведомления и системные окна) используют " +
                "единые компоненты: поверхности IslandArt.DrawStill, заголовки GameplayHud.Heading, карточки " +
                "GameplayHud.Card, системные окна SystemArtwork.Window и уведомления SystemUI. Фактический вид " +
                "подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }

        // A rename or removal of any shared component or of any screen's drawing
        // entry point must fail this audit, so the coverage summary cannot drift
        // from the runtime it describes.
        private static void CheckCoverageContract()
        {
            RequireMethod(typeof(GameplayHud), "Heading");
            RequireMethod(typeof(GameplayHud), "Card");
            RequireMethod(typeof(GameplayHud), "Divider");
            RequireMethod(typeof(GameplayHud), "Button");
            RequireMethod(typeof(GameplayHud), "Tab");
            RequireMethod(typeof(GameplayHud), "DrawMapBase");
            RequireMethod(typeof(SystemArtwork), "Window");
            RequireMethod(typeof(SystemArtwork), "Notice");
            RequireMethod(typeof(SystemArtwork), "Button");
            RequireMethod(typeof(IslandArt), "DrawStill");
            RequireMethod(typeof(StationArtwork), "Heading");
            RequireMethod(typeof(CraftArtwork), "Recipe");
            RequireMethod(typeof(ConstructionArtwork), "Card");
            RequireMethod(typeof(InventoryArtwork), "Equipment");
            RequireMethod(typeof(HudArtwork), "ContextAction");

            RequireMethod(typeof(MainMenu), "Start");
            RequireMethod(typeof(GamePause), "OnGUI");
            RequireMethod(typeof(HouseBuilder), "OnGUI");
            RequireMethod(typeof(PlayerInventory), "OnGUI");
            RequireMethod(typeof(SandboxNetwork), "OnGUI");
            RequireMethod(typeof(ResourceGatherer), "OnGUI");
        }

        private static void RequireMethod(Type type, string name)
        {
            var method = type.GetMethod(name,
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null)
                throw new InvalidOperationException(
                    "Не найден метод покрытия интерфейса: " + type.Name + "." + name);
        }
    }
}
