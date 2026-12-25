using UnityEngine;

namespace IslandSurvival.UI
{
    internal static class SystemArtwork
    {
        private static readonly string[] ToneGlyphs = { "info", "waiting", "success", "offline", "error" };
        private static readonly Color[] ToneColors = {
            new Color32(199, 221, 208, 255), new Color32(243, 202, 160, 255),
            new Color32(203, 227, 179, 255), new Color32(240, 208, 167, 255), new Color32(244, 182, 163, 255)
        };

        internal static ArtSurface NoticeSurface(NoticeTone tone) => (ArtSurface)((int)ArtSurface.SystemInfo + (int)tone);
        internal static Sprite NoticeIcon(NoticeTone tone) => IslandArt.SystemGlyph(ToneGlyphs[(int)tone]);
        internal static Color NoticeColor(NoticeTone tone) => ToneColors[(int)tone];

        internal static ArtState State(Rect rect, bool active = false)
        {
            bool over = rect.Contains(Event.current.mousePosition);
            var pointer = UnityEngine.InputSystem.Pointer.current;
            bool pressed = over && (GUIUtility.hotControl != 0 || pointer != null && pointer.press.isPressed);
            return IslandArt.State(GUI.enabled, active || over, pressed);
        }

        internal static bool Button(Rect rect, string title, string glyph, bool active = false,
            IslandUiAudio.Sound clickSound = IslandUiAudio.Sound.Click)
        {
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (clicked) IslandUiAudio.Play(clickSound);
            Command(rect, title, glyph, State(rect, active));
            return clicked;
        }

        internal static void Command(Rect rect, string title, string glyph, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect visual = IslandMotion.Animate(rect, ArtSurface.SystemCommand, state, out float flash);
            IslandArt.DrawStill(visual, ArtSurface.SystemCommand, state);
            Color color = IslandArt.Foreground(ArtSurface.SystemCommand, state);
            Rect text = visual;
            if (glyph != null)
            {
                float diameter = Mathf.Min(visual.height * .84f, visual.width * .22f);
                float pad = visual.height * .08f;
                var circle = new Rect(visual.x + pad, visual.center.y - diameter * .5f, diameter, diameter);
                IslandArt.DrawStill(circle, ArtSurface.SystemDial, state);
                IslandArt.DrawSystemIcon(IslandMotion.Scale(circle, .53f), glyph, color);
                text = Rect.MinMaxRect(circle.xMax + pad, visual.y, visual.xMax - pad, visual.yMax);
            }
            GameplayHud.Label(text, title, visual.height * .39f, color, emphasis: true);
            IslandArt.FeedbackSheen(visual, flash);
        }

        internal static void Heading(Rect rect, string title, string glyph, string readout = null)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            // R30: the system heading carries the same amber accent tick as the
            // gameplay GameplayHud.Heading, so every window/panel title shares
            // one hierarchy instead of the former accent-icon-only look.
            float tick = Mathf.Max(2f, rect.height * .16f);
            GameplayHud.Fill(new Rect(rect.x, rect.y + rect.height * .12f, tick, rect.height * .76f), IslandTheme.Accent);
            float size = Mathf.Min(rect.height * .74f, rect.width * .15f);
            float pad = rect.height * .12f;
            var icon = new Rect(rect.x + tick + pad, rect.center.y - size / 2f, size, size);
            IslandArt.DrawSystemIcon(icon, glyph, IslandTheme.Accent);
            Rect text = Rect.MinMaxRect(icon.xMax + pad, rect.y, rect.xMax - pad, rect.yMax);
            if (readout != null)
            {
                float width = text.width * .25f;
                GameplayHud.Label(new Rect(text.xMax - width, text.y, width, text.height), readout,
                    rect.height * .48f, IslandTheme.Accent, TextAnchor.MiddleRight, true);
                text.width -= width;
            }
            GameplayHud.Label(text, title, rect.height * .47f, IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
        }

        // R30: the divider under a system window header, shared by the runtime
        // window and its Editor audit so the two can never drift apart.
        internal static Rect WindowDivider(Rect panel, Rect header)
        {
            float inset = panel.width * .03f;
            return new Rect(panel.x + inset, header.yMax + header.height * .08f,
                panel.width - inset * 2f, Mathf.Max(1f, header.height * .12f));
        }

        // R30: the unified system window — a SystemPanel surface, the shared
        // system heading (amber tick + authored system glyph + bold title +
        // muted readout) and a thin accent divider. The pause panel, its exit
        // confirmation and the connection-failure dialog compose through this,
        // so every system window shares one hierarchy with the gameplay cards.
        internal static void Window(Rect panel, Rect header, string title, string glyph, string readout = null)
        {
            if (Event.current.type != EventType.Repaint || panel.width <= 0f || panel.height <= 0f) return;
            IslandArt.DrawStill(panel, ArtSurface.SystemPanel);
            Heading(header, title, glyph, readout);
            GameplayHud.Divider(WindowDivider(panel, header), IslandTheme.WithAlpha(IslandTheme.Accent, .34f));
        }

        // The slider itself owns input. Its art uses the same thumb width and travel.
        internal static void Slider(Rect rect, float fraction, float diameter, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            float travel = Mathf.Max(0f, rect.width - diameter);
            float center = rect.x + diameter / 2f + travel * Mathf.Clamp01(fraction);
            float thickness = Mathf.Clamp(rect.height * .084f, 2f, 5f);
            Rect track = new Rect(rect.x + diameter * .5f, rect.center.y - thickness * .5f, travel, thickness);
            GUI.DrawTexture(track, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1f,1f,1f,.19f), 0, thickness);
            track.width = center - track.x;
            if (track.width > 0) GUI.DrawTexture(track, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, IslandTheme.Accent, 0, thickness);
            float radius = diameter * .27f;
            GUI.DrawTexture(new Rect(center-radius, rect.center.y-radius, radius*2, radius*2),
                Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, IslandTheme.TextColor, 0, radius);
        }

        internal static void Progress(Rect rect, float fraction)
        {
            IslandArt.DrawStill(rect, ArtSurface.SystemTrack);
            Rect fill = rect;
            fill.width *= Mathf.Clamp01(fraction);
            IslandArt.DrawStill(fill, ArtSurface.SystemFill);
        }

        internal static void Notice(Rect rect, string message, NoticeTone tone, float fontSize, float pulse = 0f)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            IslandArt.DrawStill(rect, NoticeSurface(tone));
            float size = Mathf.Min(rect.height * .68f, rect.width * .15f);
            float pad = Mathf.Min(rect.height * .14f, rect.width * .035f);
            var icon = new Rect(rect.x + pad, rect.center.y - size * .5f, size, size);
            DrawNoticeIcon(icon, tone);
            GameplayHud.WrappedLabel(Rect.MinMaxRect(icon.xMax + pad, rect.y + pad * .4f,
                rect.xMax - pad, rect.yMax - pad * .4f), message, fontSize);
            IslandArt.FeedbackSheen(rect, pulse);
        }

        internal static void DrawNoticeIcon(Rect rect, NoticeTone tone)
        {
            if (Event.current.type != EventType.Repaint) return;
            Matrix4x4 matrix = GUI.matrix;
            try
            {
                if (tone == NoticeTone.Waiting)
                    GUIUtility.RotateAroundPivot(Mathf.Repeat(Time.unscaledTime * 180f, 360f), rect.center);
                IslandArt.DrawSystemIcon(rect, ToneGlyphs[(int)tone], NoticeColor(tone));
            }
            finally { GUI.matrix = matrix; }
        }

        private static Sprite compass;
        private static bool compassLoaded;
        internal static Sprite Compass
        {
            get
            {
                if (!compassLoaded)
                {
                    compassLoaded = true;
                    compass = Resources.Load<Sprite>("IslandUI/SystemUI/compass");
                }
                return compass;
            }
        }

#if UNITY_EDITOR
        // R30: the unified system windows and notices share one deterministic
        // contract — every notice tone resolves to the single SystemUI notice
        // surface/icon family, the system glyphs the windows compose with are
        // authored, and the window divider stays inside the panel below the
        // header on representative system-panel sizes. The actual visual feel
        // still needs Play Mode on the Mac and on devices.
        internal static void CheckSystemWindowContract()
        {
            foreach (NoticeTone tone in System.Enum.GetValues(typeof(NoticeTone)))
                if (!IslandArt.Sprite(NoticeSurface(tone)) || !NoticeIcon(tone))
                    throw new System.InvalidOperationException("Не импортировано системное уведомление: " + tone);

            foreach (string glyph in new[] { "pause", "play", "exit", "back", "save", "success", "error", "retry" })
                if (!IslandArt.SystemGlyph(glyph))
                    throw new System.InvalidOperationException("Не импортирован системный знак: " + glyph);

            foreach (var pair in new (Rect panel, Rect header)[]
            {
                (new Rect(0f, 0f, 320f, 480f), new Rect(8f, 8f, 304f, 48f)),
                (new Rect(0f, 0f, 480f, 240f), new Rect(12f, 12f, 456f, 44f)),
                (new Rect(0f, 0f, 844f, 366f), new Rect(20f, 20f, 804f, 70f)),
                (new Rect(0f, 0f, 2300f, 1060f), new Rect(40f, 40f, 2220f, 90f))
            })
            {
                Rect divider = WindowDivider(pair.panel, pair.header);
                if (divider.width <= 0f || divider.height <= 0f ||
                    divider.xMin < pair.panel.xMin - .01f || divider.yMin < pair.panel.yMin - .01f ||
                    divider.xMax > pair.panel.xMax + .01f || divider.yMax > pair.panel.yMax + .01f ||
                    divider.yMin < pair.header.yMax)
                    throw new System.InvalidOperationException("Делитель системного окна выходит за панель или пересекает заголовок");
            }
        }
#endif
    }
}
