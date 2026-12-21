using System;
using System.Collections.Generic;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IslandSurvival.Editor
{
    public static class IslandThemeChecks
    {
        [MenuItem("Island Survival/Проверить дизайн-систему")]
        public static void CheckTheme()
        {
            CheckFont(IslandTheme.RegularFontPath, IslandTheme.RegularFont);
            CheckFont(IslandTheme.BoldFontPath, IslandTheme.BoldFont);
            CheckContrast(IslandTheme.Panel);
            CheckContrast(IslandTheme.Surface);
            CheckSprites();
            CheckCooldown();

            var root = new GameObject("Проверка оформления", typeof(RectTransform), typeof(Image), typeof(IslandButton));
            var labelObject = new GameObject("Подпись", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(root.transform, false);
            var iconObject = new GameObject("Пиктограмма", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(root.transform, false);
            var fieldObject = new GameObject("Поле", typeof(RectTransform), typeof(Image), typeof(InputField));
            try
            {
                var hit = root.GetComponent<Image>();
                var button = root.GetComponent<IslandButton>();
                var label = labelObject.GetComponent<Text>();
                var icon = iconObject.GetComponent<Image>();
                IslandArt.StyleIcon(icon, "play", IslandTheme.TextColor);
                IslandTheme.StyleText(label, 40, true);
                if (label.font != IslandTheme.BoldFont || !label.resizeTextForBestFit || label.raycastTarget || icon.raycastTarget || !icon.sprite)
                    throw new InvalidOperationException("Некорректная подпись или пиктограмма кнопки");

                int invocations = 0;
                button.onClick.AddListener(() => invocations++);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                button.interactable = false;
                button.ApplyArt(label, ArtSurface.Primary, glyph: icon);
                var image = button.targetGraphic as Image;
                if (!image || image == hit || image.raycastTarget || !hit.raycastTarget ||
                    hit.color.a != 0f || hit.rectTransform.localScale != Vector3.one)
                    throw new InvalidOperationException("Анимация изменила область нажатия кнопки");
                CheckButton(button, image, ArtSurface.Primary, ArtState.Normal);
                CheckVisibleState(image, label, icon, ArtSurface.Primary, ArtState.Disabled);
                button.OnPointerClick(pointer);
                if (button.interactable || invocations != 0)
                    throw new InvalidOperationException("Оформление активировало недоступную кнопку");

                button.interactable = true;
                button.OnPointerUp(pointer);
                CheckVisibleState(image, label, icon, ArtSurface.Primary, ArtState.Normal);
                button.OnPointerDown(pointer);
                CheckVisibleState(image, label, icon, ArtSurface.Primary, ArtState.Pressed);
                if ((!Application.isPlaying && Mathf.Abs(image.rectTransform.localScale.x - IslandMotion.PressScale) > .001f) ||
                    hit.rectTransform.localScale != Vector3.one)
                    throw new InvalidOperationException("Масштаб нажатия должен менять только графику");
                button.OnPointerUp(pointer);
                button.OnPointerClick(pointer);
                if (invocations != 1)
                    throw new InvalidOperationException("Оформление изменило обработчик кнопки");

                button.ApplyArt(label, ArtSurface.Tab, true, icon);
                CheckButton(button, image, ArtSurface.Tab, ArtState.Active);
                CheckVisibleState(image, label, icon, ArtSurface.Tab, ArtState.Active);
                button.ApplyArt(label, ArtSurface.Secondary, glyph: icon);
                CheckVisibleState(image, label, icon, ArtSurface.Secondary, ArtState.Normal);
                IslandTheme.StyleText(label, 26);
                if (label.font != IslandTheme.RegularFont || label.resizeTextForBestFit)
                    throw new InvalidOperationException("Обычный текст использует неверный шрифт");

                var field = fieldObject.GetComponent<InputField>();
                var fieldImage = fieldObject.GetComponent<Image>();
                field.contentType = InputField.ContentType.Password;
                field.interactable = false;
                IslandTheme.StyleField(field, fieldImage);
                if (field.interactable || field.contentType != InputField.ContentType.Password ||
                    field.targetGraphic != fieldImage || field.spriteState.disabledSprite != IslandArt.Sprite(ArtSurface.Field, ArtState.Disabled) ||
                    field.spriteState.selectedSprite != IslandArt.Sprite(ArtSurface.Field, ArtState.Active))
                    throw new InvalidOperationException("Оформление изменило настройки поля ввода");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fieldObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("Проверка дизайн-системы завершена: шрифты, спрайты, состояния, обработчики и атлас перезарядки.");
        }

        private static void CheckSprites()
        {
            foreach (ArtSurface surface in Enum.GetValues(typeof(ArtSurface)))
            {
                bool interactive = (int)surface < (int)ArtSurface.Panel;
                var distinct = new HashSet<Sprite>();
                foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                {
                    var sprite = IslandArt.Sprite(surface, state);
                    if (!sprite || !sprite.texture || sprite.texture.mipmapCount != 1 || sprite.texture.isReadable)
                        throw new InvalidOperationException("Некорректный импорт поверхности: " + surface + " / " + state);
                    distinct.Add(sprite);
                    bool round = surface == ArtSurface.Action || surface == ArtSurface.JoystickTrack || surface == ArtSurface.JoystickKnob;
                    if (round ? sprite.border != Vector4.zero || sprite.rect.width != sprite.rect.height : sprite.border.x <= 0f)
                        throw new InvalidOperationException("Неверные края поверхности: " + surface);
                }
                if (distinct.Count != (interactive ? 4 : 1))
                    throw new InvalidOperationException("Состояния используют одинаковые спрайты: " + surface);
            }
            if (IslandArt.State(false, true, true) != ArtState.Disabled || IslandArt.State(true, true, true) != ArtState.Pressed ||
                IslandArt.State(true, true) != ArtState.Active || IslandArt.State(true) != ArtState.Normal)
                throw new InvalidOperationException("Неверный приоритет состояний интерфейса");
        }

        private static void CheckCooldown()
        {
            var atlas = Resources.Load<Texture2D>("IslandUI/Components/cooldown_atlas");
            int size = IslandArt.CooldownColumns * IslandArt.CooldownCell;
            if (!atlas || atlas.width != size || atlas.height != size || atlas.isReadable || atlas.mipmapCount != 1)
                throw new InvalidOperationException("Не импортирован атлас перезарядки");
            var frames = new List<Rect>();
            for (int i = 0; i <= IslandArt.CooldownSteps; i++)
            {
                Rect uv = IslandArt.CooldownUV(i);
                if (uv.xMin < 0f || uv.yMin < 0f || uv.xMax > 1f || uv.yMax > 1f ||
                    frames.Exists(other => other.Overlaps(uv)))
                    throw new InvalidOperationException("Кадры атласа перекрываются или выходят за границы");
                frames.Add(uv);
                if (IslandArt.CooldownFrame((i - .5f) / IslandArt.CooldownSteps) != i)
                    throw new InvalidOperationException("Неверный кадр остатка перезарядки");
            }
        }

        private static void CheckButton(Button button, Image image, ArtSurface surface, ArtState normal)
        {
            SpriteState sprites = button.spriteState;
            if (button.targetGraphic != image || image.type != Image.Type.Sliced || image.sprite != IslandArt.Sprite(surface, normal) ||
                button.transition != Selectable.Transition.SpriteSwap || sprites.highlightedSprite != IslandArt.Sprite(surface, ArtState.Active) ||
                sprites.pressedSprite != IslandArt.Sprite(surface, ArtState.Pressed) ||
                sprites.selectedSprite != IslandArt.Sprite(surface, ArtState.Active) || sprites.disabledSprite != IslandArt.Sprite(surface, ArtState.Disabled))
                throw new InvalidOperationException("Состояния кнопки визуально не различаются");
        }

        private static void CheckVisibleState(Image image, Text label, Image icon, ArtSurface surface, ArtState state)
        {
            if (image.overrideSprite != IslandArt.Sprite(surface, state) || label.color != IslandArt.Foreground(surface, state) || icon.color != label.color)
                throw new InvalidOperationException("Спрайт и подпись не соответствуют состоянию: " + state);
        }

        private static void CheckFont(string path, Font font)
        {
            var asset = Resources.Load<Font>(path);
            if (!asset || asset != font || !asset.dynamic)
                throw new InvalidOperationException("Не импортирован динамический шрифт: " + path);
            const string symbols = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789•…°−×‹›✓№₽–—·«»";
            foreach (char symbol in symbols)
                if (!font.HasCharacter(symbol))
                    throw new InvalidOperationException($"В шрифте {path} отсутствует символ {symbol}");
        }

        private static void CheckContrast(Color background)
        {
            float ratio = (Luminance(IslandTheme.TextColor) + .05f) / (Luminance(background) + .05f);
            if (ratio < 4.5f)
                throw new InvalidOperationException("Недостаточный контраст текста: " + ratio);
        }

        private static float Luminance(Color color)
        {
            Color linear = color.linear;
            return .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
        }
    }
}
