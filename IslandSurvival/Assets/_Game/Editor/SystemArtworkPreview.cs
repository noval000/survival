using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class SystemArtworkPreview : EditorWindow
    {
        private static readonly string[] States = { "Обычное", "Нажатое", "Активное", "Недоступное" };
        private static readonly string[] Notices = { "Локальный прогресс будет сохранён.", "Подключение…",
            "Предметы получены", "Нет соединения", "Ошибка сохранения" };
        private static readonly string[] Glyphs = { "pause", "play", "audio", "camera", "scale", "joystick",
            "gyro", "reset", "graphics", "fps", "save", "exit", "back", "retry", "info", "waiting", "success", "offline", "error" };
        private bool animate = true;
        private float fraction = .68f;

        [MenuItem("Island Survival/Предпросмотр паузы и уведомлений")]
        private static void Open()
        {
            var window = GetWindow<SystemArtworkPreview>("Пауза и уведомления");
            window.minSize = new Vector2(740f, 520f);
            window.Show();
        }

        private void OnEnable() => EditorApplication.update += Tick;
        private void OnDisable() => EditorApplication.update -= Tick;

        private void Tick()
        {
            if (!animate) return;
            fraction = Mathf.PingPong((float)EditorApplication.timeSinceStartup * .24f, 1f);
            Repaint();
        }

        private void OnGUI()
        {
            animate = EditorGUILayout.Toggle("Анимация регулятора и загрузки", animate);
            EditorGUI.BeginChangeCheck();
            fraction = EditorGUILayout.Slider("Прогресс", fraction, 0f, 1f);
            if (EditorGUI.EndChangeCheck()) animate = false;

            var bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.width <= 0f || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float unit = Mathf.Min(bounds.width / 12f, bounds.height / 7f);
            var panel = new Rect(bounds.center - new Vector2(12f, 7f) * unit / 2f, new Vector2(12f, 7f) * unit);
            Rect R(float x, float y, float w, float h) =>
                new Rect(panel.x + x * unit, panel.y + y * unit, w * unit, h * unit);
            IslandArt.DrawStill(panel, ArtSurface.SystemPanel);
            for (int i = 0; i < States.Length; i++)
            {
                float x = .16f + i * 2.95f;
                GameplayHud.Label(R(x, .12f, 2.82f, .32f), States[i], unit * .24f, IslandTheme.MutedText);
                SystemArtwork.Command(R(x, .48f, 2.82f, .65f), "Сохранить", "save", (ArtState)i);
                IslandArt.DrawStill(R(x + 1.08f, 1.18f, .66f, .66f), ArtSurface.SystemDial, (ArtState)i);
            }
            SystemArtwork.Heading(R(.16f, 2f, 5.65f, .55f), "Громкость", "audio", $"{Mathf.RoundToInt(fraction * 100f)}%");
            SystemArtwork.Slider(R(.28f, 2.6f, 5.4f, .55f), fraction, .43f * unit, ArtState.Active);
            SystemArtwork.Heading(R(.16f, 3.2f, 5.65f, .45f), "Качество графики", "graphics");
            for (int i = 0; i < 3; i++)
                SystemArtwork.Command(R(.16f + i * 1.91f, 3.71f, 1.83f, .62f),
                    i == 0 ? "Низкое" : i == 1 ? "Среднее" : "Высокое", null, i == 1 ? ArtState.Active : ArtState.Normal);
            SystemArtwork.Heading(R(.16f, 4.52f, 5.65f, .48f), "Выход в главное меню", "exit");
            SystemArtwork.Notice(R(.16f, 5.04f, 5.65f, .75f), Notices[0], NoticeTone.Info, unit * .24f);
            SystemArtwork.Command(R(.16f, 5.94f, 2.76f, .65f), "Назад", "back", ArtState.Normal);
            SystemArtwork.Command(R(3.05f, 5.94f, 2.76f, .65f), "Подтвердить выход", "exit", ArtState.Active);

            for (int i = 0; i < Notices.Length; i++)
                SystemArtwork.Notice(R(6.05f, 1.95f + i * .65f, 5.78f, .56f), Notices[i],
                    (NoticeTone)i, unit * .23f, i == 4 && animate ? 1f - fraction : 0f);
            var compass = SystemArtwork.Compass;
            if (compass) GUI.DrawTexture(R(6.24f, 5.35f, 1.40f, 1.40f), compass.texture, ScaleMode.ScaleToFit, true);
            GameplayHud.Label(R(7.73f, 5.46f, 3.89f, .56f), $"Загрузка острова… {Mathf.RoundToInt(fraction * 100f)}%",
                unit * .25f, IslandTheme.TextColor, emphasis: true);
            SystemArtwork.Progress(R(7.73f, 6.12f, 3.89f, .25f), fraction);
        }

        [MenuItem("Island Survival/Проверить системный интерфейс")]
        private static void Check()
        {
            foreach (var surface in new[] { ArtSurface.SystemCommand, ArtSurface.SystemDial })
            foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                if (!IslandArt.Sprite(surface, state))
                    throw new InvalidOperationException("Не импортировано состояние системного интерфейса: " + surface + " / " + state);
            foreach (var surface in new[] { ArtSurface.SystemPanel, ArtSurface.SystemTrack, ArtSurface.SystemFill })
                if (!IslandArt.Sprite(surface)) throw new InvalidOperationException("Не импортирована поверхность: " + surface);
            foreach (var glyph in Glyphs)
                if (!IslandArt.SystemGlyph(glyph)) throw new InvalidOperationException("Не импортирован знак: " + glyph);
            foreach (NoticeTone tone in Enum.GetValues(typeof(NoticeTone)))
                if (!IslandArt.Sprite(SystemArtwork.NoticeSurface(tone)) || !SystemArtwork.NoticeIcon(tone))
                    throw new InvalidOperationException("Не импортировано уведомление: " + tone);
            if (!SystemArtwork.Compass) throw new InvalidOperationException("Не импортирован компас загрузки");
            GamePause.CheckSystemLayout();
            GamePause.CheckGraphicsSettings();
            MainMenu.CheckResponsiveLayout();
            Debug.Log("Проверены ресурсы, состояния и геометрия системного интерфейса.");
        }
    }
}
