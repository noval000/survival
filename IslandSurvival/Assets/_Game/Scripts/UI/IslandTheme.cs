using System;
using UnityEngine;
using UnityEngine.UI;

namespace IslandSurvival.UI
{
    // Shared presentation for the canvas menu and the in-game IMGUI screens.
    internal static class IslandTheme
    {
        internal static readonly Color Panel = new Color32(23, 31, 32, 242);
        internal static readonly Color Surface = new Color32(35, 44, 45, 250);
        internal static readonly Color Overlay = new Color32(10, 15, 16, 224);
        internal static readonly Color Border = new Color32(77, 89, 88, 255);
        internal static readonly Color TextColor = new Color32(242, 237, 225, 255);
        internal static readonly Color MutedText = new Color32(183, 194, 187, 255);
        internal static readonly Color Accent = new Color32(229, 181, 116, 255);
        internal static readonly Color Primary = new Color32(132, 79, 41, 255);
        internal static readonly Color PrimaryHighlight = new Color32(151, 92, 48, 255);
        internal static readonly Color PrimaryPressed = new Color32(101, 59, 32, 255);
        internal static readonly Color Secondary = new Color32(49, 61, 61, 255);
        internal static readonly Color SecondaryHighlight = new Color32(65, 81, 80, 255);
        internal static readonly Color SecondaryPressed = new Color32(30, 40, 40, 255);
        internal static readonly Color Disabled = new Color32(73, 78, 76, 255);
        internal static readonly Color Health = new Color32(156, 63, 55, 255);
        internal static readonly Color Hunger = new Color32(135, 83, 34, 255);
        internal static readonly Color Thirst = new Color32(51, 112, 151, 255);
        internal static readonly Color Success = new Color32(68, 110, 56, 255);

        internal const string RegularFontPath = "IslandUI/Fonts/DejaVuSans";
        internal const string BoldFontPath = "IslandUI/Fonts/DejaVuSans-Bold";
        private const int GuiFontSize = 14;
        private static Font regularFont, boldFont;
        private static GUISkin gameSkin;

        internal static Font RegularFont => regularFont ? regularFont : (regularFont = LoadFont(RegularFontPath));
        internal static Font BoldFont => boldFont ? boldFont : (boldFont = LoadFont(BoldFontPath));

        private static Font LoadFont(string resourcePath)
        {
            var font = Resources.Load<Font>(resourcePath);
            if (font) return font;
            Debug.LogError("Не найден шрифт интерфейса: " + resourcePath);
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        internal static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        internal static void StyleText(Text text, int size, bool emphasis = false)
        {
            text.font = emphasis ? BoldFont : RegularFont;
            text.fontStyle = FontStyle.Normal;
            text.fontSize = size;
            text.color = TextColor;
            text.raycastTarget = false;
            text.resizeTextForBestFit = emphasis;
            if (emphasis)
            {
                text.resizeTextMinSize = Mathf.Min(18, size);
                text.resizeTextMaxSize = size;
            }
        }

        internal static void StylePanel(Image image, ArtSurface surface = ArtSurface.Panel)
        {
            IslandArt.StyleImage(image, surface);
        }

        internal static void StyleAction(Selectable control, Image image, bool primary)
        {
            IslandArt.StyleSelectable(control, image, primary ? ArtSurface.Primary : ArtSurface.Secondary);
        }

        internal static void StyleField(InputField field, Image image, ArtSurface surface = ArtSurface.Field)
        {
            IslandArt.StyleSelectable(field, image, surface);
            field.customCaretColor = true;
            field.caretColor = TextColor;
            field.selectionColor = WithAlpha(Accent, .45f);
        }

        internal static GUIStyle CenteredLabel(bool wrap)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = RegularFont,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = wrap,
                normal = { textColor = TextColor }
            };
        }

        internal static GuiScope UseGuiSkin()
        {
            var previous = GUI.skin;
            if (!gameSkin) gameSkin = CreateSkin(previous);
            GUI.skin = gameSkin;
            return new GuiScope(previous);
        }

#if UNITY_EDITOR
        private static GUISkin previewSkin;
        internal static GuiScope UsePreviewSkin()
        {
            var previous = GUI.skin;
            if (!previewSkin) previewSkin = CreateSkin(previous);
            GUI.skin = previewSkin;
            return new GuiScope(previous);
        }
#endif

        // Every OnGUI restores the caller's skin, including early returns.
        internal readonly struct GuiScope : IDisposable
        {
            private readonly GUISkin previous;
            internal GuiScope(GUISkin previous) => this.previous = previous;
            public void Dispose() => GUI.skin = previous;
        }

        private static GUISkin CreateSkin(GUISkin source)
        {
            var skin = UnityEngine.Object.Instantiate(source);
            skin.hideFlags = HideFlags.HideAndDontSave;
            skin.font = RegularFont;
            SetStyle(skin.label, RegularFont, null);
            SetStyle(skin.box, RegularFont, ArtSurface.Panel);
            skin.box.wordWrap = true;
            SetStyle(skin.button, BoldFont, ArtSurface.Secondary);
            skin.button.wordWrap = true;
            SetStyle(skin.textField, RegularFont, ArtSurface.Field);
            SetStyle(skin.textArea, RegularFont, ArtSurface.Field);
            skin.textField.padding = new RectOffset(8, 8, 2, 2);
            skin.textArea.padding = new RectOffset(8, 8, 2, 2);
            SetStyle(skin.horizontalSlider, RegularFont, ArtSurface.Track);
            SetStyle(skin.horizontalSliderThumb, RegularFont, ArtSurface.Secondary);
            SetStyle(skin.verticalScrollbar, RegularFont, ArtSurface.Field);
            SetStyle(skin.verticalScrollbarThumb, RegularFont, ArtSurface.Secondary);
            SetStyle(skin.horizontalScrollbar, RegularFont, ArtSurface.Track);
            SetStyle(skin.horizontalScrollbarThumb, RegularFont, ArtSurface.Secondary);
            skin.settings.cursorColor = TextColor;
            skin.settings.selectionColor = WithAlpha(Accent, .45f);
            return skin;
        }

        private static void SetStyle(GUIStyle style, Font font, ArtSurface? surface)
        {
            style.font = font;
            style.fontStyle = FontStyle.Normal;
            style.fontSize = GuiFontSize;
            if (surface.HasValue)
            {
                Sprite sprite = IslandArt.Sprite(surface.Value);
                Vector4 border = sprite ? sprite.border : Vector4.zero;
                style.border = new RectOffset((int)border.x, (int)border.z, (int)border.w, (int)border.y);
            }
            SetState(style.normal, surface, ArtState.Normal);
            SetState(style.hover, surface, ArtState.Active);
            SetState(style.active, surface, ArtState.Pressed);
            SetState(style.focused, surface, ArtState.Active);
            SetState(style.onNormal, surface, ArtState.Active);
            SetState(style.onHover, surface, ArtState.Active);
            SetState(style.onActive, surface, ArtState.Pressed);
            SetState(style.onFocused, surface, ArtState.Active);
        }

        private static void SetState(GUIStyleState state, ArtSurface? surface, ArtState visual)
        {
            state.background = surface.HasValue ? IslandArt.Texture(surface.Value, visual) : null;
#if UNITY_EDITOR
            state.scaledBackgrounds = Array.Empty<Texture2D>();
#endif
            state.textColor = surface.HasValue ? IslandArt.Foreground(surface.Value, visual) : TextColor;
        }
    }
}
