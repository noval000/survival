using UnityEngine;

namespace IslandSurvival.UI
{
    // One screen-space safe rectangle for Canvas, IMGUI and touch hit testing.
    internal static class IslandSafeArea
    {
        internal static Rect ScreenArea => Resolve(Screen.safeArea, Screen.width, Screen.height);

        internal static Rect GuiArea
        {
            get
            {
                Rect area = ScreenArea;
                return ToGui(area, Screen.height);
            }
        }

        internal static Rect ToGui(Rect area, float height) =>
            new Rect(area.x, height - area.yMax, area.width, area.height);

        internal static Rect Resolve(Rect reported, float width, float height)
        {
            var screen = new Rect(0f, 0f, Mathf.Max(0f, width), Mathf.Max(0f, height));
            if (!Finite(reported.xMin) || !Finite(reported.yMin) ||
                !Finite(reported.xMax) || !Finite(reported.yMax) ||
                reported.width <= 0f || reported.height <= 0f)
                return screen;

            // Screen and safeArea can update separately during resize or rotation.
            float left = Mathf.Max(0f, reported.xMin);
            float bottom = Mathf.Max(0f, reported.yMin);
            float right = Mathf.Min(width, reported.xMax);
            float top = Mathf.Min(height, reported.yMax);
            return right > left && top > bottom
                ? Rect.MinMaxRect(left, bottom, right, top) : screen;
        }

        internal static float MenuScale(Rect area, bool wide)
        {
            var reference = wide ? new Vector2(1280f, 720f) : new Vector2(720f, 1280f);
            return Mathf.Max(.01f, Mathf.Min(area.width / reference.x, area.height / reference.y));
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
