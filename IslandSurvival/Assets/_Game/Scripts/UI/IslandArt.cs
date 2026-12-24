using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace IslandSurvival.UI
{
    internal enum ArtState { Normal, Pressed, Active, Disabled }
    internal enum ArtSurface { Primary, Secondary, Tab, Field, Slot, Card, Action, JoystickTrack, JoystickKnob,
        MenuPrimary, MenuSecondary, AccountField, HudAction, HudStickTrack, HudStickKnob, HudNav, HudSlot, InventorySlot, InventoryEquipment, InventoryAction, CraftCard, CraftCommand, CraftDial, BuildCard, BuildCommand, BuildDial, StationCard, StationCommand, StationDial, SystemCommand, SystemDial, Panel, Notice, Success, Error, Track, Amber, Health, Hunger, Thirst, Energy, ProgressError, AccessPanel, AccessInfo, AccessWaiting, AccessSuccess, AccessOffline, AccessError, HudPanel, HudHint, HudTrack, HudHealth, HudHunger, HudThirst, HudEnergy, InventoryPanel, InventoryDetail, InventoryBadge, InventoryLift, InventoryTarget, InventoryBlocked, CraftPanel, CraftPicture, CraftEnough, CraftMissing, CraftUnused, CraftEmpty, CraftTrack, CraftFill, CraftBlockedFill, BuildPanel, BuildTrack, BuildSafeFill, BuildRiskFill, StationPanel, StationTrack, StationFill, StationBlockedFill, SystemPanel, SystemTrack, SystemFill, SystemInfo, SystemWaiting, SystemSuccess, SystemOffline, SystemError }

    // Both UI renderers share the imported, full-rect sprites. The caches contain
    // only resources requested by a screen and live for the duration of the session.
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
        private static readonly bool[,] Loaded = new bool[Families.Length, Suffixes.Length];
        private static readonly GUIStyle[,] Frames = new GUIStyle[Families.Length, Suffixes.Length];
        private static readonly Dictionary<(string, string, string, string), Sprite> Glyphs =
            new Dictionary<(string, string, string, string), Sprite>();

        internal static ArtState State(bool enabled, bool active = false, bool pressed = false) =>
            !enabled ? ArtState.Disabled : pressed ? ArtState.Pressed : active ? ArtState.Active : ArtState.Normal;

        internal static Color Foreground(ArtSurface surface, ArtState state)
        {
            if (state == ArtState.Disabled) return new Color32(154, 167, 160, 255);
            if ((surface == ArtSurface.Primary || surface == ArtSurface.MenuPrimary) && (state == ArtState.Normal || state == ArtState.Active))
                return new Color32(27, 33, 29, 255);
            return state == ArtState.Active ? IslandTheme.Accent : IslandTheme.TextColor;
        }

        internal static Sprite Sprite(ArtSurface surface, ArtState state = ArtState.Normal)
        {
            int family = (int)surface;
            int index = (int)surface < (int)ArtSurface.Panel ? (int)state : 0;
            if (!Loaded[family, index])
            {
                Loaded[family, index] = true;
                string familyPath = Families[family];
                string prefix = familyPath.StartsWith("Menu/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Access/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Hud/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Inventory/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Craft/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Construction/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("Stations/", System.StringComparison.Ordinal) ||
                    familyPath.StartsWith("SystemUI/", System.StringComparison.Ordinal) ? "IslandUI/" : Root;
                string path = prefix + familyPath + ((int)surface < (int)ArtSurface.Panel ? Suffixes[index] : "");
                Sprites[family, index] = Resources.Load<Sprite>(path);
                if (!Sprites[family, index]) Debug.LogError("Не найден спрайт интерфейса: " + path);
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
            image.pixelsPerUnitMultiplier = 2f;
            image.color = IsRound(surface) ? new Color(1f, 1f, 1f, .62f) :
                surface == ArtSurface.Panel || surface == ArtSurface.AccessPanel ? new Color(1f, 1f, 1f, .78f) : Color.white;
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
            image.sprite = Glyph(icon);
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
            // R30: the runtime game screens now draw their authored textured
            // surfaces (normal/pressed/active/disabled) instead of flat rounded
            // placeholders. The flat path below remains only as a fallback so a
            // missing sprite can never leave a control invisible.
            Sprite sprite = Sprite(surface, state);
            if (!sprite)
            {
                DrawFlatSurface(rect, surface, state);
                return;
            }
            float horizontalBorder = sprite.border.x + sprite.border.z;
            if (horizontalBorder == 0)
            {
                GUI.DrawTexture(rect, sprite.texture, ScaleMode.ScaleToFit, true);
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

        // Minimal flat rounded rectangle used only when an authored surface
        // sprite is unavailable, so a control stays visible as a last resort.
        private static void DrawFlatSurface(Rect rect, ArtSurface surface, ArtState state)
        {
            bool selected = state == ArtState.Active || state == ArtState.Pressed;
            float radius = Mathf.Clamp(Mathf.Min(rect.width, rect.height) * .075f, 2f, 12f);
            Color fill = selected ? new Color32(47, 28, 8, 201) :
                new Color32(5, 6, 8, (byte)(surface == ArtSurface.HudNav ? 146 : 195));
            Color edge = selected ? IslandTheme.Accent : new Color(1f, 1f, 1f, .14f);
            if (surface == ArtSurface.HudNav || surface == ArtSurface.HudAction || surface == ArtSurface.HudStickTrack || surface == ArtSurface.HudStickKnob)
            {
                bool circle = rect.width < rect.height * 1.6f;
                rect = IslandMotion.Scale(rect, circle ? .83f : .96f);
                if (circle) radius = Mathf.Min(rect.height, rect.width) * .5f;
                if (surface == ArtSurface.HudStickTrack) fill = new Color(0, 0, 0, .13f);
                if (surface == ArtSurface.HudStickKnob) fill = new Color(1, 1, 1, .28f);
                if (surface == ArtSurface.HudAction && !selected) fill = new Color(0, 0, 0, .34f);
            }
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, edge, selected ? 2f : 1f, radius);
        }

        internal static void DrawIcon(Rect rect, string icon, Color color) => DrawGlyph(rect, Glyph(icon), color);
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
            using var fade = new IslandMotion.AlphaScope(strength);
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

        // R30: the runtime now renders every gameplay surface through its
        // authored sprite. This guards the single mapping that DrawStill relies
        // on, so no surface can silently fall back to the flat placeholder.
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
