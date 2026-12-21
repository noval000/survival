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
        internal static readonly Color TextColor = new Color32(244, 240, 230, 255);
        internal static readonly Color MutedText = new Color32(184, 195, 190, 255);
        internal static readonly Color Accent = new Color32(205, 159, 97, 255);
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
        private static Sprite canvasFrame;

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

        internal static void StylePanel(Image image)
        {
            if (!canvasFrame)
            {
                Texture2D texture = Frame(Color.white, new Color32(190, 204, 201, 255));
                canvasFrame = Sprite.Create(texture, new Rect(0, 0, 3, 3), new Vector2(.5f, .5f),
                    100f, 0, SpriteMeshType.FullRect, Vector4.one);
                canvasFrame.hideFlags = HideFlags.HideAndDontSave;
            }
            image.sprite = canvasFrame;
            image.type = Image.Type.Sliced;
        }

        internal static void StyleAction(Selectable control, Image image, bool primary)
        {
            StyleSelectable(control, image, primary ? Primary : Secondary,
                primary ? PrimaryHighlight : SecondaryHighlight,
                primary ? PrimaryPressed : SecondaryPressed);
        }

        internal static void StyleField(InputField field, Image image)
        {
            StyleSelectable(field, image, Surface, SecondaryHighlight, Secondary);
            field.customCaretColor = true;
            field.caretColor = TextColor;
            field.selectionColor = WithAlpha(Accent, .45f);
        }

        private static void StyleSelectable(Selectable control, Image image, Color normal, Color highlight, Color pressed)
        {
            StylePanel(image);
            image.color = Color.white;
            control.targetGraphic = image;
            control.transition = Selectable.Transition.ColorTint;
            control.colors = new ColorBlock
            {
                normalColor = normal,
                highlightedColor = highlight,
                pressedColor = pressed,
                selectedColor = highlight,
                disabledColor = Disabled,
                colorMultiplier = 1f,
                fadeDuration = .08f
            };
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
            var panel = Frame(Panel, Border);
            var button = Frame(Secondary, Border);
            var hover = Frame(SecondaryHighlight, Accent);
            var pressed = Frame(PrimaryPressed, Accent);
            var field = Frame(Surface, Border);
            var focusedField = Frame(Surface, Accent);
            var track = Frame(Panel, Border);
            var thumb = Frame(Primary, Accent);

            SetStyle(skin.label, RegularFont, null, null, null);
            SetStyle(skin.box, RegularFont, panel, panel, panel);
            skin.box.wordWrap = true;
            SetStyle(skin.button, BoldFont, button, hover, pressed);
            skin.button.wordWrap = true;
            SetStyle(skin.textField, RegularFont, field, focusedField, focusedField);
            SetStyle(skin.textArea, RegularFont, field, focusedField, focusedField);
            SetStyle(skin.horizontalSlider, RegularFont, track, track, track);
            SetStyle(skin.horizontalSliderThumb, RegularFont, thumb, hover, pressed);
            SetStyle(skin.verticalScrollbar, RegularFont, track, track, track);
            SetStyle(skin.verticalScrollbarThumb, RegularFont, thumb, hover, pressed);
            SetStyle(skin.horizontalScrollbar, RegularFont, track, track, track);
            SetStyle(skin.horizontalScrollbarThumb, RegularFont, thumb, hover, pressed);
            skin.settings.cursorColor = TextColor;
            skin.settings.selectionColor = WithAlpha(Accent, .45f);
            return skin;
        }

        private static void SetStyle(GUIStyle style, Font font, Texture2D normal, Texture2D hover, Texture2D pressed)
        {
            style.font = font;
            style.fontStyle = FontStyle.Normal;
            style.fontSize = GuiFontSize;
            style.border = new RectOffset(1, 1, 1, 1);
            SetState(style.normal, normal);
            SetState(style.hover, hover);
            SetState(style.active, pressed);
            SetState(style.focused, hover);
            SetState(style.onNormal, hover);
            SetState(style.onHover, hover);
            SetState(style.onActive, pressed);
            SetState(style.onFocused, hover);
        }

        private static void SetState(GUIStyleState state, Texture2D texture)
        {
            state.background = texture;
            state.textColor = TextColor;
        }

        private static Texture2D Frame(Color fill, Color border)
        {
            var texture = new Texture2D(3, 3, TextureFormat.RGBA32, false)
            {
                name = "Island theme frame",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(new[] { border, border, border, border, fill, border, border, border, border });
            texture.Apply(false);
            return texture;
        }
    }
}
