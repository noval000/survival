using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using IslandSurvival.UI;

namespace IslandSurvival.Editor
{
    public static class MainMenuSetup
    {
        [MenuItem("Island Survival/Проверить главное меню")]
        public static void CheckMainMenuPresentation()
        {
            MainMenu.CheckResponsiveLayout();
            MainMenu.CheckAccountSessionUiState();
            MainMenu.CheckGameHostConfiguration();
            MainMenu.CheckServerListLoadingState();
            MainMenu.CheckServerListSessionGate();
            EditorUtility.DisplayDialog("Проверка главного меню",
                "Проверены слои панорамы, логотип, состояния кнопок, границы и зоны нажатия экранов, состояния профиля и блокировка действий при запросах. Фактическое отображение и работа сети требуют проверки на устройствах.", "ОК");
        }

        [MenuItem("Island Survival/Проверить игровой HUD")]
        public static void CheckGameplayHud()
        {
            GameplayHudLayout.CheckLayout();
            GameplayHudPreview.CheckArtwork();
            IslandSurvival.Player.SandboxNetwork.CheckGameplayHudLayout();
            IslandSurvival.Player.GamePause.CheckGraphicsSettings();
            EditorUtility.DisplayDialog("Проверка игрового HUD", "Проверены спрайты и состояния HUD, границы панелей, быстрых слотов и пересечения с сенсорными зонами. Отображение и ввод принимаются на физических устройствах.", "ОК");
        }

        [MenuItem("Island Survival/Проверить сенсорное управление")]
        public static void CheckTouchControls()
        {
            IslandSurvival.Player.MobileControls.CheckMobileInputValidation();
            IslandSurvival.Player.MobileControls.CheckSafeAreaLayout();
            IslandSurvival.Player.PlayerController.CheckMobileInputReset();
            GameplayHudLayout.CheckLayout();
            IslandSurvival.Player.HouseBuilder.CheckMobileBuildActionLayout();
            IslandSurvival.Player.GamePause.CheckGraphicsSettings();
            EditorUtility.DisplayDialog("Проверка сенсорного управления",
                "Проверены геометрия сенсорных зон, расчёт джойстика и обзора, сброс команд и настройки. Одновременные касания и гироскоп проверяются на физических устройствах.", "ОК");
        }

        [MenuItem("Island Survival/Проверить инвентарь")]
        public static void CheckInventoryPresentation()
        {
            IslandSurvival.Player.PlayerInventory.CheckInventoryPanelLayout();
            var root = new GameObject("Проверка жестов инвентаря");
            try
            {
                root.SetActive(false);
                root.AddComponent<IslandSurvival.Player.PlayerInventory>().CheckInventoryPointerCancellation();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            EditorUtility.DisplayDialog("Проверка инвентаря",
                "Проверены границы панелей, страницы контейнеров, порог перетаскивания и отмена касания. Реальные переносы и клавиатура проверяются на физических устройствах.", "ОК");
        }

        [MenuItem("Island Survival/Проверить крафт и станции")]
        public static void CheckCraftPresentation()
        {
            var root = new GameObject("Проверка крафта и станций");
            root.SetActive(false);
            try
            {
                var inventory = root.AddComponent<IslandSurvival.Player.PlayerInventory>();
                inventory.CheckResearchUiSafeArea();
                inventory.CheckCraftPresentation();
                inventory.CheckGearCrafting();
                IslandSurvival.Player.PlayerInventory.CheckCraftSearch();
                IslandSurvival.Player.GearRecipeCatalog.CheckGearRecipes();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            EditorUtility.DisplayDialog("Проверка крафта и станций",
                "Проверены геометрия, поиск, количество, доступность рецептов и выбор задания. Отображение и управление проверяются на телефонах.", "ОК");
        }

        [MenuItem("Island Survival/Проверить строительство и замки")]
        public static void CheckConstructionPresentation()
        {
            IslandSurvival.Player.HouseBuilder.CheckMobileBuildActionLayout();
            var root = new GameObject("Проверка интерфейса замков");
            try
            {
                root.SetActive(false);
                root.AddComponent<IslandSurvival.Player.HouseBuilder>();
                root.AddComponent<IslandSurvival.Player.PlayerInventory>().CheckLockPresentation();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            EditorUtility.DisplayDialog("Проверка строительства и замков",
                "Проверены границы панелей, стоимость обслуживания и доступность операций с замками. Реальные действия и отображение требуют проверки на телефонах.", "ОК");
        }

        [MenuItem("Island Survival/Check Responsive Menu Layout")]
        public static void CheckResponsiveLayout()
        {
            MainMenu.CheckResponsiveLayout();
            IslandSurvival.Player.PlayerInventory.CheckInventoryPanelLayout();
            GameplayHudLayout.CheckLayout();
            IslandSurvival.Player.MobileControls.CheckMobileInputValidation();
            IslandSurvival.Player.MobileControls.CheckSafeAreaLayout();
            IslandSurvival.Player.HouseBuilder.CheckMobileBuildActionLayout();
            IslandSurvival.Player.SandboxNetwork.CheckGameplayHudLayout();
            IslandSurvival.Player.SandboxNetwork.CheckStartupFailureActionsLayout();
            IslandSurvival.Player.GamePause.CheckGraphicsSettings();

            var inventoryRoot = new GameObject("Проверка адаптивной раскладки инвентаря");
            try
            {
                inventoryRoot.SetActive(false);
                var inventory = inventoryRoot.AddComponent<IslandSurvival.Player.PlayerInventory>();
                inventory.CheckResearchUiSafeArea();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inventoryRoot);
            }

            EditorUtility.DisplayDialog("Проверка мобильного интерфейса", "Расчёты главного меню, сетевого HUD, мобильного ввода, паузы, строительства, инвентаря, исследований, крафта и состояния подключения для Safe Area и компактных экранов пройдены. Это редакторская геометрическая проверка; фактическое отображение нужно принять на iOS и Android.", "ОК");
        }

        [MenuItem("Island Survival/Check Secure Authentication URLs")]
        public static void CheckSecureAuthenticationUrls()
        {
            MainMenu.CheckSecureApiUrlParsing();
            MainMenu.CheckActiveSessionAuthenticationGuard();
            MainMenu.CheckAccountSessionUiState();
            IslandSurvival.Player.PlayerInventory.CheckExpiredAuthenticatedProfileResponse();
            EditorUtility.DisplayDialog("Проверка авторизации", "HTTPS адреса API принимаются, HTTP и URL с учётными данными/параметрами отклоняются. При активной сессии скрывается форма входа, после выхода снова появляется; ответ 401 закрывает профиль и завершает локальную сессию.", "ОК");
        }

        [MenuItem("Island Survival/Проверить каталог Island 39")]
        public static void CheckIsland39ServerCatalog()
        {
            MainMenu.CheckGameHostConfiguration();
            MainMenu.CheckServerListLoadingState();
            MainMenu.CheckServerListSessionGate();
            EditorUtility.DisplayDialog("Проверка списка серверов",
                "Проверены имя мира, адрес, UDP-порт и число игроков из каталога, закрытый каталог до подтверждения сессии, а также состояние ожидания с отключённой кнопкой подключения.", "ОК");
        }

        [MenuItem("Island Survival/Generate Main Menu")]
        public static void Generate()
        {
            string island=EditorSceneManager.GetActiveScene().path;
            if(!island.StartsWith("Assets/_Game/Generated/Island") || !island.EndsWith(".unity"))
            { EditorUtility.DisplayDialog("Island Survival","Сначала откройте существующую сцену острова.","OK"); return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string folder="Assets/_Game/Scenes";
            if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Game","Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Menu Camera").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.09f,.11f,.12f);
            camera.gameObject.AddComponent<AudioListener>();
            var menu=new GameObject("Main Menu").AddComponent<MainMenu>();
            menu.islandScene=island;
            menu.background=Resources.Load<Sprite>("IslandUI/Menu/panorama");
            if(!menu.background) menu.background=ImportSprite("Assets/_Game/UI/Backgrounds/main_menu_background.png",2048);
            menu.logo=Resources.Load<Sprite>("IslandUI/Menu/wordmark");
            if(!menu.logo) menu.logo=ImportSprite("Assets/_Game/UI/Logos/island_survival_logo.png",1024);
            string path=folder+"/MainMenu.unity";
            if(!EditorSceneManager.SaveScene(scene,path)) return;
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true),new EditorBuildSettingsScene(island,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("Main menu generated. Build order: "+path+" -> "+island);
        }
        private static Sprite ImportSprite(string path,int size)
        {
            if(AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.mipmapEnabled=false;
                importer.alphaIsTransparency=true;
                importer.maxTextureSize=size;
                importer.SaveAndReimport();
            }
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite) Debug.LogWarning("Missing menu sprite: "+path);
            return sprite;
        }
    }
}
