using System;
using System.IO;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public static class MobileUiChecks
    {
        [MenuItem("Island Survival/Проверить мобильную графику и Safe Area")]
        public static void Check()
        {
            CheckImports();
            CheckSafeArea();
            IslandThemeChecks.CheckFont(IslandTheme.RegularFontPath, IslandTheme.RegularFont);
            IslandThemeChecks.CheckFont(IslandTheme.BoldFontPath, IslandTheme.BoldFont);
            ItemCatalog.CheckDefinitions();
            PlayerInventory.CheckItemLocalization();
            MainMenu.CheckResponsiveLayout();
            GameplayHudLayout.CheckLayout();
            MobileControls.CheckSafeAreaLayout();
            PlayerInventory.CheckInventoryPanelLayout();
            HouseBuilder.CheckMobileBuildActionLayout();
            GamePause.CheckSystemLayout();
            GamePause.CheckGraphicsSettings();
            SandboxNetwork.CheckConnectionStatusLabels();
            SandboxNetwork.CheckStartupFailureActionsLayout();
            SandboxNetwork.CheckGameplayHudLayout();
            var root = new GameObject("Проверка адаптивности станций");
            root.SetActive(false);
            try { root.AddComponent<PlayerInventory>().CheckResearchUiSafeArea(); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("Проверены настройки импорта, геометрия интерфейса, кириллица и тексты предметов. Требуется визуальная проверка на iOS и Android.");
        }

        private static void CheckImports()
        {
            int checkedTextures = 0;
            int compressedTextures = 0;
            foreach (string file in Directory.GetFiles("Assets/_Game/Resources/IslandUI", "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer || importer.isReadable || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None ||
                    importer.filterMode != FilterMode.Bilinear || importer.wrapMode != TextureWrapMode.Clamp)
                    throw new InvalidOperationException("Некорректный импорт графики: " + path);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                bool opaque = importer.alphaSource == TextureImporterAlphaSource.None;
                string name = Path.GetFileNameWithoutExtension(path);
                bool roundFace = name.StartsWith("action_", StringComparison.Ordinal) ||
                    name.StartsWith("joystick_track_", StringComparison.Ordinal) || name.StartsWith("joystick_knob_", StringComparison.Ordinal) ||
                    name.StartsWith("stick_track_", StringComparison.Ordinal) || name.StartsWith("stick_knob_", StringComparison.Ordinal) ||
                    name.StartsWith("dial_", StringComparison.Ordinal);
                bool compressed = width >= 64 && height >= 64 && width * height >= 16384 && width % 4 == 0 && height % 4 == 0 &&
                    (opaque || importer.spriteBorder != Vector4.zero || roundFace || name == "island_card");
                var android = importer.GetPlatformTextureSettings("Android");
                var ios = importer.GetPlatformTextureSettings("iPhone");
                if (android.overridden != compressed || ios.overridden != compressed)
                    throw new InvalidOperationException("Неверный профиль мобильного импорта: " + path);
                if (compressed)
                {
                    CheckPlatform(android, opaque ? TextureImporterFormat.ETC2_RGB4 : TextureImporterFormat.ETC2_RGBA8, width, height, path);
                    CheckPlatform(ios, opaque ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4, width, height, path);
                    compressedTextures++;
                }
                checkedTextures++;
            }
            if (compressedTextures == 0) throw new InvalidOperationException("Отсутствуют мобильные профили импорта");
            Debug.Log($"Проверены {checkedTextures} текстур, {compressedTextures} с мобильным сжатием.");
        }

        private static void CheckPlatform(TextureImporterPlatformSettings settings, TextureImporterFormat format,
            int width, int height, string path)
        {
            if (settings.format != format || settings.maxTextureSize < Mathf.Max(width, height) ||
                settings.compressionQuality != 100 || settings.crunchedCompression || settings.allowsAlphaSplitting)
                throw new InvalidOperationException("Формат, размер или альфа-канал не соответствуют профилю: " + path);
        }

        private static void CheckSafeArea()
        {
            foreach (var test in new[]
            {
                (568, 320, new Rect(0, 0, 568, 320)),
                (480, 240, new Rect(12, 8, 444, 220)),
                (1170, 540, new Rect(62, 28, 1092, 504)),
                (1200, 540, new Rect(12, 28, 1114, 504)),
                (1024, 768, new Rect(12, 22, 1000, 734)),
                (2400, 1080, new Rect(90, 38, 2280, 1000)),
                (2400, 1080, new Rect(30, 38, 2280, 1000)),
                (1280, 720, new Rect(-20, -8, 1310, 740)),
                (1280, 720, new Rect(0, 0, 0, 720)),
                (1280, 720, new Rect(0, 0, 1280, 0)),
                (1280, 720, new Rect(1300, 0, 25, 50)),
                (1280, 720, new Rect(float.NaN, 0, 100, 100)),
                (1280, 720, new Rect(40, 20, 2000, 1000))
            })
            {
                var (width, height, reported) = test;
                Rect safe = IslandSafeArea.Resolve(reported, width, height);
                Contained(new Rect(0, 0, width, height), safe);
                Rect gui = IslandSafeArea.ToGui(safe, height);
                if (IslandSafeArea.ToGui(gui, height) != safe || MobileControls.ToGuiSafeArea(safe, height) != gui)
                    throw new InvalidOperationException("Рисование и касания используют разные координаты Safe Area");
                float scale = IslandSafeArea.MenuScale(safe, true);
                if (scale <= 0f || scale * 1280f > safe.width + .01f || scale * 720f > safe.height + .01f)
                    throw new InvalidOperationException("Масштаб Canvas превышает безопасную область");
                var hud = new GameplayHudLayout(gui);
                var inventory = new PlayerInventory.InventoryLayout(hud);
                foreach (Rect panel in new[] { hud.Vitals, hud.Network, inventory.Pack, inventory.Equipment, inventory.Side,
                    inventory.Footer, GamePause.PausePanelRect(gui) })
                    Contained(gui, panel);
                for (int i = 0; i < 6; i++) Contained(gui, hud.Tab((HudTab)i));
                foreach (bool mirrored in new[] { false, true })
                foreach (float factor in new[] { .8f, 1f, 1.4f })
                {
                    var controls = new MobileControls.ControlLayout(safe, mirrored, factor);
                    Rect quickbar = hud.Quickbar(mirrored, true);
                    Contained(gui, quickbar);
                    foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint })
                    {
                        Contained(safe, control);
                        if (quickbar.Overlaps(IslandSafeArea.ToGui(control, height)))
                            throw new InvalidOperationException("Быстрые слоты пересекают сенсорную зону");
                    }
                }
                var mapLayout = new GameplayMapLayout(gui);
                Contained(gui, mapLayout.Frame);
                foreach (Rect part in new[] { mapLayout.Map, mapLayout.Title, mapLayout.Legend })
                    Contained(mapLayout.Frame, part);
                for (int i = 0; i < 6; i++)
                    if (mapLayout.Frame.Overlaps(hud.Tab((HudTab)i)))
                        throw new InvalidOperationException("Карта перекрывает навигацию");
                for (int i = 0; i < GameplayMapLayout.Cells; i++)
                {
                    Contained(mapLayout.Frame, mapLayout.Column(i));
                    Contained(mapLayout.Frame, mapLayout.Row(i));
                }
                Rect map = mapLayout.Map;
                foreach (float x in new[] { map.xMin, map.center.x, map.xMax })
                foreach (float y in new[] { map.yMin, map.center.y, map.yMax })
                    Contained(map, GameplayHud.MapMarkerLabelRect(map, new Vector2(x, y)));

                Rect failure = SandboxNetwork.StartupFailurePanel(gui);
                Contained(gui, failure);
                SandboxNetwork.LayoutStartupFailureActions(failure, gui, out Rect retry, out Rect menu);
                Rect[] dialog = { SandboxNetwork.StartupFailureHeader(failure),
                    SandboxNetwork.StartupFailureNotice(failure), retry, menu };
                for (int i = 0; i < dialog.Length; i++)
                {
                    Contained(failure, dialog[i]);
                    for (int j = 0; j < i; j++)
                        if (dialog[i].Overlaps(dialog[j]))
                            throw new InvalidOperationException("Перекрытие элементов диалога соединения");
                }
            }
            if (GameplayMapLayout.Square(0, 0) != "А1" || GameplayMapLayout.Square(6, 9) != "Ё10" ||
                GameplayMapLayout.Square(9, 9) != "И10")
                throw new InvalidOperationException("Неверные русские координаты карты");
            if (IslandSafeArea.Resolve(new Rect(-10, 5, 200, 125), 160, 100) != new Rect(0, 5, 160, 95) ||
                IslandSafeArea.Resolve(Rect.zero, 160, 100) != new Rect(0, 0, 160, 100))
                throw new InvalidOperationException("Неверное ограничение Safe Area при смене ориентации");
        }

        private static void Contained(Rect outer, Rect inner)
        {
            const float epsilon = .01f;
            if (inner.width <= 0f || inner.height <= 0f || inner.xMin < outer.xMin - epsilon || inner.yMin < outer.yMin - epsilon ||
                inner.xMax > outer.xMax + epsilon || inner.yMax > outer.yMax + epsilon)
                throw new InvalidOperationException("Элемент за пределами безопасной области: " + inner);
        }
    }
}
