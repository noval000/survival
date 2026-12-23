using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class CraftArtworkPreview : EditorWindow
    {
        private static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };
        private Texture2D axe, pickaxe, wood, stone, metal;
        private bool animate = true;
        private bool blocked;
        private float time;
        private double previous;

        [MenuItem("Island Survival/Предпросмотр крафта")]
        private static void Open()
        {
            var window = GetWindow<CraftArtworkPreview>("Крафт");
            window.minSize = new Vector2(740f, 470f);
            window.Show();
        }

        private void OnEnable()
        {
            axe = Load(ResourceKind.StoneAxe);
            pickaxe = Load(ResourceKind.StonePickaxe);
            wood = Load(ResourceKind.Wood);
            stone = Load(ResourceKind.Stone);
            metal = Load(ResourceKind.Metal);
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
                time = Mathf.Repeat(time + (float)(now - previous), 10f);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Крафт • Карточки, материалы и изготовление", EditorStyles.boldLabel);
            animate = GUILayout.Toggle(animate, "Анимация изготовления");
            blocked = GUILayout.Toggle(blocked, "Готовый предмет не помещается");
            EditorGUI.BeginChangeCheck();
            time = EditorGUILayout.Slider("Прошло, с", time, 0f, 10f);
            if (EditorGUI.EndChangeCheck()) animate = false;
            Rect bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float unit = Mathf.Min(bounds.width / 12f, bounds.height / 5.7f);
            var panel = new Rect(bounds.center - new Vector2(12f, 5.7f) * unit / 2f, new Vector2(12f, 5.7f) * unit);
            Rect R(float x, float y, float w, float h) =>
                new Rect(panel.x + x * unit, panel.y + y * unit, w * unit, h * unit);
            IslandArt.DrawStill(panel, ArtSurface.CraftPanel);
            for (int i = 0; i < States.Length; i++)
            {
                ArtState state = (ArtState)i;
                float x = .18f + i * 2.92f;
                bool available = state != ArtState.Disabled;
                GameplayHud.Label(R(x, .12f, 2.78f, .32f), States[i], unit * .24f, IslandTheme.MutedText, emphasis: true);
                CraftArtwork.Recipe(R(x, .51f, 2.78f, .95f), pickaxe, "Кирка",
                    available ? "Доступно" : "Не изучено", available ? "ready" : "blueprint",
                    available ? CraftArtwork.Ready : CraftArtwork.Missing, state);
                CraftArtwork.Command(R(x, 1.56f, 2.08f, .54f), "В очередь ×2", state, "hammer");
                CraftArtwork.Quantity(R(x + 2.17f, 1.56f, .56f, .54f), "plus", state);
            }
            CraftArtwork.Picture(R(.2f, 2.34f, 1.2f, 1.2f), pickaxe);
            CraftArtwork.Requirement(R(1.59f, 2.44f, 3.25f, .92f), wood, "Дерево", 85, 40);
            CraftArtwork.Requirement(R(5.04f, 2.44f, 3.25f, .92f), stone, "Камень", 45, 60);
            CraftArtwork.Requirement(R(8.49f, 2.44f, 3.25f, .92f), metal, "Металл", 12, 0);
            float progress = blocked ? 1f : time / 10f;
            CraftArtwork.Job(R(.2f, 3.78f, 3.25f, 1.45f), axe, "Топор",
                blocked ? "Нет места" : Mathf.CeilToInt(10f - time) + " с",
                progress, true, blocked, ArtState.Normal, time);
            CraftArtwork.Job(R(3.64f, 3.78f, 3.25f, 1.45f), pickaxe, "Кирка", "Ожидает", 0f,
                false, false, ArtState.Active, time);
            CraftArtwork.Empty(R(7.08f, 3.78f, 2.19f, 1.45f), "Свободно");
            CraftArtwork.Command(R(9.46f, 3.78f, 2.28f, 1.45f), "Отменить", ArtState.Active, "close");
        }

        [MenuItem("Island Survival/Проверить графику крафта")]
        private static void Check()
        {
            foreach (ArtSurface surface in new[] { ArtSurface.CraftCard, ArtSurface.CraftCommand, ArtSurface.CraftDial })
            foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                if (!IslandArt.Sprite(surface, state))
                    throw new InvalidOperationException("Не импортирована поверхность крафта: " + surface + " / " + state);
            foreach (ArtSurface surface in new[] { ArtSurface.CraftPanel, ArtSurface.CraftPicture,
                ArtSurface.CraftEnough, ArtSurface.CraftMissing, ArtSurface.CraftUnused, ArtSurface.CraftEmpty,
                ArtSurface.CraftTrack, ArtSurface.CraftFill, ArtSurface.CraftBlockedFill })
                if (!IslandArt.Sprite(surface))
                    throw new InvalidOperationException("Не импортирована поверхность крафта: " + surface);
            foreach (string glyph in new[] { "work", "waiting", "ready", "shortage", "blueprint" })
                if (!IslandArt.CraftGlyph(glyph))
                    throw new InvalidOperationException("Не импортирован знак крафта: " + glyph);

            var first = RecipeCatalog.Get(ResourceKind.StoneAxe);
            var second = RecipeCatalog.Get(ResourceKind.StonePickaxe);
            var motion = new CraftProgressMotion();
            if (motion.Sample(first, 0f, 0f) != 0f)
                throw new InvalidOperationException("Неверное начало изготовления");
            float rising = motion.Sample(first, .5f, .016f);
            if (rising <= 0f || rising >= .5f)
                throw new InvalidOperationException("Прогресс должен плавно догонять таймер");
            if (motion.Sample(first, 1f, .032f) != 1f ||
                motion.Sample(first, .1f, .048f) != .1f ||
                motion.Sample(second, .2f, .064f) != .2f ||
                motion.Sample(null, 0f, .080f) != 0f)
                throw new InvalidOperationException("Перенос прогресса между заданиями");
            Debug.Log("Графические ресурсы и сброс анимации крафта проверены");
        }
    }
}
