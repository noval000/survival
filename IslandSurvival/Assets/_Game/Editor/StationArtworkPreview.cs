using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class StationArtworkPreview : EditorWindow
    {
        private static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };
        private static readonly string[] Glyphs = { "box", "furnace", "forge", "research", "claim", "ore", "fuel",
            "product", "charcoal", "power", "transfer", "save", "upgrade", "locked", "back", "next", "learned" };
        private static readonly ResourceKind[] FurnaceItems =
            { ResourceKind.IronOre, ResourceKind.Wood, ResourceKind.Metal, ResourceKind.Charcoal };
        private static readonly ResourceKind[] ResearchItems =
            { ResourceKind.BuildingHammer, ResourceKind.WoodenStorage, ResourceKind.WoodenSpear };
        private static readonly string[] Branches = { "Строительство", "Хозяйство", "Оружие" };
        private Texture2D[] furnace, research;
        private bool animate = true, blocked;
        private float time;
        private double previous;

        [MenuItem("Island Survival/Предпросмотр станций и контейнеров")]
        private static void Open()
        {
            var window = GetWindow<StationArtworkPreview>("Станции");
            window.minSize = new Vector2(780f, 520f);
            window.Show();
        }

        private void OnEnable()
        {
            furnace = Array.ConvertAll(FurnaceItems, Load);
            research = Array.ConvertAll(ResearchItems, Load);
            previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        private static Texture2D Load(ResourceKind kind) =>
            Resources.Load<Texture2D>("IslandUI/Items/" + ItemCatalog.Get(kind).Id);

        private void OnDisable() => EditorApplication.update -= Tick;

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (animate)
            {
                time = Mathf.Repeat(time + (float)(now - previous) * 2f, 30f);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Станции • Обработка, хранение и исследование", EditorStyles.boldLabel);
            animate = GUILayout.Toggle(animate, "Анимация обработки");
            blocked = GUILayout.Toggle(blocked, "Выходные ячейки заполнены");
            EditorGUI.BeginChangeCheck();
            time = EditorGUILayout.Slider("Прошло, с", time, 0f, 30f);
            if (EditorGUI.EndChangeCheck()) animate = false;

            Rect bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float unit = Mathf.Min(bounds.width / 12f, bounds.height / 6.4f);
            Rect panel = new Rect(bounds.center - new Vector2(12f, 6.4f) * unit / 2f, new Vector2(12f, 6.4f) * unit);
            Rect R(float x, float y, float w, float h) =>
                new Rect(panel.x + x * unit, panel.y + y * unit, w * unit, h * unit);
            IslandArt.DrawStill(panel, ArtSurface.StationPanel);
            for (int i = 0; i < States.Length; i++)
            {
                float x = .15f + i * 2.95f;
                GameplayHud.Label(R(x, .12f, 2.8f, .32f), States[i], unit * .24f, IslandTheme.MutedText);
                StationArtwork.Command(R(x, .48f, 2.8f, .62f), "Запустить печь", "power", (ArtState)i);
            }
            StationArtwork.Heading(R(.15f, 1.25f, 3.9f, .46f), "Печь", "furnace", IslandTheme.Accent);
            for (int i = 0; i < FurnaceItems.Length; i++)
            {
                Rect tile = StationArtwork.FurnaceBay(R(.15f + i % 2 * 1.99f, 1.8f + i / 2 * 1.15f, 1.91f, 1.08f),
                    i, i == 0 ? ArtState.Active : ArtState.Normal);
                IslandArt.DrawStill(tile, ArtSurface.InventorySlot);
                InventoryArtwork.ItemContent(tile, furnace[i], ItemCatalog.Get(FurnaceItems[i]), i < 2 ? 15 : 5, 0);
            }
            StationArtwork.Status(R(.15f, 4.12f, 3.9f, .60f),
                blocked ? "Освободите выходные ячейки" : "Обработка: " + Mathf.CeilToInt(30f - time) + " с",
                blocked ? 1f : time / 30f, blocked, !blocked, time);
            StationArtwork.Command(R(4.2f, 1.25f, 2.65f, .60f), "Открыть ящик", "box", ArtState.Normal);
            StationArtwork.Capacity(R(6.95f, 1.25f, 1.15f, .60f), 12, 30);
            StationArtwork.Command(R(8.25f, 1.25f, 3.55f, .60f), "Кузница рядом", "forge", ArtState.Active);
            for (int i = 0; i < ResearchItems.Length; i++)
                StationArtwork.ResearchCard(R(4.2f + i * 2.55f, 2f, 2.45f, 2.72f), research[i], Branches[i],
                    ItemCatalog.Get(ResearchItems[i]).Name, "", i == 0 ? "Изучено" : i == 1 ? "Можно изучить" : "Недоступно",
                    i == 0, i == 1, i == 0 ? ArtState.Normal : i == 1 ? ArtState.Active : ArtState.Disabled);
            StationArtwork.Command(R(.15f, 4.92f, 3.9f, .64f), "Перенести в контейнер", "transfer", ArtState.Active);
            StationArtwork.Heading(R(4.2f, 4.92f, 3.7f, .64f), "Сердце дома", "claim", IslandTheme.Accent);
            StationArtwork.Status(R(8.05f, 4.92f, 3.75f, .64f), "Прочность 210/250 • Запас 36 ч", .84f, false, false, time);
            StationArtwork.Dial(R(.15f, 5.67f, .60f, .60f), "back", ArtState.Disabled);
            StationArtwork.Dial(R(.95f, 5.67f, .60f, .60f), "next", ArtState.Normal);
            StationArtwork.Command(R(4.2f, 5.67f, 3.7f, .60f), "Изучить рецепт", "research", ArtState.Active);
        }

        [MenuItem("Island Survival/Проверить графику станций")]
        private static void Check()
        {
            foreach (ArtSurface surface in new[] { ArtSurface.StationCard, ArtSurface.StationCommand, ArtSurface.StationDial })
            foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                if (!IslandArt.Sprite(surface, state)) throw new InvalidOperationException("Не импортирована поверхность станции: " + surface + " / " + state);
            foreach (ArtSurface surface in new[] { ArtSurface.StationPanel, ArtSurface.StationTrack, ArtSurface.StationFill, ArtSurface.StationBlockedFill })
                if (!IslandArt.Sprite(surface)) throw new InvalidOperationException("Не импортирована поверхность станции: " + surface);
            foreach (string glyph in Glyphs)
                if (!IslandArt.StationGlyph(glyph)) throw new InvalidOperationException("Не импортирован знак станции: " + glyph);

            PlayerInventory.CheckInventoryPanelLayout();
            var root = new GameObject("Проверка станций");
            root.SetActive(false);
            try { root.AddComponent<PlayerInventory>().CheckResearchUiSafeArea(); }
            finally { DestroyImmediate(root); }

            var motion = new FurnaceProgressMotion();
            object first = new object(), second = new object();
            if (motion.Sample(first, .2f, true, 0f) != .2f ||
                motion.Sample(first, .8f, true, .016f) <= .2f ||
                motion.Sample(first, .1f, true, .032f) != .1f ||
                motion.Sample(second, .6f, true, .048f) != .6f ||
                motion.Sample(second, .6f, false, .064f) != 0f)
                throw new InvalidOperationException("Неверный сброс анимации печи");
            Debug.Log("Графика станций, Safe Area и сброс визуального прогресса проверены.");
        }
    }
}
