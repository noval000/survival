using UnityEngine;
using IslandSurvival.Player;

namespace IslandSurvival.UI
{
    internal enum HudTab { Inventory, Craft, Build, Maintenance, Map, Pause }

    // All coordinates are in IMGUI space, including the converted Safe Area.
    internal readonly struct GameplayHudLayout
    {
        internal readonly Rect Safe;
        internal GameplayHudLayout(Rect safe) => Safe = safe;
        internal static GameplayHudLayout Current => new GameplayHudLayout(IslandSafeArea.GuiArea);

        internal float Unit => Mathf.Min(Safe.height, Safe.width * .75f);
        internal float Gap => Unit * .012f;
        private float TabHeight => Unit * .085f;
        internal Rect Tab(HudTab tab)
        {
            float width = (Safe.width - 7f * Gap) / 6f;
            return new Rect(Safe.xMin + Gap + (int)tab * (width + Gap), Safe.yMin + Gap, width, TabHeight);
        }

        internal Rect Vitals => new Rect(Safe.xMin + Gap, Tab(HudTab.Inventory).yMax + Gap,
            Mathf.Min(Safe.width * .32f, Unit * .62f), Unit * .285f);
        internal Rect Network => new Rect(Safe.xMax - Gap - Mathf.Min(Safe.width * .32f, Unit * .62f),
            Tab(HudTab.Inventory).yMax + Gap, Mathf.Min(Safe.width * .32f, Unit * .62f), Unit * .11f);
        internal Rect ClaimStatus => new Rect(Vitals.x, Vitals.yMax + Gap, Vitals.width, Unit * .14f);

        private void CenterBounds(bool mirrored, bool mobile, out float left, out float right)
        {
            left = Safe.xMin + Gap;
            right = Safe.xMax - Gap;
            if (mobile && Safe.width >= Safe.height)
            {
                var controls = new MobileControls.ControlLayout(Safe, mirrored, 1.4f);
                left = (mirrored ? controls.Sprint.xMax : controls.MoveZone.xMax) + Gap;
                right = (mirrored ? controls.MoveZone.xMin : controls.Sprint.xMin) - Gap;
            }
        }

        internal Rect StationAction(int index, bool mobile = false, bool mirrored = false)
        {
            float height = Safe.height * .0735f;
            if (Safe.width >= Safe.height)
            {
                // Place context actions between the thumb zones, above the quickbar.
                CenterBounds(mirrored, mobile, out float left, out float right);
                float width = Mathf.Min(right - left, Unit * .95f);
                float x = Mathf.Clamp(Safe.center.x - width * .5f, left, right - width);
                float cell = (width - 2f * Gap) / 3f;
                return new Rect(x + index * (cell + Gap), Safe.yMin + Safe.height * .65f, cell, height);
            }
            return new Rect(Safe.xMin + Safe.width * .68f,
                Safe.yMin + Safe.height * .57f + index * (height + Gap / 3f),
                Mathf.Min(Safe.height * .231f, Safe.width * .30f), height);
        }

        internal Rect Quickbar(bool mirrored, bool mobile)
        {
            CenterBounds(mirrored, mobile, out float left, out float right);
            float width = Mathf.Min(right - left, Unit * .79f);
            float cell = (width - 5f * Gap) / 6f;
            float x = Mathf.Clamp(Safe.center.x - width * .5f, left, right - width);
            return new Rect(x, Safe.yMax - Gap - cell, width, cell);
        }

        internal Rect QuickSlot(int index, bool mirrored, bool mobile)
        {
            Rect row = Quickbar(mirrored, mobile);
            return new Rect(row.x + index * (row.height + Gap), row.y, row.height, row.height);
        }

        internal Rect EquippedLabel(bool mirrored, bool mobile)
        {
            Rect row = Quickbar(mirrored, mobile);
            return new Rect(row.x, row.y - Gap - Unit * .047f, row.width, Unit * .047f);
        }

        internal Rect CompactVitals(bool mirrored, bool mobile)
        {
            Rect label = EquippedLabel(mirrored, mobile);
            // Keep the compact summary on the left side of the equipped label.
            float width = Mathf.Min(label.width, Safe.xMin + Safe.width * .64f - label.x);
            return new Rect(label.x, label.y - Gap - Unit * .05f, width, Unit * .05f);
        }

#if UNITY_EDITOR
        internal static void CheckLayout()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 480f, 240f), new Rect(0f, 0f, 568f, 320f),
                new Rect(40f, 12f, 844f, 366f), new Rect(80f, 40f, 2300f, 1060f),
                new Rect(80f, 20f, 1120f, 700f), new Rect(160f, 40f, 1780f, 850f),
                new Rect(0f, 0f, 1024f, 768f), new Rect(48f, 24f, 320f, 568f)
            })
            {
                var layout = new GameplayHudLayout(safe);
                void CheckContained(Rect rect)
                {
                    const float epsilon = .01f;
                    if (rect.width <= 0f || rect.height <= 0f || rect.xMin < safe.xMin - epsilon ||
                        rect.yMin < safe.yMin - epsilon || rect.xMax > safe.xMax + epsilon || rect.yMax > safe.yMax + epsilon)
                        throw new System.InvalidOperationException("Элемент игрового HUD выходит за безопасную область");
                }
                void CheckDisjoint(Rect first, Rect second)
                {
                    if (first.Overlaps(second))
                        throw new System.InvalidOperationException("Перекрытие элементов игрового HUD");
                }
                for (int i = 0; i < 6; i++)
                {
                    Rect tab = layout.Tab((HudTab)i);
                    CheckContained(tab);
                    CheckDisjoint(tab, layout.Vitals);
                    CheckDisjoint(tab, layout.Network);
                    if (i > 0) CheckDisjoint(tab, layout.Tab((HudTab)(i - 1)));
                }
                CheckContained(layout.Vitals);
                CheckContained(layout.Network);
                CheckContained(layout.ClaimStatus);
                CheckDisjoint(layout.Vitals, layout.ClaimStatus);
                CheckDisjoint(layout.Network, layout.ClaimStatus);
                CheckDisjoint(layout.Vitals, layout.Network);
                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                {
                    Rect row = layout.Quickbar(mirrored, mobile);
                    Rect label = layout.EquippedLabel(mirrored, mobile);
                    Rect compact = layout.CompactVitals(mirrored, mobile);
                    foreach (Rect rect in new[] { row, label, compact })
                    {
                        CheckContained(rect);
                        CheckDisjoint(rect, layout.Vitals);
                        CheckDisjoint(rect, layout.Network);
                    }
                    CheckDisjoint(row, label);
                    CheckDisjoint(label, compact);
                    for (int i = 0; i < 6; i++)
                    {
                        Rect slot = layout.QuickSlot(i, mirrored, mobile);
                        CheckContained(slot);
                        if (!row.Contains(slot.center) || (i > 0 && slot.Overlaps(layout.QuickSlot(i - 1, mirrored, mobile))))
                            throw new System.InvalidOperationException("Неверная зона выбора быстрого слота");
                    }
                    if (safe.width >= safe.height)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Rect station = layout.StationAction(i, mobile, mirrored);
                            CheckContained(station);
                            CheckDisjoint(station, row);
                            CheckDisjoint(station, label);
                            CheckDisjoint(station, compact);
                        }
                    }
                    if (!mobile || safe.width < safe.height) continue;
                    // The game is tested in landscape. Convert the same bottom-left
                    // control geometry used by MobileControls into GUI coordinates.
                    float screenHeight = safe.yMax + 27f;
                    Rect screen = MobileControls.ToGuiSafeArea(safe, screenHeight);
                    foreach (float scale in new[] { .75f, 1f, 1.4f })
                    {
                        var controls = new MobileControls.ControlLayout(screen, mirrored, scale);
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint })
                        {
                            Rect gui = MobileControls.ToGuiSafeArea(control, screenHeight);
                            foreach (Rect rect in new[] { row, label, compact, layout.Vitals, layout.Network, layout.ClaimStatus })
                                CheckDisjoint(rect, gui);
                            for (int i = 0; i < 3; i++)
                                CheckDisjoint(layout.StationAction(i, true, mirrored), gui);
                        }
                    }
                }
            }
        }
#endif

    }

    // The upper side panels leave the reticle, thumb zones and quickbar available.
    internal readonly struct ConstructionHudLayout
    {
        private readonly Rect safe;
        internal ConstructionHudLayout(GameplayHudLayout hud) => safe = hud.Safe;
        private Rect R(float x, float y, float width, float height) => new Rect(
            safe.x + safe.width * x, safe.y + safe.height * y, safe.width * width, safe.height * height);
        internal Rect LeftPanel => R(.015f, .115f, .305f, .495f);
        internal Rect RightPanel => R(.68f, .23f, .305f, .39f);
        internal Rect Left(int index) => R(.022f, .122f + index * .097f, .291f, .09f);
        internal Rect Right(int index) => R(.687f, .236f + index * .076f, .291f, .07f);
        internal Rect Target => R(.34f, .235f, .32f, .05f);
        internal Rect Pickup => R(.35f, .60f, .30f, .045f);

        internal static void Card(Rect rect, string title, string detail, bool enabled = true, bool selected = false)
        {
            IslandArt.Draw(rect, ArtSurface.Card, IslandArt.State(enabled, selected));
            GameplayHud.Label(new Rect(rect.x, rect.y, rect.width, rect.height * .55f), title,
                rect.height * .40f, enabled ? (selected ? IslandTheme.Accent : IslandTheme.TextColor) : IslandTheme.MutedText, emphasis: true);
            GameplayHud.Label(new Rect(rect.x, rect.y + rect.height * .55f, rect.width, rect.height * .45f), detail,
                rect.height * .37f, IslandTheme.MutedText);
        }

#if UNITY_EDITOR
        internal static void CheckLayout()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0, 0, 480, 240), new Rect(0, 0, 568, 320),
                new Rect(40, 12, 844, 366), new Rect(80, 40, 2300, 1060),
                new Rect(80, 20, 1120, 700), new Rect(160, 40, 1780, 850),
                new Rect(0, 0, 1024, 768), new Rect(48, 24, 320, 568)
            })
            {
                var hud = new GameplayHudLayout(safe);
                var layout = new ConstructionHudLayout(hud);
                void Contained(Rect outer, Rect inner)
                {
                    if (inner.width <= 0 || inner.height <= 0 || inner.xMin < outer.xMin - .01f ||
                        inner.yMin < outer.yMin - .01f || inner.xMax > outer.xMax + .01f || inner.yMax > outer.yMax + .01f)
                        throw new System.InvalidOperationException("Панель строительства выходит за безопасную область");
                }
                void Disjoint(Rect first, Rect second)
                {
                    if (first.Overlaps(second)) throw new System.InvalidOperationException("Перекрытие панелей строительства или замков");
                }
                Rect[] panels = { layout.LeftPanel, layout.RightPanel, layout.Target, layout.Pickup };
                for (int i = 0; i < panels.Length; i++)
                {
                    Contained(safe, panels[i]);
                    for (int j = 0; j < i; j++) Disjoint(panels[i], panels[j]);
                    for (int j = 0; j < 6; j++) Disjoint(panels[i], hud.Tab((HudTab)j));
                    Disjoint(panels[i], hud.Network);
                    if (i != 0) Disjoint(panels[i], hud.Vitals);
                }
                for (int i = 0; i < 5; i++)
                {
                    Contained(layout.LeftPanel, layout.Left(i));
                    Contained(layout.RightPanel, layout.Right(i));
                    if (i > 0) { Disjoint(layout.Left(i - 1), layout.Left(i)); Disjoint(layout.Right(i - 1), layout.Right(i)); }
                }
                foreach (bool mirrored in new[] { false, true })
                foreach (float scale in new[] { .75f, 1f, 1.4f })
                {
                    float screenHeight = safe.yMax + 27f;
                    var controls = new MobileControls.ControlLayout(MobileControls.ToGuiSafeArea(safe, screenHeight), mirrored, scale);
                    foreach (Rect panel in panels)
                    {
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint })
                            Disjoint(panel, MobileControls.ToGuiSafeArea(control, screenHeight));
                        foreach (Rect other in new[] { hud.Quickbar(mirrored, true), hud.EquippedLabel(mirrored, true), hud.CompactVitals(mirrored, true) })
                            Disjoint(panel, other);
                        if (safe.width >= safe.height)
                            for (int i = 0; i < 3; i++)
                            {
                                Disjoint(panel, hud.StationAction(i, true, mirrored));
                                Disjoint(panel, hud.StationAction(i, false, mirrored));
                            }
                    }
                }
            }
        }
#endif
    }

    // Both maps reserve the navigation row, including when a cutout shifts the safe area.
    internal readonly struct GameplayMapLayout
    {
        internal readonly Rect Frame, Map, Title, Legend;
        private readonly float band;
        internal const string Columns = "АБВГДЕЁЖЗИ";
        internal const int Cells = 10;

        internal GameplayMapLayout(Rect safe)
        {
            var hud = new GameplayHudLayout(safe);
            float pad = hud.Gap;
            band = hud.Unit * .06f;
            float top = hud.Tab(HudTab.Map).yMax + pad;
            float bottom = safe.yMax - pad;
            float size = Mathf.Max(0f, Mathf.Min(safe.width * .65f,
                Mathf.Min(safe.width - 2f * (band + pad), bottom - top - 3f * band - 2f * pad)));
            float width = size + 2f * (band + pad);
            float height = size + 3f * band + 2f * pad;
            Frame = new Rect(safe.center.x - width * .5f, (top + bottom - height) * .5f, width, height);
            Title = new Rect(Frame.x + pad, Frame.y + pad, width - 2f * pad, band);
            Map = new Rect(Frame.x + pad + band, Title.yMax + band, size, size);
            Legend = new Rect(Title.x, Map.yMax, Title.width, band);
        }

        internal Rect Column(int index) => new Rect(Map.x + index * Map.width / Cells, Map.y - band,
            Map.width / Cells, band);
        internal Rect Row(int index) => new Rect(Map.x - band, Map.y + index * Map.height / Cells,
            band, Map.height / Cells);
        internal static string Square(int column, int row) => Columns[column].ToString() + (row + 1);
    }

    internal static class GameplayHud
    {
        private static GUIStyle label, bold, wrapped, button;
        private static readonly GUIContent content = new GUIContent();

        internal static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        internal static void Panel(Rect rect, bool active = false)
        {
            IslandArt.Draw(rect, active ? ArtSurface.Card : ArtSurface.Panel,
                IslandArt.State(true, active));
        }

        private static GUIStyle Fit(GUIStyle style, Rect rect, string value, float fontSize)
        {
            style.fontSize = Mathf.Max(1, Mathf.FloorToInt(fontSize));
            content.text = value;
            float available = Mathf.Max(1f, rect.width - style.padding.horizontal);
            float measured = style.CalcSize(content).x - style.padding.horizontal;
            if (measured > available)
                style.fontSize = Mathf.Max(1, Mathf.FloorToInt(style.fontSize * available / measured));
            return style;
        }

        internal static void Label(Rect rect, string value, float size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool emphasis = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(IslandTheme.CenteredLabel(false)) { padding = new RectOffset(2, 2, 0, 0) };
            if (bold == null) bold = new GUIStyle(label) { font = IslandTheme.BoldFont };
            GUIStyle style = emphasis ? bold : label;
            style.alignment = alignment;
            style.normal.textColor = color;
            GUI.Label(rect, value, Fit(style, rect, value, size));
        }

        internal static void WrappedLabel(Rect rect, string value, float size)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (wrapped == null) wrapped = new GUIStyle(IslandTheme.CenteredLabel(true))
                { padding = new RectOffset(1, 1, 0, 0), clipping = TextClipping.Clip };
            wrapped.fontSize = Mathf.Max(1, Mathf.FloorToInt(size));
            content.text = value;
            if (wrapped.fontSize > 1 && wrapped.CalcHeight(content, rect.width) > rect.height)
            {
                // Large mobile screens can request a large font for a long notice.
                // Bound text measurement work instead of shrinking one pixel per call.
                int low = 1, high = wrapped.fontSize - 1;
                while (low < high)
                {
                    wrapped.fontSize = low + (high - low + 1) / 2;
                    if (wrapped.CalcHeight(content, rect.width) <= rect.height)
                        low = wrapped.fontSize;
                    else
                        high = wrapped.fontSize - 1;
                }
                wrapped.fontSize = low;
            }
            GUI.Label(rect, value, wrapped);
        }

        internal static void DrawMapBase(GameplayMapLayout layout, Texture2D texture, bool[] visible)
        {
            if (Event.current.type != EventType.Repaint || !texture) return;
            Rect map = layout.Map;
            if (map.width <= 0f || map.height <= 0f) return;
            IslandArt.DrawStill(layout.Frame, ArtSurface.Panel);
            Label(layout.Title, "Карта острова", layout.Title.height * .68f, IslandTheme.TextColor, emphasis: true);
            GUI.DrawTexture(map, texture);
            float cell = map.width / GameplayMapLayout.Cells;
            // Merge adjacent hidden cells into horizontal strips confined to the map.
            for (int y = 0; y < GameplayMapLayout.Cells; y++)
            {
                int x = 0;
                while (x < GameplayMapLayout.Cells)
                {
                    if (visible[y * GameplayMapLayout.Cells + x]) { x++; continue; }
                    int start = x++;
                    while (x < GameplayMapLayout.Cells && !visible[y * GameplayMapLayout.Cells + x]) x++;
                    Fill(new Rect(map.x + start * cell, map.y + y * cell,
                        Mathf.Min(map.width - start * cell, (x - start) * cell),
                        Mathf.Min(map.height - y * cell, cell)), Color.black);
                }
            }
            float line = Mathf.Min(map.width, Mathf.Max(1f, map.width * .0015f));
            var grid = new Color(1f, 1f, 1f, .35f);
            for (int i = 0; i <= GameplayMapLayout.Cells; i++)
            {
                float offset = Mathf.Min(i * cell, map.width - line);
                Fill(new Rect(map.x + offset, map.y, line, map.height), grid);
                Fill(new Rect(map.x, map.y + offset, map.width, line), grid);
            }
            for (int i = 0; i < GameplayMapLayout.Cells; i++)
            {
                Rect column = layout.Column(i), row = layout.Row(i);
                Label(column, GameplayMapLayout.Columns[i].ToString(), column.height * .65f, IslandTheme.TextColor);
                Label(row, (i + 1).ToString(), row.width * .65f, IslandTheme.TextColor);
            }
        }

        internal static Rect MapMarkerLabelRect(Rect map, Vector2 point)
        {
            float width = map.width * .48f;
            float height = map.height * .075f;
            float gap = map.width * .014f;
            float x = point.x + gap;
            if (x + width > map.xMax) x = point.x - gap - width;
            return MobileControls.FitRectToArea(new Rect(x, point.y - height * .5f, width, height), map);
        }

        internal static void MapMarker(Rect map, Vector2 point, string value, Color color)
        {
            if (Event.current.type != EventType.Repaint || map.width <= 0f || map.height <= 0f) return;
            float size = map.width * .018f;
            Fill(MobileControls.FitRectToArea(new Rect(point.x - size * .5f, point.y - size * .5f, size, size), map), color);
            Rect labelRect = MapMarkerLabelRect(map, point);
            Fill(labelRect, IslandTheme.WithAlpha(IslandTheme.Panel, .85f));
            Label(labelRect, value, labelRect.height * .72f, color,
                labelRect.center.x < point.x ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true);
        }

        internal static void Tab(Rect rect, string value, bool active = false, string icon = null)
        {
            if (icon != null)
            {
                HudArtwork.Navigation(rect, icon, value, IslandArt.State(GUI.enabled, active, HudArtwork.PointerPressed(rect)));
                return;
            }
            IslandArt.Draw(rect, ArtSurface.Tab, IslandArt.State(true, active));
            Label(rect, value, rect.height * .42f, active ? IslandTheme.Accent : IslandTheme.TextColor,
                emphasis: true);
        }

        internal static bool Button(Rect rect, string value, string icon = null, bool active = false)
        {
            if (button == null) button = new GUIStyle(GUIStyle.none);
            bool clicked = GUI.Button(rect, GUIContent.none, button);
            if (Event.current.type == EventType.Repaint)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                bool pressed = rect.Contains(Event.current.mousePosition) &&
                    (GUIUtility.hotControl != 0 || mouse != null && mouse.leftButton.isPressed);
                var state = IslandArt.State(GUI.enabled, active || rect.Contains(Event.current.mousePosition), pressed);
                if (icon != null)
                {
                    HudArtwork.Navigation(rect, icon, value, state);
                    return clicked;
                }
                Rect visual = IslandMotion.Animate(rect, ArtSurface.Secondary, state, out float flash);
                IslandArt.DrawStill(visual, ArtSurface.Secondary, state);
                IslandArt.FeedbackSheen(visual, flash);
                Label(visual, value, visual.height * .42f, IslandArt.Foreground(ArtSurface.Secondary, state), emphasis: true);
            }
            return clicked;
        }
    }
}
