using UnityEngine;

namespace IslandSurvival.UI
{
    // The HUD draws over the game using the existing interaction rectangles.
    // Shared sprite caching, typography and tween timing live in the design system.
    internal static class HudArtwork
    {
        internal static bool PointerPressed(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return false;
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer == null || !pointer.press.isPressed) return false;
            Vector2 point = pointer.position.ReadValue();
            return rect.Contains(new Vector2(point.x, Screen.height - point.y));
        }

        internal static void Navigation(Rect rect, string icon, string title, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            rect = IslandMotion.Animate(rect, ArtSurface.HudNav, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.HudNav, state);
            if (rect.width < rect.height * 1.6f)
            {
                float side = Mathf.Min(rect.width, rect.height) * .64f;
                IslandArt.DrawIcon(new Rect(rect.center - Vector2.one * side * .5f, Vector2.one * side), icon,
                    state == ArtState.Active ? IslandTheme.Accent : IslandTheme.TextColor);
                IslandArt.FeedbackSheen(rect, flash);
                return;
            }
            float size = Mathf.Min(rect.height * .54f, rect.width * .19f);
            float pad = rect.height * .13f;
            Color color = IslandArt.Foreground(ArtSurface.HudNav, state);
            IslandArt.DrawIcon(new Rect(rect.x + pad, rect.center.y - size * .5f, size, size), icon, color);
            GameplayHud.Label(new Rect(rect.x + size + pad * 1.5f, rect.y,
                rect.width - size - pad * 2.2f, rect.height), title, rect.height * .39f, color, emphasis: true);
            IslandArt.FeedbackSheen(rect, flash);
        }

        internal static Rect Action(Rect rect, string icon, string title, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return rect;
            rect = IslandMotion.Animate(rect, ArtSurface.HudAction, state, out float flash);
            DrawActionStill(rect, icon, title, state);
            IslandArt.FeedbackSheen(rect, flash);
            return rect;
        }

        internal static void DrawActionStill(Rect rect, string icon, string title, ArtState state)
        {
            IslandArt.DrawStill(rect, ArtSurface.HudAction, state);
            Color color = IslandArt.Foreground(ArtSurface.HudAction, state);
            float size = rect.height * .47f;
            IslandArt.DrawHudIcon(new Rect(rect.center.x - size * .5f, rect.y + rect.height * .16f, size, size), icon, color);
            GameplayHud.Label(new Rect(rect.x + rect.width * .10f, rect.y + rect.height * .62f,
                rect.width * .80f, rect.height * .22f), title, rect.height * .19f, color, emphasis: true);
        }

        internal static void Joystick(Rect track, Rect knob, ArtState trackState, ArtState knobState)
        {
            IslandArt.DrawStill(track, ArtSurface.HudStickTrack, trackState);
            IslandArt.DrawStill(knob, ArtSurface.HudStickKnob, knobState);
        }

        internal static Rect Slot(Rect rect, ArtState state)
        {
            rect = IslandMotion.Animate(rect, ArtSurface.HudSlot, state, out float flash);
            IslandArt.DrawStill(rect, ArtSurface.HudSlot, state);
            IslandArt.FeedbackSheen(rect, flash);
            return rect;
        }

        internal static Color VitalColor(ArtSurface fill)
        {
            switch (fill)
            {
                case ArtSurface.HudHealth: return new Color32(234, 170, 148, 255);
                case ArtSurface.HudHunger: return new Color32(235, 193, 131, 255);
                case ArtSurface.HudThirst: return new Color32(166, 211, 221, 255);
                default: return new Color32(196, 217, 157, 255);
            }
        }

        internal static Rect VitalRow(Rect panel, float gap, int index, bool compact)
        {
            float pad = compact ? panel.height * .10f : Mathf.Max(gap * .95f, panel.height * .065f);
            float width = panel.width - pad * 2f;
            if (compact)
                return new Rect(panel.x + pad + width * index / 4f, panel.y + pad * .25f, width / 4f, panel.height - pad * .5f);
            float height = (panel.height - pad * 2f) / 7f;
            return new Rect(panel.x + pad, panel.y + pad + height * index, width, height);
        }

        internal static void Metric(Rect rect, string title, float value, float displayed, ArtSurface fill, string icon, bool compact)
        {
            Color color = VitalColor(fill);
            float fraction = Mathf.Clamp01(value / 100f);
            Rect track, number;
            if (compact)
            {
                float size = Mathf.Min(rect.height * .67f, rect.width * .22f);
                var line = new Rect(rect.x, rect.y, rect.width, rect.height * .73f);
                IslandArt.DrawHudIcon(new Rect(line.x, line.center.y - size * .5f, size, size), icon, color);
                GameplayHud.Label(new Rect(line.x + size, line.y, line.width * .70f - size, line.height),
                    title, rect.height * .50f, IslandTheme.TextColor, TextAnchor.MiddleLeft);
                number = new Rect(line.x + line.width * .70f, line.y, line.width * .30f, line.height);
                track = new Rect(rect.x + 2f, rect.y + rect.height * .76f, Mathf.Max(0f, rect.width - 4f), rect.height * .17f);
            }
            else
            {
                float size = rect.height * .81f;
                IslandArt.DrawHudIcon(new Rect(rect.x, rect.center.y - size * .5f, size, size), icon, color);
                GameplayHud.Label(new Rect(rect.x + size + rect.height * .12f, rect.y, rect.width * .48f - size - rect.height * .12f, rect.height),
                    title, rect.height * .57f, IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
                track = new Rect(rect.x + rect.width * .49f, rect.y + rect.height * .35f, rect.width * .35f, rect.height * .30f);
                number = new Rect(rect.x + rect.width * .86f, rect.y, rect.width * .13f, rect.height);
            }
            GameplayHud.Label(number, Mathf.CeilToInt(value).ToString(), rect.height * .63f,
                fraction <= .25f ? IslandTheme.Accent : color, TextAnchor.MiddleRight, true);
            Rect filled = Progress(track, displayed, fill);
            // Low values get a restrained pulse on the remaining portion of the bar.
            if (fraction <= .25f && displayed > 0f)
                IslandArt.FeedbackSheen(filled, .25f + .20f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        internal static Rect Progress(Rect rect, float fraction, ArtSurface fill)
        {
            IslandArt.DrawStill(rect, ArtSurface.HudTrack);
            rect.width *= Mathf.Clamp01(fraction);
            IslandArt.DrawStill(rect, fill);
            return rect;
        }

        internal static void ContextAction(Rect rect, string icon, string title, bool enabled = true, bool active = false) =>
            Navigation(rect, icon, title, IslandArt.State(enabled, active, PointerPressed(rect)));

        internal static void Reticle(Rect rect, bool target) =>
            IslandArt.DrawHudIcon(rect, "reticle", target ? IslandTheme.Accent : IslandTheme.TextColor);

        internal static void TargetHint(Rect rect, string title, string detail)
        {
            IslandArt.DrawStill(rect, ArtSurface.HudHint);
            float size = rect.height * .65f;
            IslandArt.DrawHudIcon(new Rect(rect.x + rect.height * .16f, rect.center.y - size * .5f, size, size), "attack", IslandTheme.Accent);
            var text = new Rect(rect.x + rect.height * .9f, rect.y, rect.width - rect.height, rect.height * .54f);
            GameplayHud.Label(text, title, rect.height * .39f, IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
            text.y += text.height;
            text.height = rect.height * .46f;
            GameplayHud.Label(text, detail, rect.height * .32f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
        }
    }
}
