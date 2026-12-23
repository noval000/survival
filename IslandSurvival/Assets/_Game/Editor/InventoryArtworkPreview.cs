using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class InventoryArtworkPreview : EditorWindow
    {
        private static readonly string[] Names =
            { "Голова", "Лицо", "Тело", "Руки", "Ноги", "Ступни", "Рюкзак", "Аксессуар" };
        private static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };
        private Texture2D axe, wood;
        private bool animate = true;
        private float time;
        private double previous;

        [MenuItem("Island Survival/Предпросмотр инвентаря")]
        private static void Open()
        {
            var window = GetWindow<InventoryArtworkPreview>("Инвентарь");
            window.minSize = new Vector2(680f, 450f);
            window.Show();
        }

        private void OnEnable()
        {
            axe = Resources.Load<Texture2D>("IslandUI/Items/stone_axe");
            wood = Resources.Load<Texture2D>("IslandUI/Items/wood");
            previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        private void OnDisable() => EditorApplication.update -= Tick;

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (animate)
            {
                time = Mathf.Repeat(time + (float)(now - previous), 2f);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Инвентарь • Предпросмотр графики", EditorStyles.boldLabel);
            animate = GUILayout.Toggle(animate, "Анимация переноса");
            EditorGUI.BeginChangeCheck();
            time = EditorGUILayout.Slider("Время, с", time, 0f, 2f);
            if (EditorGUI.EndChangeCheck()) animate = false;
            Rect bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float unit = Mathf.Min(bounds.width / 8.6f, bounds.height / 5.2f);
            var panel = new Rect(bounds.center - new Vector2(8.6f, 5.2f) * unit * .5f,
                new Vector2(8.6f, 5.2f) * unit);
            Rect R(float x, float y, float w, float h) =>
                new Rect(panel.x + x * unit, panel.y + y * unit, w * unit, h * unit);
            IslandArt.DrawStill(panel, ArtSurface.InventoryPanel);
            for (int i = 0; i < States.Length; i++)
            {
                ArtState state = (ArtState)i;
                float x = .2f + i * 2.08f;
                GameplayHud.Label(R(x, .12f, 1.94f, .34f), States[i], unit * .23f, IslandTheme.TextColor, emphasis: true);
                Rect tile = R(x + .47f, .53f, 1f, 1f);
                if (state == ArtState.Pressed) tile = IslandMotion.Scale(tile, IslandMotion.PressScale);
                IslandArt.DrawStill(tile, ArtSurface.InventorySlot, state);
                InventoryArtwork.ItemContent(tile, axe, ItemCatalog.Get(ResourceKind.StoneAxe), 1, 14);
                InventoryArtwork.Action(R(x, 1.62f, 1.94f, .55f), "split", "Разделить", state);
            }
            for (int i = 0; i < Names.Length; i++)
                InventoryArtwork.Equipment(R(.16f + i * 1.04f, 2.35f, 1.01f, 1f), i, Names[i], ArtState.Disabled);

            Rect source = R(.38f, 3.75f, 1.05f, 1.05f);
            Rect destination = R(2.85f, 3.75f, 1.05f, 1.05f);
            Rect blocked = R(4.12f, 3.75f, 1.05f, 1.05f);
            IslandArt.DrawStill(source, ArtSurface.InventorySlot, ArtState.Active);
            using (new IslandMotion.AlphaScope(.45f))
                InventoryArtwork.ItemContent(source, wood, ItemCatalog.Get(ResourceKind.Wood), 320, 0);
            IslandArt.DrawStill(destination, ArtSurface.InventorySlot);
            InventoryArtwork.Empty(destination);
            InventoryArtwork.Destination(destination, true);
            IslandArt.DrawStill(blocked, ArtSurface.InventorySlot, ArtState.Disabled);
            InventoryArtwork.Empty(blocked);
            InventoryArtwork.Destination(blocked, false);
            Rect lifted = source;
            lifted.center = Vector2.Lerp(source.center, destination.center, IslandMotion.Ease(time / 1.6f)) - Vector2.up * unit * .38f;
            lifted = IslandMotion.Scale(lifted, Mathf.Lerp(.86f, 1.12f, IslandMotion.Ease(time / .15f)));
            IslandArt.DrawStill(lifted, ArtSurface.InventoryLift);
            InventoryArtwork.ItemContent(lifted, wood, ItemCatalog.Get(ResourceKind.Wood), 320, 0);
            InventoryArtwork.DetailPicture(R(5.5f, 3.62f, 2.85f, 1.27f), wood, "Дерево");
            GameplayHud.Label(R(.24f, 4.86f, 5.2f, .24f), "Источник  •  Перенос  •  Назначение", unit * .18f,
                IslandTheme.MutedText);
        }

        [MenuItem("Island Survival/Проверить графику инвентаря")]
        private static void Check()
        {
            foreach (ArtSurface surface in new[] { ArtSurface.InventorySlot, ArtSurface.InventoryEquipment, ArtSurface.InventoryAction })
            foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                if (!IslandArt.Sprite(surface, state))
                    throw new InvalidOperationException("Не импортирована поверхность инвентаря: " + surface + " / " + state);
            foreach (ArtSurface surface in new[] { ArtSurface.InventoryPanel, ArtSurface.InventoryDetail, ArtSurface.InventoryBadge,
                ArtSurface.InventoryLift, ArtSurface.InventoryTarget, ArtSurface.InventoryBlocked })
                if (!IslandArt.Sprite(surface))
                    throw new InvalidOperationException("Не импортирована поверхность инвентаря: " + surface);
            foreach (string glyph in InventoryArtwork.EquipmentGlyphs)
                if (!IslandArt.InventoryGlyph(glyph))
                    throw new InvalidOperationException("Не импортирован знак экипировки: " + glyph);
            if (!IslandArt.InventoryGlyph("empty") || !IslandArt.InventoryGlyph("inspect"))
                throw new InvalidOperationException("Не импортирован знак ячейки");
            PlayerInventory.CheckInventoryPanelLayout();
            Debug.Log("Графика и геометрия инвентаря проверены");
        }
    }
}
