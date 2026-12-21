using System;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class IslandMotionPreview : EditorWindow
    {
        private const float Length = 2.2f;
        private bool playing = true;
        private float time;
        private double previous;

        [MenuItem("Island Survival/Предпросмотр анимаций")]
        private static void Open()
        {
            var window = GetWindow<IslandMotionPreview>("Анимации интерфейса");
            window.minSize = new Vector2(600, 540);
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
            if (playing)
            {
                time = Mathf.Repeat(time + (float)(now - previous), Length);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Анимации дизайн-системы", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(playing ? "Пауза" : "Воспроизвести")) playing = !playing;
            if (GUILayout.Button("С начала")) time = 0f;
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();
            time = EditorGUILayout.Slider("Время, с", time, 0f, Length);
            if (EditorGUI.EndChangeCheck()) playing = false;

            Rect bounds = GUILayoutUtility.GetRect(1f, 430f, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            using var theme = IslandTheme.UsePreviewSkin();
            DrawTimeline(bounds, time);
        }

        private static void DrawTimeline(Rect area, float t)
        {
            GameplayHud.Fill(area, IslandTheme.Surface);
            float gap = 14f;
            float column = (area.width - gap * 4f) / 3f;
            float left = area.x + gap;
            float top = area.y + gap;
            float pressAt = .20f;
            float releaseAt = .45f;
            float press = IslandMotion.Ease((t - pressAt) / IslandMotion.PressDuration) *
                (1f - IslandMotion.Ease((t - releaseAt) / IslandMotion.ReleaseDuration));
            float scale = Mathf.Lerp(1f, IslandMotion.PressScale, press);
            ArtState state = t >= pressAt && t < releaseAt ? ArtState.Pressed : ArtState.Normal;
            GameplayHud.Label(new Rect(left, top, column, 28), "Нажатие и возврат", 15, IslandTheme.TextColor, emphasis: true);
            Rect action = new Rect(left + (column - 102f) * .5f, top + 32f, 102f, 102f);
            IslandArt.DrawRoundStill(IslandMotion.Scale(action, scale), "attack", "Удар", state);
            Rect button = new Rect(left, top + 144f, column, 44f);
            button = IslandMotion.Scale(button, scale);
            IslandArt.DrawStill(button, ArtSurface.Primary, state);
            GameplayHud.Label(button, "Играть", 18, IslandArt.Foreground(ArtSurface.Primary, state), emphasis: true);

            left += column + gap;
            GameplayHud.Label(new Rect(left, top, column, 28), "Выбор и доступность", 15, IslandTheme.TextColor, emphasis: true);
            for (int i = 0; i < 2; i++)
            {
                bool active = (t >= .55f) == (i == 1);
                var tile = new Rect(left + i * (column * .5f), top + 34f, column * .5f - 6f, 70f);
                IslandArt.DrawStill(tile, ArtSurface.Slot, IslandArt.State(true, active));
                IslandArt.DrawIcon(IslandMotion.Scale(tile, .56f), i == 0 ? "hammer" : "bag", IslandTheme.TextColor);
                if (active && i == 1) IslandArt.FeedbackSheen(tile, IslandMotion.Pulse(t - .55f));
            }
            Rect tab = new Rect(left, top + 113f, column, 40f);
            IslandArt.DrawStill(tab, ArtSurface.Tab, t >= .55f ? ArtState.Active : ArtState.Normal);
            GameplayHud.Label(tab, "Инвентарь", 15, IslandTheme.TextColor, emphasis: true);
            Rect disabled = new Rect(left, top + 160f, column, 30f);
            IslandArt.DrawStill(disabled, ArtSurface.Secondary, ArtState.Disabled);
            GameplayHud.Label(disabled, "Недоступно", 14, IslandArt.Foreground(ArtSurface.Secondary, ArtState.Disabled));

            left += column + gap;
            GameplayHud.Label(new Rect(left, top, column, 28), "Экран и переход", 15, IslandTheme.TextColor, emphasis: true);
            float alpha = IslandMotion.Ease(t / IslandMotion.EnterDuration) *
                (1f - IslandMotion.Ease((t - 1.65f) / IslandMotion.ExitDuration));
            var panel = new Rect(left, top + 36f, column, 154);
            using (new IslandMotion.AlphaScope(alpha))
            {
                IslandArt.DrawStill(panel, ArtSurface.Panel);
                GameplayHud.Label(new Rect(left, panel.y + 10, column, 28), "Профиль", 18, IslandTheme.Accent, emphasis: true);
                for (int i = 0; i < 2; i++)
                {
                    Rect row = new Rect(left + 8, panel.y + 46 + i * 44, column - 16, 36);
                    IslandArt.DrawStill(row, ArtSurface.Secondary);
                    GameplayHud.Label(row, i == 0 ? "Войти" : "Назад", 14, IslandTheme.TextColor);
                }
            }

            left = area.x + gap;
            top += 214f;
            GameplayHud.Label(new Rect(left, top, column, 30), "Характеристики и крафт", 15, IslandTheme.TextColor, emphasis: true);
            float progress = IslandMotion.Ease(t / 1.65f);
            IslandArt.Progress(new Rect(left, top + 43f, column, 13f), Mathf.Lerp(.85f, .34f, progress), ArtSurface.Health);
            IslandArt.Progress(new Rect(left, top + 73f, column, 15f), progress, ArtSurface.Amber);
            IslandArt.FeedbackSheen(new Rect(left, top + 73f, column * progress, 15f), .7f);
            GameplayHud.Label(new Rect(left, top + 94f, column, 25f), "Изготовление", 14, IslandTheme.MutedText);
            var field = new Rect(left, top + 132f, column, 38f);
            IslandArt.DrawStill(field, ArtSurface.Field, ArtState.Active);
            GameplayHud.Label(field, "Имя игрока", 14, IslandTheme.TextColor);

            left += column + gap;
            GameplayHud.Label(new Rect(left, top, column, 30), "Получение предмета", 15, IslandTheme.TextColor, emphasis: true);
            float gain = IslandMotion.Ease((t - .75f) / IslandMotion.EnterDuration) *
                (1f - IslandMotion.Ease((t - 1.8f) / .30f));
            var notice = new Rect(left, top + 42, column, 76);
            using (new IslandMotion.AlphaScope(gain))
            {
                IslandArt.DrawStill(notice, ArtSurface.Success);
                IslandArt.FeedbackSheen(notice, IslandMotion.Pulse(t - .75f));
                GameplayHud.Label(notice, "+5  Дерево", 17, IslandTheme.TextColor, emphasis: true);
            }
            var joystick = new Rect(left + (column - 54f) * .5f, top + 123f, 54f, 54f);
            IslandArt.DrawStill(joystick, ArtSurface.JoystickTrack, ArtState.Active);
            IslandArt.DrawStill(new Rect(joystick.center.x - 10 + 7 * progress, joystick.center.y - 10, 20, 20),
                ArtSurface.JoystickKnob, ArtState.Pressed);

            left += column + gap;
            GameplayHud.Label(new Rect(left, top, column, 30), "Ошибка операции", 15, IslandTheme.TextColor, emphasis: true);
            if (t >= .95f)
            {
                notice.x = left;
                IslandArt.DrawStill(notice, ArtSurface.Error);
                IslandArt.FeedbackSheen(notice, IslandMotion.Pulse(t - .95f));
                GameplayHud.WrappedLabel(notice, "Нет свободного места", 15);
            }
            var cooldown = new Rect(left + (column - 54f) * .5f, top + 123f, 54f, 54f);
            IslandArt.DrawRoundStill(cooldown, "attack", "Удар", ArtState.Active);
            IslandArt.Cooldown(cooldown, 1f - progress);
        }

        [MenuItem("Island Survival/Проверить анимации интерфейса")]
        internal static void CheckMotion()
        {
            var tween = new IslandMotion.Tween();
            tween.Reset(1f);
            tween.To(IslandMotion.PressScale, 0f, IslandMotion.PressDuration);
            AssertNear(tween.Value(0f), 1f);
            AssertNear(tween.Value(IslandMotion.PressDuration), IslandMotion.PressScale);
            float middle = tween.Value(.04f);
            tween.To(1f, .04f, IslandMotion.ReleaseDuration);
            AssertNear(tween.Value(.04f), middle);
            AssertNear(tween.Value(.2f), 1f);
            var meter = new IslandMotion.Meter();
            AssertNear(meter.Sample(.5f, 0f), .5f);
            float rising = meter.Sample(.8f, .03f);
            if (rising <= .5f || rising >= .8f) throw new InvalidOperationException("Полоса не сглаживается");
            AssertNear(meter.Sample(.1f, .06f, true), .1f);
            AssertNear(IslandMotion.Pulse(0f), 1f);
            AssertNear(IslandMotion.Pulse(IslandMotion.FeedbackDuration), 0f);
            var rect = new Rect(5, 6, 90, 90);
            Rect scaled = IslandMotion.Scale(rect, IslandMotion.PressScale);
            if (scaled.center != rect.center || scaled.width >= rect.width)
                throw new InvalidOperationException("Граница анимации нажатия нарушена");
            if (!IslandArt.FeedbackSprite())
                throw new InvalidOperationException("Не импортирована текстура подсветки");

            var root = new GameObject("Проверка перехода", typeof(CanvasGroup), typeof(IslandScreenMotion));
            try
            {
                var screen = root.GetComponent<IslandScreenMotion>();
                var group = root.GetComponent<CanvasGroup>();
                screen.Initialize();
                screen.Show(false);
                if (group.blocksRaycasts || group.interactable)
                    throw new InvalidOperationException("Закрываемое окно принимает ввод");
                screen.Show(true);
                if (!group.blocksRaycasts || !group.interactable)
                    throw new InvalidOperationException("Вход в окно блокирует управление");
            }
            finally { DestroyImmediate(root); }
            Debug.Log("Проверка анимаций завершена: кривые, прерывание, индикаторы, подсветка и ввод.");
        }

        private static void AssertNear(float actual, float expected)
        {
            if (Mathf.Abs(actual - expected) > .001f)
                throw new InvalidOperationException("Неверное значение анимации: " + actual);
        }
    }
}
