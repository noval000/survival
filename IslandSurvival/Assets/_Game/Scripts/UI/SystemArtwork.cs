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
            if (Event.current.type != EventType.Repaint) return;
            float size = Mathf.Min(rect.height * .74f, rect.width * .15f);
            float pad = rect.height * .12f;
            var icon = new Rect(rect.x + pad, rect.center.y - size / 2f, size, size);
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
    }
}
