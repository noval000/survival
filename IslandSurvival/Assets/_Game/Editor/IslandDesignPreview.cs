using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class IslandDesignPreview : EditorWindow
    {
        private const string Root = "Assets/_Game/Resources/IslandUI/";
        private const int PageSize = 24;
        private static readonly string[] Tabs = { "Меню и палитра", "Поверхности", "Ресурсы", "Экраны и проверки" };
        private static readonly string[] Backgrounds = { "Графит", "Светлый фон", "Пейзаж" };
        private static readonly string[] NoticeNames = { "Информация", "Ожидание", "Успех", "Нет соединения", "Ошибка" };
        private static readonly string[] NoticeExamples = { "Войдите для сетевой игры", "Проверяем учётную запись…",
            "Учётная запись подтверждена", "Сервер недоступен", "Не удалось подключиться" };
        private static readonly (string title, string preview, string check)[] Sections = {
            ("Дизайн-система", null, "Проверить дизайн-систему"),
            ("Главное меню, профиль, серверы, LAN", null, "Проверить главное меню"),
            ("Анимации", "Предпросмотр анимаций", "Проверить анимации интерфейса"),
            ("Игровой HUD", "Предпросмотр игрового HUD", "Проверить игровой HUD"),
            ("Сенсорное управление", null, "Проверить сенсорное управление"),
            ("Инвентарь и экипировка", "Предпросмотр инвентаря", "Проверить графику инвентаря"),
            ("Перетаскивание и контейнеры", null, "Проверить инвентарь"),
            ("Крафт", "Предпросмотр крафта", "Проверить графику крафта"),
            ("Раскладка крафта и станций", null, "Проверить крафт и станции"),
            ("Строительство и замки", "Предпросмотр строительства и замков", "Проверить графику строительства и замков"),
            ("Доступность обслуживания и замков", null, "Проверить строительство и замки"),
            ("Станции и контейнеры", "Предпросмотр станций и контейнеров", "Проверить графику станций"),
            ("Пауза, настройки, уведомления", "Предпросмотр паузы и уведомлений", "Проверить системный интерфейс"),
            ("Мобильный импорт и безопасная область", null, "Проверить мобильную графику и Safe Area"),
            ("Предметы", null, "Проверить иконки и модели предметов")
        };

        private int tab, group, background, menuState, noticeTone, page, folder;
        private float sampleScale = 1f;
        private string query = "", selectedPath;
        private Vector2 scroll;
        private string[] paths = Array.Empty<string>(), folders = Array.Empty<string>(), folderLabels = Array.Empty<string>();
        private string[] filtered = Array.Empty<string>();
        private readonly Dictionary<string, Texture2D> thumbnails = new Dictionary<string, Texture2D>();

        [MenuItem("Island Survival/Предпросмотр всей дизайн-системы", false, 10)]
        private static void Open()
        {
            var window = GetWindow<IslandDesignPreview>("Дизайн-система острова");
            window.minSize = new Vector2(850, 580);
            window.Show();
        }

        private void OnEnable() => RefreshAssets();
        private void OnProjectChange() => RefreshAssets();

        private void RefreshAssets()
        {
            paths = Directory.Exists(Root) ? Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal).ToArray() : Array.Empty<string>();
            folders = new[] { "" }.Concat(paths.Select(path => path.Substring(Root.Length).Split('/')[0])
                .Distinct().OrderBy(path => path, StringComparer.Ordinal)).ToArray();
            folderLabels = folders.Select(FolderLabel).ToArray();
            folder = Mathf.Clamp(folder, 0, folders.Length - 1);
            if (!paths.Contains(selectedPath)) selectedPath = null;
            FilterAssets();
        }

        private static string FolderLabel(string name)
        {
            switch (name)
            {
                case "": return "Все ресурсы";
                case "Access": return "Профиль и сеть";
                case "Art": return "Базовая графика";
                case "Components": return "Подсветка и кольцо";
                case "Construction": return "Строительство";
                case "Craft": return "Крафт";
                case "Hud": return "Игровой HUD";
                case "Inventory": return "Инвентарь";
                case "Items": return "Предметы";
                case "Menu": return "Главное меню";
                case "Stations": return "Станции";
                case "SystemUI": return "Системный интерфейс";
                default: return name;
            }
        }

        private void FilterAssets()
        {
            string prefix = Root + (folder == 0 ? "" : folders[folder] + "/");
            filtered = paths.Where(path => path.StartsWith(prefix, StringComparison.Ordinal) &&
                path.Substring(Root.Length).IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            if (!filtered.Contains(selectedPath)) selectedPath = null;
            page = 0;
            thumbnails.Clear();
        }

        private Texture2D Texture(string path)
        {
            if (!thumbnails.TryGetValue(path, out var texture))
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                thumbnails.Add(path, texture);
            }
            return texture;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Остров 39 • Визуальная мастерская", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Импортированная графика  /  Компоненты игры  /  Приёмка", EditorStyles.miniLabel);
            int next = GUILayout.Toolbar(tab, Tabs);
            if (next != tab)
            {
                tab = next;
                scroll = Vector2.zero;
                thumbnails.Clear();
                GUIUtility.ExitGUI();
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawOverview(); break;
                case 1: DrawSurfaces(); break;
                case 2: DrawAssets(); break;
                case 3: DrawChecks(); break;
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawOverview()
        {
            EditorGUILayout.HelpBox("Образцы меню и профиля используют импортированные изображения и общие функции рисования. Полные экраны Unity UI проверяются в существующем главном меню в режиме игры.", MessageType.Info);
            menuState = EditorGUILayout.Popup("Состояние элементов", menuState, IslandDesignCatalog.States);
            noticeTone = EditorGUILayout.Popup("Состояние подключения", noticeTone, NoticeNames);
            Rect bounds = GUILayoutUtility.GetRect(1f, 340f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                using var skin = IslandTheme.UsePreviewSkin();
                DrawMenuSamples(bounds, (ArtState)menuState, (NoticeTone)noticeTone);
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Цвета и типографика", EditorStyles.boldLabel);
            Rect palette = GUILayoutUtility.GetRect(1f, 116f, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            using var theme = IslandTheme.UsePreviewSkin();
            DrawPalette(palette);
        }

        private void DrawMenuSamples(Rect area, ArtState state, NoticeTone tone)
        {
            GameplayHud.Fill(area, IslandTheme.Surface);
            DrawTexture(area, "Menu/panorama", ScaleMode.ScaleAndCrop);
            DrawTexture(area, "Menu/scrim", ScaleMode.StretchToFill);
            float w = (area.width - 36f) / 3f;
            var menu = new Rect(area.x + 9f, area.y + 10f, w, area.height - 20f);
            var auth = new Rect(menu.xMax + 9f, menu.y, w, menu.height);
            var server = new Rect(auth.xMax + 9f, menu.y, w, menu.height);
            DrawTexture(new Rect(menu.x, menu.y + 4f, w, 98f), "Menu/wordmark");
            DrawMenuButton(new Rect(menu.x, menu.y + 117f, w, 62f), "Одиночная игра", "Menu/icon_play", ArtSurface.MenuPrimary, state);
            DrawMenuButton(new Rect(menu.x, menu.y + 189f, w, 62f), "Локальная песочница", "Menu/icon_lan", ArtSurface.MenuSecondary, state);
            DrawMenuButton(new Rect(menu.x, menu.y + 261f, w, 50f), "Настройки", "Menu/icon_settings", ArtSurface.MenuSecondary, state);

            IslandArt.DrawStill(auth, ArtSurface.AccessPanel);
            IslandArt.DrawStill(server, ArtSurface.AccessPanel);
            DrawTexture(new Rect(auth.x + 9, auth.y + 9, 48, 48), "Access/account_seal");
            GameplayHud.Label(new Rect(auth.x + 62, auth.y + 9, w - 70, 48), "Вход и регистрация", 16, IslandTheme.TextColor, emphasis: true);
            DrawAccountField(new Rect(auth.x + 9, auth.y + 70, w - 18, 60), "Логин", "Имя игрока", "person", state);
            DrawAccountField(new Rect(auth.x + 9, auth.y + 139, w - 18, 60), "Пароль", "••••••••••", "lock", state);
            DrawMenuButton(new Rect(auth.x + 9, auth.y + 214, w - 18, 52), "Войти", "Access/icon_unlock", ArtSurface.MenuPrimary, state);
            GameplayHud.Label(new Rect(auth.x + 9, auth.y + 280, w - 18, 24), "Образец полей и кнопок", 13, IslandTheme.MutedText);

            DrawTexture(new Rect(server.x + 9, server.y + 9, w - 18, 80), "Access/island_card");
            GameplayHud.Label(new Rect(server.x + 9, server.y + 92, w - 18, 31), "Остров 39", 22, IslandTheme.Accent, emphasis: true);
            Rect notice = new Rect(server.x + 9, server.y + 135, w - 18, 82);
            IslandArt.DrawStill(notice, ConnectionArtwork.Surface(tone));
            var icon = ConnectionArtwork.Icon(tone);
            if (icon) GUI.DrawTexture(new Rect(notice.x + 5, notice.center.y - 17, 34, 34), icon.texture, ScaleMode.ScaleToFit, true);
            GameplayHud.WrappedLabel(new Rect(notice.x + 42, notice.y + 6, notice.width - 48, notice.height - 12), NoticeExamples[(int)tone], 15);
            DrawMenuButton(new Rect(server.x + 9, server.y + 229, w - 18, 52), "Подключиться", "Access/icon_network", ArtSurface.MenuPrimary,
                tone == NoticeTone.Success ? state : ArtState.Disabled);
        }

        private void DrawMenuButton(Rect rect, string title, string iconPath, ArtSurface surface, ArtState state)
        {
            IslandArt.DrawStill(rect, surface, state);
            Color color = IslandArt.Foreground(surface, state);
            Color previous = GUI.color;
            GUI.color *= color;
            DrawTexture(new Rect(rect.x + 8, rect.center.y - 22, 44, 44), iconPath);
            GUI.color = previous;
            GameplayHud.Label(new Rect(rect.x + 54, rect.y, rect.width - 61, rect.height), title, 17, color, emphasis: true);
        }

        private void DrawAccountField(Rect rect, string title, string value, string icon, ArtState state)
        {
            IslandArt.DrawStill(rect, ArtSurface.AccountField, state);
            Color previous = GUI.color;
            GUI.color *= IslandTheme.Accent;
            DrawTexture(new Rect(rect.x + 7, rect.center.y - 21, 42, 42), "Access/icon_" + icon);
            GUI.color = previous;
            GameplayHud.Label(new Rect(rect.x + 53, rect.y + 4, rect.width - 59, 20), title, 12, IslandTheme.MutedText, TextAnchor.MiddleLeft);
            GameplayHud.Label(new Rect(rect.x + 53, rect.y + 24, rect.width - 59, 29), value, 16, IslandArt.Foreground(ArtSurface.AccountField, state), TextAnchor.MiddleLeft);
        }

        private static void DrawPalette(Rect area)
        {
            GameplayHud.Fill(area, IslandTheme.Surface);
            var colors = new[] { IslandTheme.Panel, IslandTheme.Surface, IslandTheme.TextColor, IslandTheme.MutedText,
                IslandTheme.Accent, IslandTheme.Health, IslandTheme.Hunger, IslandTheme.Thirst, IslandTheme.Success };
            string[] names = { "Панель", "Поверхность", "Текст", "Вторичный", "Акцент", "Здоровье", "Голод", "Жажда", "Успех" };
            float width = area.width / colors.Length;
            for (int i = 0; i < colors.Length; i++)
            {
                var swatch = new Rect(area.x + i * width + 3, area.y + 3, width - 6, 43);
                GameplayHud.Fill(swatch, colors[i]);
                GameplayHud.Label(new Rect(swatch.x, swatch.yMax + 3, swatch.width, 22), names[i], 13, IslandTheme.TextColor);
            }
            GameplayHud.Fill(new Rect(area.x, area.y + 76, area.width, 40), IslandTheme.Surface);
            GameplayHud.Label(new Rect(area.x + 5, area.y + 76, area.width * .5f - 10, 40), "Остров 39 • 48/60 • 18 °C", 18, IslandTheme.TextColor);
            GameplayHud.Label(new Rect(area.center.x, area.y + 76, area.width * .5f - 5, 40), "Выживание • Ёж • № 39", 20, IslandTheme.Accent, emphasis: true);
        }

        private void DrawSurfaces()
        {
            EditorGUILayout.BeginHorizontal();
            int nextGroup = EditorGUILayout.Popup("Раздел", group, IslandDesignCatalog.Groups);
            background = EditorGUILayout.Popup("Фон", background, Backgrounds);
            EditorGUILayout.EndHorizontal();
            if (nextGroup != group)
            {
                group = nextGroup;
                scroll = Vector2.zero;
                GUIUtility.ExitGUI();
            }
            sampleScale = EditorGUILayout.Slider("Размер образцов", sampleScale, .55f, 1f);
            EditorGUILayout.LabelField("Интерактивные поверхности имеют четыре состояния. Шкалы и панели имеют единую поверхность.", EditorStyles.wordWrappedLabel);
            foreach (var entry in IslandDesignCatalog.Entries)
            {
                if (entry.Group != group) continue;
                EditorGUILayout.LabelField(entry.Title + "  •  " + entry.Surface, EditorStyles.boldLabel);
                Rect row = GUILayoutUtility.GetRect(1f, 105f, GUILayout.ExpandWidth(true));
                if (Event.current.type != EventType.Repaint) continue;
                using var skin = IslandTheme.UsePreviewSkin();
                DrawSurfaceRow(row, entry);
            }
        }

        private void DrawSurfaceRow(Rect row, IslandDesignCatalog.Entry entry)
        {
            DrawBackground(row);
            int count = entry.Interactive ? IslandDesignCatalog.States.Length : 1;
            float width = row.width / count;
            bool round = IslandArt.IsRound(entry.Surface);
            for (int i = 0; i < count; i++)
            {
                var cell = new Rect(row.x + i * width, row.y, width, row.height);
                var state = (ArtState)i;
                var sprite = IslandArt.Sprite(entry.Surface, state);
                float aspect = sprite && !round ? sprite.rect.width / sprite.rect.height : 1f;
                float sampleWidth = Mathf.Min(Mathf.Min(210f, width * .9f), 68f * aspect);
                var size = new Vector2(sampleWidth, sampleWidth / aspect) * sampleScale;
                var sample = new Rect(new Vector2(cell.center.x, cell.y + 38f) - size * .5f, size);
                if (sprite) IslandArt.DrawStill(sample, entry.Surface, state);
                else GameplayHud.Label(sample, "Спрайт отсутствует", 14, IslandTheme.Accent);
                Rect caption = new Rect(cell.x + 4, cell.yMax - 26f, cell.width - 8, 24f);
                GameplayHud.Fill(caption, IslandTheme.Panel);
                GameplayHud.Label(caption, entry.Interactive ? IslandDesignCatalog.States[i] : "Единая поверхность", 14, IslandTheme.TextColor);
            }
        }

        private void DrawBackground(Rect rect)
        {
            GameplayHud.Fill(rect, background == 1 ? new Color32(184, 191, 176, 255) : IslandTheme.Surface);
            if (background == 2) DrawTexture(rect, "Menu/panorama", ScaleMode.ScaleAndCrop);
        }

        private void DrawAssets()
        {
            EditorGUI.BeginChangeCheck();
            folder = EditorGUILayout.Popup("Раздел ресурсов", folder, folderLabels);
            query = EditorGUILayout.TextField("Поиск по имени файла", query);
            if (EditorGUI.EndChangeCheck())
            {
                FilterAssets();
                GUIUtility.ExitGUI();
            }
            background = EditorGUILayout.Popup("Фон", background, Backgrounds);
            int pages = Mathf.Max(1, Mathf.CeilToInt(filtered.Length / (float)PageSize));
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Найдено: {filtered.Length} из {paths.Length}", GUILayout.Width(220));
            using (new EditorGUI.DisabledScope(page == 0))
                if (GUILayout.Button("Назад")) SetPage(page - 1);
            GUILayout.Label($"{page + 1} / {pages}", GUILayout.Width(70));
            using (new EditorGUI.DisabledScope(page >= pages - 1))
                if (GUILayout.Button("Далее")) SetPage(page + 1);
            if (GUILayout.Button("Обновить"))
            {
                RefreshAssets();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
            if (selectedPath != null) DrawAssetDetails();
            if (filtered.Length == 0)
            {
                EditorGUILayout.HelpBox("Ресурсы по этому запросу не найдены.", MessageType.Info);
                return;
            }
            for (int i = page * PageSize; i < Mathf.Min((page + 1) * PageSize, filtered.Length); i += 4)
            {
                EditorGUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 4, Mathf.Min((page + 1) * PageSize, filtered.Length)); j++)
                    DrawAssetTile(filtered[j]);
                EditorGUILayout.EndHorizontal();
            }
        }

        private void SetPage(int value)
        {
            page = value;
            thumbnails.Clear();
            GUIUtility.ExitGUI();
        }

        private void DrawAssetTile(string path)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width((position.width - 56f) / 4f));
            Rect rect = GUILayoutUtility.GetRect(1f, 100f, GUILayout.ExpandWidth(true));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                selectedPath = path;
                GUIUtility.ExitGUI();
            }
            if (Event.current.type == EventType.Repaint)
            {
                DrawBackground(rect);
                var texture = Texture(path);
                if (texture) GUI.DrawTexture(IslandMotion.Scale(rect, .9f), texture, ScaleMode.ScaleToFit, true);
                else GameplayHud.Label(rect, "Ошибка импорта", 14, IslandTheme.Accent);
            }
            EditorGUILayout.LabelField(new GUIContent(Path.GetFileNameWithoutExtension(path), path), EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawAssetDetails()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Выбранный ресурс", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(selectedPath.Substring(Root.Length), GUILayout.Height(18));
            var texture = Texture(selectedPath);
            if (texture)
            {
                Rect preview = GUILayoutUtility.GetRect(1f, 170f, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint)
                {
                    DrawBackground(preview);
                    GUI.DrawTexture(preview, texture, ScaleMode.ScaleToFit, true);
                }
                EditorGUILayout.LabelField($"Импорт: {texture.width} × {texture.height} • {texture.format} • Mip-уровней: {texture.mipmapCount}");
                if (AssetImporter.GetAtPath(selectedPath) is TextureImporter importer)
                    EditorGUILayout.LabelField($"Android: {Format(importer, "Android")}  /  iOS: {Format(importer, "iPhone")}");
                if (GUILayout.Button("Показать в проекте"))
                {
                    Selection.activeObject = texture;
                    EditorGUIUtility.PingObject(texture);
                }
            }
            else EditorGUILayout.HelpBox("Текстура не импортирована.", MessageType.Error);
            if (GUILayout.Button("Закрыть образец"))
            {
                selectedPath = null;
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndVertical();
        }

        private static string Format(TextureImporter importer, string platform)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            return settings.overridden ? settings.format.ToString() : "Общий импорт";
        }

        private void DrawTexture(Rect rect, string relative, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            var texture = Texture(Root + relative + ".png");
            if (texture) GUI.DrawTexture(rect, texture, mode, true);
        }

        private static void DrawChecks()
        {
            EditorGUILayout.HelpBox("Предпросмотры показывают игровые ресурсы и компоненты. Команды проверяют импорт, состояния и геометрию. Визуальную приёмку в режиме игры и на устройствах фиксирует владелец проекта.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                foreach (var section in Sections)
                {
                    EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                    GUILayout.Label(section.title, GUILayout.ExpandWidth(true));
                    if (section.preview != null && GUILayout.Button("Предпросмотр", GUILayout.Width(132))) RunCommand(section.preview);
                    if (GUILayout.Button("Проверка", GUILayout.Width(100))) RunCommand(section.check);
                    EditorGUILayout.EndHorizontal();
                }
                if (GUILayout.Button("Проверить полноту каталога")) CheckCatalog();
            }
            if (GUILayout.Button("Открыть полный чек-лист приёмки"))
            {
                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/design/UI_ACCEPTANCE.md"));
                if (File.Exists(path)) EditorUtility.OpenWithDefaultApp(path);
                else EditorUtility.DisplayDialog("Чек-лист", "Файл docs/design/UI_ACCEPTANCE.md отсутствует в рабочей копии.", "ОК");
            }
        }

        private static void RunCommand(string name)
        {
            if (!EditorApplication.ExecuteMenuItem("Island Survival/" + name))
                Debug.LogError("Не удалось открыть команду: " + name);
        }

        [MenuItem("Island Survival/Проверить полноту каталога дизайна")]
        private static void CheckCatalog()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            IslandDesignCatalog.CheckCoverage();
            IslandThemeChecks.CheckTheme();
            int count = 0;
            foreach (string file in Directory.GetFiles(Root, "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(path))
                    throw new InvalidOperationException("Не импортирован ресурс каталога: " + path);
                count++;
            }
            if (count == 0) throw new InvalidOperationException("Графические ресурсы отсутствуют");
            Debug.Log($"Каталог охватывает {IslandDesignCatalog.Entries.Length} семейств поверхностей и {count} PNG. Требуется визуальная приёмка.");
        }
    }
}
