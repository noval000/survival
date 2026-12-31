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
            if (UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.enabled)
            {
                foreach (var touch in UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches)
                {
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                        touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) continue;
                    Vector2 held = touch.screenPosition;
                    if (rect.Contains(new Vector2(held.x, Screen.height - held.y))) return true;
                }
            }
            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer == null || !pointer.press.isPressed) return false;
            Vector2 point = pointer.position.ReadValue();
            return rect.Contains(new Vector2(point.x, Screen.height - point.y));
        }

        internal static void Navigation(Rect rect, string icon, string title, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return;
            rect = IslandMotion.Animate(rect, ArtSurface.HudNav, state, out float flash);
            // Leave the touch area generous and inset only the visible tile.
            float inset = rect.height * .055f;
            rect = Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
            bool square = rect.width < rect.height * 1.6f;
            IslandArt.DrawStill(rect, ArtSurface.HudNav, state);
            if (square)
            {
                float side = Mathf.Min(rect.width, rect.height) * (icon == "pause" ? .47f : .574f);
                IslandArt.DrawIcon(new Rect(rect.center - Vector2.one * side * .5f, Vector2.one * side), icon,
                    IslandArt.Foreground(ArtSurface.HudNav, state));
                IslandArt.FeedbackSheen(rect, flash);
                return;
            }
            float size = Mathf.Min(rect.height * .57f, rect.width * .19f);
            float pad = rect.height * .15f;
            Color color = IslandArt.Foreground(ArtSurface.HudNav, state);
            IslandArt.DrawIcon(new Rect(rect.x + pad, rect.center.y - size * .5f, size, size), icon,
                state == ArtState.Normal ? IslandTheme.Accent : color);
            GameplayHud.Label(new Rect(rect.x + size + pad * 1.5f, rect.y,
                rect.width - size - pad * 2.2f, rect.height), title, rect.height * .35f, color, TextAnchor.MiddleLeft, true);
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
            bool confirm = icon == "check";
            Color color = state == ArtState.Disabled ? (Color)new Color32(172, 181, 184, 176) : IslandTheme.TextColor;
            if (confirm && state != ArtState.Disabled)
            {
                // Dark jade backing and a high-contrast check stay legible on a green ghost.
                IslandArt.DrawConfirmation(rect, state == ArtState.Pressed);
                color = Color.white;
            }
            else if (icon == "attack") IslandArt.DrawStrike(rect, state);
            else IslandArt.DrawStill(rect, ArtSurface.HudAction, state);
            string glyph = icon == "attack" ? "thumb_hit" : icon == "jump" ? "thumb_jump" :
                icon == "run" ? "thumb_run" : confirm ? "thumb_place" : "thumb_turn";
            float size = Mathf.Min(rect.height, rect.width) * (confirm ? .62f : icon == "attack" ? .59f : .53f);
            IslandArt.DrawIcon(new Rect(rect.center - Vector2.one * size * .5f, Vector2.one * size), glyph, color);
        }

        internal static void Placement(Rect action, Rect rotate, bool valid)
        {
            Action(action, "check", "Поставить", IslandArt.State(valid, false, valid && PointerPressed(action)));
            Action(rotate, "rotate", "Повернуть", IslandArt.State(true, false, PointerPressed(rotate)));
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
                case ArtSurface.HudHealth: return IslandTheme.Health;
                case ArtSurface.HudHunger: return IslandTheme.Hunger;
                case ArtSurface.HudThirst: return IslandTheme.Thirst;
                default: return IslandTheme.Success;
            }
        }

        internal static Rect VitalRow(Rect panel, float gap, int index, bool compact)
        {
            float pad = compact ? panel.height * .10f : Mathf.Max(gap * .95f, panel.height * .065f);
            float width = panel.width - pad * 2f;
            if (compact)
                return new Rect(panel.x + pad + width * index / 4f, panel.y + pad * .25f, width / 4f, panel.height - pad * .5f);
            float height = (panel.height - pad * 2f) / 6f;
            return new Rect(panel.x + pad, panel.y + pad + height * index, width, height);
        }

        internal static void Metric(Rect rect, string title, float value, float displayed, ArtSurface fill, string icon, bool compact)
        {
            Color color = VitalColor(fill);
            float fraction = Mathf.Clamp01(value / 100f);
            Rect track, number;
            if (compact)
            {
                float size = Mathf.Min(rect.height * .57f, rect.width * .3f);
                var line = new Rect(rect.x + 2, rect.y, rect.width - 4, rect.height * .77f);
                IslandArt.DrawHudIcon(new Rect(line.x, line.center.y - size * .5f, size, size), icon, color);
                number = new Rect(line.x + size, line.y, line.width - size, line.height);
                track = new Rect(line.x, rect.y + rect.height * .81f, line.width, rect.height * .10f);
            }
            else
            {
                float size = rect.height * .81f;
                IslandArt.DrawHudIcon(new Rect(rect.x, rect.center.y - size * .5f, size, size), icon, color);
                float start = rect.x + size + rect.height * .22f;
                number = new Rect(rect.xMax - rect.width * .20f, rect.y, rect.width * .20f, rect.height);
                track = new Rect(start, rect.y + rect.height * .385f,
                    Mathf.Max(1f, number.x - start - rect.height * .12f), rect.height * .23f);
            }
            GameplayHud.Label(number, Mathf.CeilToInt(value).ToString(), rect.height * (compact ? .44f : .62f),
                fraction <= .25f ? IslandTheme.Accent : IslandTheme.TextColor, TextAnchor.MiddleRight, true);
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

        internal static void ContextAction(Rect rect, string icon, string title, bool enabled = true, bool active = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var state = IslandArt.State(enabled, active, PointerPressed(rect));
            var face = IslandMotion.Animate(rect, ArtSurface.HudNav, state, out float flash);
            IslandArt.DrawStill(face, ArtSurface.HudNav, state);
            float size = Mathf.Min(face.height * .53f, face.width * .164f);
            float gap = Mathf.Min(face.height * .18f, face.width * .053f);
            Color tint = enabled ? IslandTheme.Accent : IslandTheme.MutedText;
            var symbol = new Rect(face.x + gap, face.center.y - size * .5f, size, size);
            IslandArt.DrawIcon(symbol, icon, tint);
            var label = Rect.MinMaxRect(symbol.xMax + gap, face.y + gap * .22f,
                face.xMax - gap, face.yMax - gap * .22f);
            GameplayHud.Label(label, title, face.height * .34f, IslandArt.Foreground(ArtSurface.HudNav, state),
                TextAnchor.MiddleLeft, true);
            IslandArt.FeedbackSheen(face, flash);
        }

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
