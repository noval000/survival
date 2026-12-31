using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace IslandSurvival.UI
{
    internal enum ArtState { Normal, Pressed, Active, Disabled }
    internal enum ArtSurface { Primary, Secondary, Tab, Field, Slot, Card, Action, JoystickTrack, JoystickKnob,
        MenuPrimary, MenuSecondary, AccountField, HudAction, HudStickTrack, HudStickKnob, HudNav, HudSlot, InventorySlot, InventoryEquipment, InventoryAction, CraftCard, CraftCommand, CraftDial, BuildCard, BuildCommand, BuildDial, StationCard, StationCommand, StationDial, SystemCommand, SystemDial, Panel, Notice, Success, Error, Track, Amber, Health, Hunger, Thirst, Energy, ProgressError, AccessPanel, AccessInfo, AccessWaiting, AccessSuccess, AccessOffline, AccessError, HudPanel, HudHint, HudTrack, HudHealth, HudHunger, HudThirst, HudEnergy, InventoryPanel, InventoryDetail, InventoryBadge, InventoryLift, InventoryTarget, InventoryBlocked, CraftPanel, CraftPicture, CraftEnough, CraftMissing, CraftUnused, CraftEmpty, CraftTrack, CraftFill, CraftBlockedFill, BuildPanel, BuildTrack, BuildSafeFill, BuildRiskFill, StationPanel, StationTrack, StationFill, StationBlockedFill, SystemPanel, SystemTrack, SystemFill, SystemInfo, SystemWaiting, SystemSuccess, SystemOffline, SystemError }

    // The menu and gameplay render the same materials. Generate only the small
    // nine-slices that are needed, keeping the original illustrated item atlases.
    internal static class IslandArt
    {
        private const string Root = "IslandUI/Art/";
        private static readonly string[] Families = {
            "Surfaces/primary", "Surfaces/secondary", "Surfaces/tab", "Surfaces/field", "Surfaces/slot", "Surfaces/card",
            "Controls/action", "Controls/joystick_track", "Controls/joystick_knob", "Menu/primary", "Menu/secondary", "Access/field",
            "Hud/action", "Hud/stick_track", "Hud/stick_knob", "Hud/nav", "Hud/slot", "Inventory/slot", "Inventory/equipment", "Inventory/action", "Craft/card", "Craft/command", "Craft/dial", "Construction/card", "Construction/command", "Construction/dial", "Stations/card", "Stations/command", "Stations/dial", "SystemUI/command", "SystemUI/dial", "Surfaces/panel", "Surfaces/notice",
            "Surfaces/success", "Surfaces/error", "Progress/track", "Progress/amber", "Progress/health", "Progress/hunger",
            "Progress/thirst", "Progress/energy", "Progress/error",
            "Access/panel", "Access/notice_info", "Access/notice_waiting", "Access/notice_success",
            "Access/notice_offline", "Access/notice_error",
            "Hud/panel", "Hud/hint", "Hud/track", "Hud/health", "Hud/hunger", "Hud/thirst", "Hud/energy",
            "Inventory/panel", "Inventory/detail", "Inventory/badge", "Inventory/lift", "Inventory/target", "Inventory/blocked",
            "Craft/panel", "Craft/picture", "Craft/enough", "Craft/missing", "Craft/unused", "Craft/empty", "Craft/track", "Craft/fill", "Craft/blocked_fill",
            "Construction/panel", "Construction/track", "Construction/safe_fill", "Construction/risk_fill", "Stations/panel", "Stations/track", "Stations/fill", "Stations/blocked_fill", "SystemUI/panel", "SystemUI/track", "SystemUI/fill",
            "SystemUI/notice_info", "SystemUI/notice_waiting", "SystemUI/notice_success", "SystemUI/notice_offline", "SystemUI/notice_error"
        };
        private static readonly string[] Suffixes = { "_normal", "_pressed", "_active", "_disabled" };
        private static readonly Sprite[,] Sprites = new Sprite[Families.Length, Suffixes.Length];
        private static readonly GUIStyle[,] Frames = new GUIStyle[Families.Length, Suffixes.Length];
        private static readonly Dictionary<(string, string, string, string), Sprite> Glyphs =
            new Dictionary<(string, string, string, string), Sprite>();

        internal static ArtState State(bool enabled, bool active = false, bool pressed = false) =>
            !enabled ? ArtState.Disabled : pressed ? ArtState.Pressed : active ? ArtState.Active : ArtState.Normal;

        internal static Color Foreground(ArtSurface surface, ArtState state)
        {
            if (state == ArtState.Disabled) return new Color32(143, 152, 159, 255);
            if (surface == ArtSurface.Primary || surface == ArtSurface.MenuPrimary)
                return new Color32(31, 22, 16, 255);
            return state == ArtState.Active ? IslandTheme.Accent : IslandTheme.TextColor;
        }

        internal static Sprite Sprite(ArtSurface surface, ArtState state = ArtState.Normal)
        {
            int family = (int)surface;
            int index = (int)surface < (int)ArtSurface.Panel ? (int)state : 0;
            if (!Sprites[family, index])
            {
                Sprites[family, index] = MakeSurface(surface, (ArtState)index);
                Frames[family, index] = null;
            }
            return Sprites[family, index];
        }

        internal static Texture2D Texture(ArtSurface surface, ArtState state = ArtState.Normal)
        {
            Sprite sprite = Sprite(surface, state);
            return sprite ? sprite.texture : null;
        }

        private static Sprite Glyph(string name, string folder = "Icons/", string root = Root, string prefix = "")
        {
            // Build resource paths only on cache misses, including the namespace
            // so that equal glyph names on different screens remain independent.
            var key = (root, folder, prefix, name);
            if (!Glyphs.TryGetValue(key, out Sprite sprite))
            {
                string path = root + folder + prefix + name;
                sprite = Resources.Load<Sprite>(path);
                Glyphs.Add(key, sprite);
                if (!sprite) Debug.LogError("Не найден знак интерфейса: " + path);
            }
            return sprite;
        }

        internal static bool IsRound(ArtSurface surface) =>
            surface == ArtSurface.Action || surface == ArtSurface.JoystickTrack || surface == ArtSurface.JoystickKnob ||
            surface == ArtSurface.HudAction || surface == ArtSurface.HudStickTrack || surface == ArtSurface.HudStickKnob || surface == ArtSurface.CraftDial || surface == ArtSurface.BuildDial || surface == ArtSurface.StationDial || surface == ArtSurface.SystemDial;

        internal static void StyleImage(Image image, ArtSurface surface, ArtState state = ArtState.Normal)
        {
            image.overrideSprite = null;
            image.sprite = Sprite(surface, state);
            image.type = IsRound(surface)
                ? Image.Type.Simple : Image.Type.Sliced;
            image.preserveAspect = image.type == Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = Color.white;
        }

        internal static void StyleSelectable(Selectable control, Image image, ArtSurface surface, bool selected = false)
        {
            control.transition = Selectable.Transition.None;
            StyleImage(image, surface, State(true, selected));
            control.targetGraphic = image;
            control.spriteState = new SpriteState
            {
                highlightedSprite = Sprite(surface, ArtState.Active),
                pressedSprite = Sprite(surface, ArtState.Pressed),
                selectedSprite = Sprite(surface, ArtState.Active),
                disabledSprite = Sprite(surface, ArtState.Disabled)
            };
            control.transition = Selectable.Transition.SpriteSwap;
            image.CrossFadeColor(Color.white, 0f, true, true);
        }

        internal static void StyleIcon(Image image, string icon, Color color)
        {
            image.sprite = NavigationGlyph(icon);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
        }

        // Fixed source edges are preserved at all sizes. A small screen-space
        // scale keeps both edges visible even on narrow HUD elements.
        internal static void Draw(Rect rect, ArtSurface surface, ArtState state = ArtState.Normal)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            float flash = 0f;
            if ((int)surface < (int)ArtSurface.Panel && surface != ArtSurface.JoystickTrack && surface != ArtSurface.JoystickKnob)
                rect = IslandMotion.Animate(rect, surface, state, out flash);
            DrawStill(rect, surface, state);
            if (flash > 0f) FeedbackSheen(rect, flash);
        }

        internal static void DrawStill(Rect rect, ArtSurface surface, ArtState state = ArtState.Normal)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            Sprite sprite = Sprite(surface, state);
            float horizontalBorder = sprite.border.x + sprite.border.z;
            if (horizontalBorder == 0 || sprite.rect.width == 4f)
            {
                GUI.DrawTexture(rect, sprite.texture, IsRound(surface) ? ScaleMode.ScaleToFit : ScaleMode.StretchToFill, true);
                return;
            }
            int family = (int)surface;
            int index = (int)surface < (int)ArtSurface.Panel ? (int)state : 0;
            GUIStyle frame = Frames[family, index];
            if (frame == null)
            {
                Vector4 border = sprite.border;
                frame = new GUIStyle
                {
                    border = new RectOffset((int)border.x, (int)border.z, (int)border.w, (int)border.y),
                    normal = { background = sprite.texture }
                };
                Frames[family, index] = frame;
            }
            float scale = Mathf.Min(1f, Mathf.Min(rect.width / (horizontalBorder * 1.15f),
                rect.height / sprite.rect.height));
            if (scale >= 1f)
            {
                frame.Draw(rect, GUIContent.none, false, false, false, false);
                return;
            }
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.TRS(new Vector3(rect.x, rect.y, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                frame.Draw(new Rect(0, 0, rect.width / scale, rect.height / scale), GUIContent.none, false, false, false, false);
            }
            finally { GUI.matrix = previous; }
        }

        private static Color32 MaterialColor(ArtSurface surface, ArtState state)
        {
            if (state == ArtState.Disabled) return IslandTheme.Disabled;
            if (surface == ArtSurface.Primary || surface == ArtSurface.MenuPrimary)
                return state == ArtState.Active ? IslandTheme.PrimaryHighlight :
                    state == ArtState.Pressed ? IslandTheme.PrimaryPressed : IslandTheme.Primary;
            if (state == ArtState.Active) return IslandTheme.SecondaryHighlight;
            if (state == ArtState.Pressed) return IslandTheme.SecondaryPressed;
            switch (surface)
            {
                case ArtSurface.Health: case ArtSurface.HudHealth: case ArtSurface.ProgressError:
                case ArtSurface.CraftBlockedFill: case ArtSurface.BuildRiskFill: case ArtSurface.StationBlockedFill:
                    return IslandTheme.Health;
                case ArtSurface.Hunger: case ArtSurface.HudHunger: return IslandTheme.Hunger;
                case ArtSurface.Thirst: case ArtSurface.HudThirst: return IslandTheme.Thirst;
                case ArtSurface.Energy: case ArtSurface.HudEnergy: case ArtSurface.BuildSafeFill: return IslandTheme.Success;
                case ArtSurface.Amber: case ArtSurface.CraftFill: case ArtSurface.StationFill:
                case ArtSurface.SystemFill: return IslandTheme.Accent;
                case ArtSurface.Track: case ArtSurface.HudTrack: case ArtSurface.CraftTrack:
                case ArtSurface.StationTrack: case ArtSurface.BuildTrack: case ArtSurface.SystemTrack:
                    return new Color32(50, 57, 62, 255);
                case ArtSurface.Panel: case ArtSurface.AccessPanel: case ArtSurface.InventoryPanel:
                case ArtSurface.CraftPanel: case ArtSurface.BuildPanel: case ArtSurface.SystemPanel:
                case ArtSurface.StationPanel: case ArtSurface.InventoryDetail: return IslandTheme.Panel;
                case ArtSurface.HudPanel: case ArtSurface.HudHint: case ArtSurface.HudNav:
                case ArtSurface.MenuSecondary: return new Color32(14, 21, 26, 237);
                case ArtSurface.Field: case ArtSurface.AccountField: case ArtSurface.InventoryBadge:
                    return new Color32(10, 14, 18, 252);
                case ArtSurface.CraftPicture: case ArtSurface.CraftUnused: case ArtSurface.CraftEmpty:
                    return new Color32(29, 34, 39, 245);
                case ArtSurface.InventoryEquipment: case ArtSurface.InventorySlot: case ArtSurface.Slot:
                    return new Color32(42, 49, 55, 255);
                case ArtSurface.HudSlot: return new Color32(22, 27, 33, 211);
                case ArtSurface.CraftEnough: case ArtSurface.InventoryTarget: case ArtSurface.Success:
                case ArtSurface.SystemSuccess: case ArtSurface.AccessSuccess: return new Color32(28, 57, 49, 250);
                case ArtSurface.InventoryBlocked: case ArtSurface.CraftMissing: case ArtSurface.Error:
                case ArtSurface.AccessError: case ArtSurface.SystemError: return new Color32(80, 38, 35, 249);
                case ArtSurface.SystemWaiting: case ArtSurface.AccessWaiting:
                case ArtSurface.InventoryLift: return new Color32(74, 52, 29, 247);
                case ArtSurface.HudAction: case ArtSurface.Action: return new Color32(10, 15, 20, 159);
                case ArtSurface.HudStickTrack: case ArtSurface.JoystickTrack: return new Color32(10, 15, 20, 87);
                case ArtSurface.HudStickKnob: case ArtSurface.JoystickKnob: return new Color32(214, 221, 225, 160);
                default: return IslandTheme.Secondary;
            }
        }

        private static readonly Sprite[] Confirmation = new Sprite[2];
        private static readonly Sprite[] Strike = new Sprite[4];

        internal static void DrawStrike(Rect rect, ArtState state)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            int index = (int)state;
            if (!Strike[index]) Strike[index] = MakeSurface(ArtSurface.HudAction, state, strike: true);
            GUI.DrawTexture(rect, Strike[index].texture, ScaleMode.ScaleToFit, true);
        }

        internal static void DrawConfirmation(Rect rect, bool pressed)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            int index = pressed ? 1 : 0;
            if (!Confirmation[index])
                Confirmation[index] = MakeSurface(ArtSurface.HudAction, pressed ? ArtState.Pressed : ArtState.Normal, true);
            GUI.DrawTexture(rect, Confirmation[index].texture, ScaleMode.ScaleToFit, true);
        }

        private static Sprite coastShade;

        internal static Sprite CoastShade()
        {
            if (coastShade) return coastShade;
            // Keep the horizon bright between the wordmark and the game modes.
            const int w = 96, h = 54;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1), v = (float)y / (h - 1);
                float left = Mathf.SmoothStep(0f, .55f, 1f - u * 2f);
                float right = Mathf.SmoothStep(0f, .45f, (u - .61f) / .39f);
                float bottom = Mathf.SmoothStep(0f, .6f, 1f - v * 3f);
                float top = Mathf.SmoothStep(0f, .37f, (v - .62f) / .38f);
                float alpha = 1f - (1f - left - right) * (1f - bottom - top);
                pixels[y * w + x] = new Color32(5, 12, 17, (byte)(255f * alpha));
            }
            var image = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, name = "Coastal light"
            };
            image.SetPixels32(pixels);
            image.Apply(false, true);
            coastShade = UnityEngine.Sprite.Create(image, new Rect(0, 0, w, h), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect);
            coastShade.hideFlags = HideFlags.HideAndDontSave;
            return coastShade;
        }

        private static Sprite MakeSurface(ArtSurface surface, ArtState state, bool confirm = false, bool strike = false)
        {
            bool round = IsRound(surface);
            bool line = Families[(int)surface].StartsWith("Progress/", System.StringComparison.Ordinal)
                || Families[(int)surface].EndsWith("track", System.StringComparison.Ordinal)
                || Families[(int)surface].EndsWith("fill", System.StringComparison.Ordinal)
                || ((int)surface >= (int)ArtSurface.HudHealth && (int)surface <= (int)ArtSurface.HudEnergy);
            bool thumb = surface == ArtSurface.HudAction || surface == ArtSurface.HudStickTrack || surface == ArtSurface.HudStickKnob;
            bool menu = surface == ArtSurface.MenuPrimary || surface == ArtSurface.MenuSecondary ||
                surface == ArtSurface.Primary;
            bool slot = surface == ArtSurface.HudSlot || surface == ArtSurface.InventorySlot ||
                surface == ArtSurface.InventoryEquipment || surface == ArtSurface.Slot;
            bool card = surface == ArtSurface.CraftCard || surface == ArtSurface.BuildCard ||
                surface == ArtSurface.StationCard || surface == ArtSurface.SystemCommand ||
                surface == ArtSurface.InventoryAction || surface == ArtSurface.CraftCommand ||
                surface == ArtSurface.BuildCommand || surface == ArtSurface.StationCommand ||
                surface == ArtSurface.HudNav || surface == ArtSurface.Tab;
            int size = thumb ? 128 : round ? 80 : line ? 4 : menu ? 40 : 16;
            Color32 fill = MaterialColor(surface, state);
            bool selected = state == ArtState.Active && surface != ArtSurface.MenuPrimary && surface != ArtSurface.Primary;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; ++y)
            for (int x = 0; x < size; ++x)
            {
                Color32 pixel = fill;
                if (round)
                {
                    float d = size * .5f - Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * (size * .5f));
                    if (thumb)
                    {
                        bool pressed = state == ArtState.Pressed;
                        bool disabled = state == ArtState.Disabled;
                        bool cap = surface == ArtSurface.HudStickKnob;
                        bool baseRing = surface == ArtSurface.HudStickTrack;
                        pixel = cap ? new Color32(230, 238, 239, (byte)(pressed ? 202 : 130)) :
                            baseRing ? new Color32(8, 15, 20, 53) :
                            disabled ? new Color32(14, 21, 25, 88) :
                            pressed ? new Color32(119, 72, 39, 200) : new Color32(9, 17, 23, 137);
                        if (confirm) pixel = pressed ? new Color32(17, 80, 65, 244) : new Color32(22, 111, 84, 236);
                        // Compass notches cut into the inner edge of the stick ring.
                        float radial = Mathf.Min(Mathf.Abs(x + .5f - size * .5f), Mathf.Abs(y + .5f - size * .5f));
                        float rim = baseRing ? (radial < 1.65f ? 12f : 1.75f) : cap ? 4f : 3.25f;
                        Color32 ink = (pressed || selected) && !cap
                            ? (Color32)IslandTheme.Accent : new Color32(245, 248, 248, (byte)(disabled ? 85 : baseRing ? 119 : 192));
                        if (confirm) ink = new Color32(194, 255, 222, 243);
                        if (strike && !disabled)
                        {
                            // Two short index marks distinguish the primary action by shape.
                            bool marked = radial < 11f && Mathf.Abs(y + .5f - size * .5f) > size * .33f;
                            rim = marked ? 7f : 2.45f;
                            ink = marked || pressed ? (Color32)IslandTheme.Accent : new Color32(245, 242, 229, 220);
                            pixel = pressed ? new Color32(159, 73, 29, 229) : new Color32(14, 19, 23, 185);
                        }
                        if (d < rim + .5f) pixel = Color32.Lerp(pixel, ink, Mathf.Clamp01(rim + .5f - d));
                        if (baseRing && !disabled && y > size * .82f && radial < 14f && d < 4f)
                            pixel = IslandTheme.Accent;
                    }
                    else if (d < 2f) pixel = selected ? (Color32)IslandTheme.Accent : new Color32(198, 208, 211, 132);
                    pixel.a = (byte)(pixel.a * Mathf.Clamp01(d));
                }
                else if (!line)
                {
                    int top = size - 1 - y, right = size - 1 - x;
                    int edge = Mathf.Min(Mathf.Min(x, right), Mathf.Min(y, top));
                    if (menu)
                    {
                        // A matte face with two clipped corners. The cuts sit entirely
                        // inside fixed nine-slice margins, even on a wide phone.
                        bool play = surface != ArtSurface.MenuSecondary;
                        bool pressed = state == ArtState.Pressed;
                        float gloss = (pressed ? top : y) / (size - 1f);
                        pixel = Color32.Lerp(fill, new Color32(255, 242, 210, 255), gloss * (play ? .14f : .048f));
                        int bevel = Mathf.Min(right + top, x + y);
                        if (edge == 0 || bevel == 7)
                            pixel = Color32.Lerp(pixel, new Color32(235, 243, 244, 255), top == 0 ? .27f : .12f);
                        if (y <= 1 && !pressed) pixel = Color32.Lerp(pixel, new Color32(6, 12, 15, 255), .23f);
                        if (selected && x < 3) pixel = IslandTheme.Accent;
                        if (bevel < 7) pixel.a = 0;
                    }
                    else if (slot || card)
                    {
                        if (selected)
                        {
                            pixel = new Color32(75, 52, 36, 250);
                            if (slot ? y < 2 || edge == 0 : x < 3) pixel = IslandTheme.Accent;
                        }
                        else if (state == ArtState.Pressed)
                            pixel = edge == 0 ? (Color32)IslandTheme.Primary : new Color32(88, 62, 42, 249);
                        else if (edge == 0 && state == ArtState.Normal)
                            pixel = Color32.Lerp(fill, new Color32(176, 199, 205, 255), top == 0 ? .26f : .097f);
                        if (right + top < 2 || x + y < 2) pixel.a = 0;
                    }
                    else if (surface == ArtSurface.Field || surface == ArtSurface.AccountField)
                    {
                        if (selected) pixel = new Color32(17, 26, 31, 255);
                        if (y < 2) pixel = selected ? IslandTheme.Accent : IslandTheme.Border;
                    }
                    else if (selected && y < 2) pixel = IslandTheme.Accent;
                    else if (x + top < 2 || y + right < 2) pixel.a = 0;
                }
                pixels[y * size + x] = pixel;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = Families[(int)surface] + Suffixes[(int)state],
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect, round ? Vector4.zero : Vector4.one * (line ? 1f : menu ? 9f : 3f));
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Original 24-unit wayfinding signs. Rasterise once, with mipmaps for small HUD targets.
        private static readonly Dictionary<string, Sprite> Navigation = new Dictionary<string, Sprite>();

        internal static Sprite NavigationGlyph(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Navigation.TryGetValue(name, out var cached) && cached) return cached;
            const int side = 72;
            var pixels = new Color32[side * side];
            void Stroke(float width, params float[] xy)
            {
                for (int i = 2; i < xy.Length; i += 2)
                {
                    Vector2 a = new Vector2(xy[i - 2], xy[i - 1]);
                    Vector2 b = new Vector2(xy[i], xy[i + 1]);
                    Vector2 segment = b - a;
                    float inverse = 1f / Mathf.Max(.001f, segment.sqrMagnitude);
                    int left = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - width) * 3f));
                    int right = Mathf.Min(side, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + width) * 3f));
                    int top = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - width) * 3f));
                    int bottom = Mathf.Min(side, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + width) * 3f));
                    for (int y = top; y < bottom; y++)
                    for (int x = left; x < right; x++)
                    {
                        Vector2 p = new Vector2(x + .5f, y + .5f) / 3f - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p, segment) * inverse);
                        float coverage = Mathf.Clamp01(.5f + 3f * (width * .5f - (p - segment * t).magnitude));
                        int at = (side - y - 1) * side + x;
                        pixels[at] = new Color32(255, 255, 255, (byte)Mathf.Max(pixels[at].a, coverage * 255f));
                    }
                }
            }
            switch (name)
            {
                case "ridge":
                    Stroke(1.7f, 1, 17, 8, 8, 11, 12, 15, 5, 23, 17);
                    Stroke(1.5f, 11, 12, 8, 16); Stroke(1.5f, 5, 20, 19, 20);
                    Stroke(1.3f, 13, 9, 15, 10.5f, 17, 9); break;
                case "advance":
                    Stroke(2.4f, 4, 5, 11, 12, 4, 19);
                    Stroke(2.4f, 12, 5, 19, 12, 12, 19); break;
                case "chevron":
                    Stroke(2, 9, 6, 15, 12, 9, 18); break;
                case "thumb_hit":
                    Stroke(2.4f, 9, 4, 6, 6, 4, 9); Stroke(2.4f, 15, 4, 18, 6, 20, 9);
                    Stroke(2.4f, 4, 15, 6, 18, 9, 20); Stroke(2.4f, 15, 20, 18, 18, 20, 15);
                    Stroke(5, 12, 12, 12, 12); break;
                case "thumb_jump":
                    Stroke(3.1f, 4, 11, 12, 3, 20, 11); Stroke(3.6f, 12, 4, 12, 15);
                    Stroke(2.3f, 7, 20, 17, 20); break;
                case "thumb_run":
                    Stroke(3.2f, 5, 13, 12, 6, 19, 13);
                    Stroke(2.7f, 5, 20, 12, 13, 19, 20); break;
                case "thumb_turn":
                    Stroke(2.6f, 20, 10, 18, 6, 14, 4, 10, 4, 6, 6, 4, 10, 4, 14, 6, 18, 10, 20, 14, 20, 18, 18);
                    Stroke(2.6f, 14, 10, 20.5f, 10, 20.5f, 3.5f); break;
                case "thumb_place":
                    Stroke(3.9f, 3, 12, 9, 18, 21, 5.5f); break;
                case "play":
                    Stroke(2.4f, 6, 3, 21, 12, 6, 21, 6, 3);
                    Stroke(2.8f, 9, 6, 9, 18, 12, 16, 12, 8, 15, 10, 15, 14, 18, 12, 10, 12);
                    break;
                case "network":
                    Stroke(2, 3, 4, 21, 4, 21, 10, 3, 10, 3, 4);
                    Stroke(2, 3, 14, 21, 14, 21, 20, 3, 20, 3, 14);
                    Stroke(2, 6, 7, 8, 7); Stroke(2, 6, 17, 8, 17); break;
                case "lan":
                    Stroke(2, 2, 7, 12, 2, 22, 7, 22, 17, 12, 22, 2, 17, 2, 7, 12, 12, 22, 7);
                    Stroke(2, 12, 12, 12, 22); Stroke(1.7f, 7, 4.5f, 17, 9.5f); break;
                case "settings":
                    Stroke(2, 3, 6, 21, 6); Stroke(2, 3, 12, 21, 12); Stroke(2, 3, 18, 21, 18);
                    Stroke(3.2f, 8, 4, 8, 8); Stroke(3.2f, 16, 10, 16, 14); Stroke(3.2f, 10, 16, 10, 20); break;
                case "person":
                    Stroke(2, 8, 5, 10, 3, 14, 3, 16, 5, 16, 9, 14, 11, 10, 11, 8, 9, 8, 5);
                    Stroke(2, 3, 21, 4, 17, 9, 14, 15, 14, 20, 17, 21, 21); break;
                case "bag":
                    Stroke(2, 4, 20, 4, 9, 7, 5, 17, 5, 20, 9, 20, 20, 18, 22, 6, 22, 4, 20);
                    Stroke(2, 9, 5, 9, 2, 15, 2, 15, 5); Stroke(2, 8, 18, 8, 13, 16, 13, 16, 18); break;
                case "hammer":
                    Stroke(3.4f, 4, 20, 13, 11);
                    Stroke(2, 6, 5, 10, 3, 14, 4, 22, 12, 18, 16, 11, 9, 12, 7, 6, 5); break;
                case "build":
                    Stroke(2, 2, 11, 12, 2, 22, 11); Stroke(2, 5, 10, 5, 21, 19, 21, 19, 10);
                    Stroke(2, 10, 21, 10, 14, 14, 14, 14, 21); break;
                case "map":
                    Stroke(1.9f, 2, 6, 9, 3, 15, 6, 22, 3, 22, 18, 15, 21, 9, 18, 2, 21, 2, 6);
                    Stroke(1.9f, 9, 3, 9, 18); Stroke(1.9f, 15, 6, 15, 21); break;
                case "pause":
                    Stroke(4, 8, 5, 8, 19); Stroke(4, 16, 5, 16, 19); break;
                case "close":
                    Stroke(2.5f, 5, 5, 19, 19); Stroke(2.5f, 19, 5, 5, 19); break;
                default: return Glyph(name);
            }
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, true)
            {
                hideFlags = HideFlags.HideAndDontSave, name = "Island_" + name,
                filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * .5f,
                100f, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Navigation[name] = sprite;
            return sprite;
        }

        internal static void DrawIcon(Rect rect, string icon, Color color) => DrawGlyph(rect, NavigationGlyph(icon), color);
        internal static void DrawReticle(Rect rect, Color color) => DrawGlyph(rect, Glyph("crosshair", "Controls/"), color);
        internal static Sprite HudGlyph(string name) => Glyph(name, "Hud/", "IslandUI/", "hud_");
        internal static void DrawHudIcon(Rect rect, string name, Color color) => DrawGlyph(rect, HudGlyph(name), color);

        internal static Sprite InventoryGlyph(string name) => Glyph(name, "Inventory/", "IslandUI/", "glyph_");
        internal static void DrawInventoryIcon(Rect rect, string name, Color color) => DrawGlyph(rect, InventoryGlyph(name), color);

        internal static Sprite CraftGlyph(string name) => Glyph(name, "Craft/", "IslandUI/", "craft_");
        internal static void DrawCraftIcon(Rect rect, string name, Color color) => DrawGlyph(rect, CraftGlyph(name), color);

        internal static Sprite BuildGlyph(string name) => Glyph(name, "Construction/", "IslandUI/");

        internal static void DrawBuildIcon(Rect rect, string name, Color color) => DrawGlyph(rect, BuildGlyph(name), color);

        internal static Sprite StationGlyph(string name) => Glyph(name, "Stations/", "IslandUI/", "station_");
        internal static void DrawStationIcon(Rect rect, string name, Color color) => DrawGlyph(rect, StationGlyph(name), color);

        internal static Sprite SystemGlyph(string name) => Glyph(name, "SystemUI/", "IslandUI/", "system_");
        internal static void DrawSystemIcon(Rect rect, string name, Color color) => DrawGlyph(rect, SystemGlyph(name), color);

        private static void DrawGlyph(Rect rect, Sprite sprite, Color color)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            if (!sprite) return;
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(rect, sprite.texture, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        internal static Rect RoundAction(Rect rect, string icon, string label, ArtState state)
        {
            if (Event.current.type != EventType.Repaint) return rect;
            rect = IslandMotion.Animate(rect, ArtSurface.Action, state, out float flash);
            DrawRoundStill(rect, icon, label, state);
            if (flash > 0f) FeedbackSheen(rect, flash);
            return rect;
        }

        internal static void DrawRoundStill(Rect rect, string icon, string label, ArtState state)
        {
            DrawStill(rect, ArtSurface.Action, state);
            Color color = Foreground(ArtSurface.Action, state);
            float size = rect.height * .43f;
            DrawIcon(new Rect(rect.center.x - size / 2f, rect.y + rect.height * .19f, size, size), icon, color);
            GameplayHud.Label(new Rect(rect.x + rect.width * .12f, rect.y + rect.height * .62f,
                rect.width * .76f, rect.height * .22f), label, rect.height * .19f, color, emphasis: true);
        }

        private static Sprite feedbackSheen;
        private static bool feedbackLoaded;

        internal static Sprite FeedbackSprite()
        {
            if (!feedbackLoaded)
            {
                feedbackLoaded = true;
                feedbackSheen = Resources.Load<Sprite>("IslandUI/Components/feedback_sheen");
                if (!feedbackSheen) Debug.LogError("Не найден спрайт подсветки интерфейса");
            }
            return feedbackSheen;
        }

        internal static void FeedbackSheen(Rect rect, float strength)
        {
            if (Event.current.type != EventType.Repaint || strength <= 0f || rect.width <= 0f || rect.height <= 0f) return;
            var sprite = FeedbackSprite();
            if (!sprite) return;
            using var fade = new IslandMotion.AlphaScope(strength * .22f);
            float inset = rect.height * .12f;
            GUI.DrawTexture(new Rect(rect.x + inset, rect.y + inset, Mathf.Max(0f, rect.width - 2f * inset),
                rect.height * .17f), sprite.texture, ScaleMode.StretchToFill, true);
        }

        private static Texture2D cooldownAtlas;
        private static bool cooldownLoaded;
        internal const int CooldownSteps = 24;
        internal const int CooldownColumns = 5;
        internal const int CooldownCell = 132;
        internal const int CooldownPadding = 2;

        internal static int CooldownFrame(float remaining) => Mathf.CeilToInt(Mathf.Clamp01(remaining) * CooldownSteps);

        internal static Rect CooldownUV(int frame)
        {
            float atlasSize = CooldownColumns * CooldownCell;
            float size = (CooldownCell - 2 * CooldownPadding) / atlasSize;
            float x = (frame % CooldownColumns * CooldownCell + CooldownPadding) / atlasSize;
            float y = 1f - (frame / CooldownColumns * CooldownCell + CooldownPadding) / atlasSize - size;
            return new Rect(x, y, size, size);
        }

        internal static void Cooldown(Rect rect, float remaining)
        {
            if (Event.current.type != EventType.Repaint || remaining <= 0f) return;
            if (!cooldownLoaded)
            {
                cooldownLoaded = true;
                cooldownAtlas = Resources.Load<Texture2D>("IslandUI/Components/cooldown_atlas");
                if (!cooldownAtlas) Debug.LogError("Не найден атлас перезарядки интерфейса");
            }
            if (cooldownAtlas) GUI.DrawTextureWithTexCoords(rect, cooldownAtlas, CooldownUV(CooldownFrame(remaining)), true);
        }

        internal static void Progress(Rect rect, float fraction, ArtSurface fill = ArtSurface.Amber, bool flowing = false)
        {
            Draw(rect, ArtSurface.Track);
            rect.width *= Mathf.Clamp01(fraction);
            Draw(rect, fill);
            if (flowing && fraction > 0f && fraction < 1f && Event.current.type == EventType.Repaint)
            {
                float width = Mathf.Min(rect.width, rect.height * 5f);
                float phase = Mathf.Repeat(Time.unscaledTime / 1.35f, 1f);
                using var fade = new IslandMotion.AlphaScope(.65f * Mathf.Sin(phase * Mathf.PI));
                var sprite = FeedbackSprite();
                if (sprite) GUI.DrawTexture(new Rect(rect.x + (rect.width - width) * phase,
                    rect.y, width, rect.height), sprite.texture, ScaleMode.StretchToFill, true);
            }
        }

        internal static void CheckRuntimeSurfaceContract()
        {
            var surfaces = System.Enum.GetValues(typeof(ArtSurface));
            if (surfaces.Length != Families.Length)
                throw new System.InvalidOperationException(
                    "Число поверхностей интерфейса не совпадает с каталогом спрайтов");
            var seen = new HashSet<string>();
            for (int i = 0; i < Families.Length; i++)
            {
                if (string.IsNullOrEmpty(Families[i]) || !seen.Add(Families[i]))
                    throw new System.InvalidOperationException("Пустое или повторяющееся семейство поверхности: " + i);
                int states = i < (int)ArtSurface.Panel ? Suffixes.Length : 1;
                for (int s = 0; s < states; s++)
                {
                    if (!Sprite((ArtSurface)i, (ArtState)s))
                        throw new System.InvalidOperationException(
                            "Не найден спрайт игрового экрана: " + (ArtSurface)i);
                }
            }
        }
    }
}
