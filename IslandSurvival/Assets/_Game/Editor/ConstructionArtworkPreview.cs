using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class ConstructionArtworkPreview : EditorWindow
    {
        private static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };
        private static readonly string[] Pieces = { "Фундамент", "Стена", "Проём", "Дверь", "Крыша" };
        private static readonly string[] Materials = { "Ветки", "Дерево", "Камень", "Металл", "Железобетон" };
        private static readonly string[] Tools = { "rotate", "place", "upgrade", "repair", "demolish", "locked", "unlocked", "key", "pick", "door_open", "door_closed", "access", "blocked", "clock" };
        private int tier = 2;
        private float condition = .68f;
        private float phase = .56f;
        private bool animate = true;
        private double previous;

        [MenuItem("Island Survival/Предпросмотр строительства и замков")]
        private static void Open()
        {
            var window = GetWindow<ConstructionArtworkPreview>("Строительство");
            window.minSize = new Vector2(740f, 480f);
            window.Show();
        }

        private void OnEnable()
        {
            previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        private void OnDisable() => EditorApplication.update -= Tick;

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (animate)
            {
                phase = Mathf.Repeat(phase + (float)(now - previous) * .7f, 1f);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Строительство • Материалы, инструменты и замки", EditorStyles.boldLabel);
            tier = EditorGUILayout.IntSlider("Уровень замка", tier, 1, 3);
            condition = EditorGUILayout.Slider("Прочность", condition, 0f, 1f);
            animate = GUILayout.Toggle(animate, "Движение метки взлома");
            EditorGUI.BeginChangeCheck();
            phase = EditorGUILayout.Slider("Положение метки", phase, 0f, 1f);
            if (EditorGUI.EndChangeCheck()) animate = false;
            Rect bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float unit = Mathf.Min(bounds.width / 12f, bounds.height / 5.9f);
            var panel = new Rect(bounds.center - new Vector2(12f, 5.9f) * unit / 2f, new Vector2(12f, 5.9f) * unit);
            Rect R(float x, float y, float w, float h) => new Rect(panel.x + x * unit, panel.y + y * unit, w * unit, h * unit);
            ConstructionArtwork.Panel(panel);
            for (int i = 0; i < Pieces.Length; i++)
            {
                float x = .15f + i * 2.35f;
                ConstructionArtwork.Card(R(x, .18f, 2.25f, .80f), Pieces[i], "Дерево", ConstructionArtwork.Piece(i),
                    i == 1 ? ArtState.Active : ArtState.Normal);
                ConstructionArtwork.Card(R(x, 1.08f, 2.25f, .80f), Materials[i], "Материал", ConstructionArtwork.Material(i));
            }
            for (int i = 0; i < States.Length; i++)
            {
                float x = .15f + i * 2.95f;
                var state = (ArtState)i;
                GameplayHud.Label(R(x, 2.03f, 2.8f, .32f), States[i], unit * .24f, IslandTheme.MutedText);
                ConstructionArtwork.Command(R(x, 2.40f, 2.8f, .74f), "Установить", "Начальная прочность 50", "tool_place", state);
            }
            ConstructionArtwork.Card(R(.15f, 3.32f, 3.75f, .83f), "Стена • Камень", "Прочность " + Mathf.RoundToInt(condition * 500) + "/500",
                ConstructionArtwork.Material(2), detailColor: condition <= .35f ? ConstructionArtwork.Missing : ConstructionArtwork.Ready, meter: condition, meterWarning: condition <= .35f);
            ConstructionArtwork.Command(R(4.05f, 3.32f, 3.75f, .83f), "Ремонт", "Камень 42/10", "tool_repair", ArtState.Active);
            ConstructionArtwork.Command(R(7.95f, 3.32f, 3.9f, .83f), "Подтвердить снос", "Осталось 2 с", "tool_demolish",
                ArtState.Active, ConstructionArtwork.Missing, .66f, true);
            ConstructionArtwork.Card(R(.15f, 4.35f, 3.75f, .83f), "Замок " + tier + "/3", "Заперт", "tool_locked",
                detailColor: IslandTheme.Accent);
            float width = tier == 1 ? .20f : tier == 2 ? .14f : .10f;
            ConstructionArtwork.Picking(R(4.05f, 4.35f, 3.75f, .83f), .59f, width, phase);
            ConstructionArtwork.Command(R(7.95f, 4.35f, 3.9f, .83f), "Нажать", "Когда метка в зелёной зоне", "tool_pick", ArtState.Active);
        }

        [MenuItem("Island Survival/Проверить графику строительства и замков")]
        private static void Check()
        {
            foreach (ArtSurface surface in new[] { ArtSurface.BuildCard, ArtSurface.BuildCommand, ArtSurface.BuildDial })
            foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                if (!IslandArt.Sprite(surface, state)) throw new InvalidOperationException("Не импортирован спрайт строительства: " + surface + " / " + state);
            foreach (ArtSurface surface in new[] { ArtSurface.BuildPanel, ArtSurface.BuildTrack, ArtSurface.BuildSafeFill, ArtSurface.BuildRiskFill })
                if (!IslandArt.Sprite(surface)) throw new InvalidOperationException("Не импортирована поверхность строительства: " + surface);
            for (int i = 0; i < Pieces.Length; i++)
                if (!IslandArt.BuildGlyph(ConstructionArtwork.Piece(i)) || !IslandArt.BuildGlyph(ConstructionArtwork.Material(i)))
                    throw new InvalidOperationException("Не импортирована иллюстрация строительства");
            foreach (string tool in Tools)
                if (!IslandArt.BuildGlyph("tool_" + tool)) throw new InvalidOperationException("Не импортирован инструмент: " + tool);
            foreach (string name in new[] { "pick_zone", "pick_marker" })
                if (!IslandArt.BuildGlyph(name)) throw new InvalidOperationException("Не импортирован элемент замка: " + name);
            HouseBuilder.CheckMobileBuildActionLayout();
            Rect bar = ConstructionArtwork.PickBar(new Rect(40, 20, 320, 64));
            foreach (float width in new[] { .20f, .14f, .10f })
            foreach (float center in new[] { .15f, .45f, .75f })
            {
                Rect zone = ConstructionArtwork.PickZone(bar, center, width);
                if (Mathf.Abs(zone.width / bar.width - width) > .0001f ||
                    Mathf.Abs((zone.center.x - bar.x) / bar.width - center) > .0001f)
                    throw new InvalidOperationException("Зона взлома не совпадает с исходным интервалом");
                Rect marker = ConstructionArtwork.PickMarker(bar, center);
                if (Mathf.Abs(marker.center.x - zone.center.x) > .001f)
                    throw new InvalidOperationException("Метка взлома смещена");
            }
            var motion = new ConstructionConditionMotion();
            object first = new object(), second = new object();
            if (motion.Sample(first, 1, 1f, 0f) != 1f) throw new InvalidOperationException("Неверная начальная прочность");
            float damaged = motion.Sample(first, 1, .2f, .016f);
            if (damaged <= .2f || damaged >= 1f || motion.Sample(second, 1, .3f, .032f) != .3f ||
                motion.Sample(second, 2, .8f, .048f) != .8f)
                throw new InvalidOperationException("Неверное сглаживание или перенос прочности между целями");
            Debug.Log("Графика строительства, точность шкалы взлома и сброс анимации прочности проверены");
        }
    }
}
