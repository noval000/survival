using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival.UI
{
    internal static class IslandMotion
    {
        internal const float PressDuration = .08f;
        internal const float ReleaseDuration = .15f;
        internal const float EnterDuration = .19f;
        internal const float ExitDuration = .14f;
        internal const float FeedbackDuration = .75f;
        internal const float PressScale = .92f;

        internal static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        internal static float Pulse(float elapsed) =>
            1f - Ease(elapsed / FeedbackDuration);

        internal static Rect Scale(Rect rect, float scale) =>
            new Rect(rect.center - rect.size * (scale * .5f), rect.size * scale);

        // A continuous tween can be redirected at any time without snapping.
        internal struct Tween
        {
            private float from, target, started, duration;
            internal float Value(float now) =>
                duration <= 0f ? target : Mathf.Lerp(from, target, Ease((now - started) / duration));

            internal void Reset(float value)
            {
                from = target = value;
                duration = 0f;
            }

            internal void To(float value, float now, float seconds)
            {
                if (target == value) return;
                from = Value(now);
                target = value;
                started = now;
                duration = seconds;
            }
        }

        // Continuous readouts use a time-based filter. New jobs and empty bars
        // reset immediately so the last item's progress cannot leak into a new one.
        internal struct Meter
        {
            private bool initialized;
            private float value, last;
            internal float Sample(float target, float now, bool resetOnDecrease = false)
            {
                target = Mathf.Clamp01(target);
                float elapsed = now - last;
                if (!initialized || elapsed < 0f || elapsed > .35f ||
                    (resetOnDecrease && (target < value || target == 0f || target == 1f)))
                    value = target;
                else
                    value = Mathf.Lerp(value, target, 1f - Mathf.Exp(-elapsed / .065f));
                if (Mathf.Abs(value - target) < .001f) value = target;
                initialized = true;
                last = now;
                return value;
            }
        }

        internal readonly struct AlphaScope : System.IDisposable
        {
            private readonly Color previous;
            internal AlphaScope(float alpha)
            {
                previous = GUI.color;
                GUI.color = IslandTheme.WithAlpha(previous, previous.a * Mathf.Clamp01(alpha));
            }
            public void Dispose() => GUI.color = previous;
        }

        // Used only on Repaint. The original interaction rectangles stay fixed.
        private struct ControlMotion
        {
            internal Tween Scale;
            internal ArtState State;
            internal float LastSeen, SelectedAt;
        }

        private static readonly Dictionary<(Rect, ArtSurface), ControlMotion> Controls =
            new Dictionary<(Rect, ArtSurface), ControlMotion>(256);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Controls.Clear();

        internal static Rect Animate(Rect rect, ArtSurface surface, ArtState state, out float flash)
        {
            float now = Time.unscaledTime;
            var key = (rect, surface);
            bool seen = Controls.TryGetValue(key, out var motion) &&
                now >= motion.LastSeen && now - motion.LastSeen <= .3f;
            if (!seen)
            {
                motion.Scale.Reset(1f);
                motion.State = ArtState.Normal;
                motion.SelectedAt = float.NegativeInfinity;
            }
            if (state == ArtState.Active && motion.State != state) motion.SelectedAt = now;
            if (state == ArtState.Disabled) motion.Scale.Reset(1f);
            else motion.Scale.To(state == ArtState.Pressed ? PressScale : 1f, now,
                state == ArtState.Pressed ? PressDuration : ReleaseDuration);
            motion.State = state;
            motion.LastSeen = now;
            // Rects change with orientation and floating controls. Bound the cache.
            if (Controls.Count >= 1024 && !Controls.ContainsKey(key)) Controls.Clear();
            Controls[key] = motion;
            flash = state == ArtState.Active ? Pulse(now - motion.SelectedAt) : 0f;
            return Scale(rect, motion.Scale.Value(now));
        }
    }

    // IMGUI windows keep their original commands and coordinates. On dismissal a
    // short, input-transparent shade/frame decay accompanies the resumed world.
    internal sealed class GuiWindowMotion
    {
        private IslandMotion.Tween opacity;
        private int view;
        private Rect lastPanel;

        internal float Sample(int nextView, Rect panel, float now)
        {
            if (nextView != view)
            {
                if (nextView != 0)
                {
                    if (view != 0) opacity.Reset(Mathf.Min(opacity.Value(now), .38f));
                    opacity.To(1f, now, IslandMotion.EnterDuration);
                }
                else opacity.To(0f, now, IslandMotion.ExitDuration);
                view = nextView;
            }
            if (nextView != 0) lastPanel = panel;
            return opacity.Value(now);
        }

        internal void DrawExit(float alpha, bool shade = true, ArtSurface surface = ArtSurface.Panel)
        {
            if (Event.current.type != EventType.Repaint || alpha <= .001f) return;
            using var fade = new IslandMotion.AlphaScope(alpha);
            if (shade) GameplayHud.Fill(new Rect(0, 0, Screen.width, Screen.height), IslandTheme.Overlay);
            Rect safe = GameplayHudLayout.Current.Safe;
            Rect clipped = Rect.MinMaxRect(Mathf.Max(lastPanel.xMin, safe.xMin), Mathf.Max(lastPanel.yMin, safe.yMin),
                Mathf.Min(lastPanel.xMax, safe.xMax), Mathf.Min(lastPanel.yMax, safe.yMax));
            if (clipped.width > 0f && clipped.height > 0f)
                IslandArt.Draw(IslandMotion.Scale(clipped, Mathf.Lerp(.97f, 1f, alpha)), surface);
        }

        internal void Reset()
        {
            view = 0;
            opacity.Reset(0f);
        }
    }

    // A changed status is highlighted without replacing the existing message.
    internal sealed class GuiFeedbackMotion
    {
        private string previous;
        private float changedAt = float.NegativeInfinity;

        internal float Sample(string message)
        {
            if (Event.current.type != EventType.Repaint) return 0f;
            if (previous != message)
            {
                previous = message;
                changedAt = Time.unscaledTime;
            }
            return string.IsNullOrEmpty(message) ? 0f : IslandMotion.Pulse(Time.unscaledTime - changedAt);
        }

        internal void Draw(Rect rect, string message, ArtSurface surface = ArtSurface.Notice)
        {
            float pulse = Sample(message);
            if (pulse <= 0f) return;
            using var fade = new IslandMotion.AlphaScope(pulse);
            IslandArt.Draw(rect, surface);
            IslandArt.FeedbackSheen(rect, pulse);
        }
    }
}
