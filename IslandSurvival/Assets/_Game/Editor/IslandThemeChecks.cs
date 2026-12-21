using System;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;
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
            CheckContrast(IslandTheme.Health);
            CheckContrast(IslandTheme.Hunger);
            CheckContrast(IslandTheme.Thirst);
            CheckContrast(IslandTheme.Success);

            var root = new GameObject("Проверка оформления", typeof(RectTransform), typeof(Image), typeof(Button));
            var labelObject = new GameObject("Подпись", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(root.transform, false);
            try
            {
                var image = root.GetComponent<Image>();
                var button = root.GetComponent<Button>();
                var label = labelObject.GetComponent<Text>();
                int invocations = 0;
                button.onClick.AddListener(() => invocations++);
                button.interactable = false;
                IslandTheme.StyleAction(button, image, true);
                IslandTheme.StyleText(label, 40, true);
                CheckButton(button, image, IslandTheme.Primary);
                if (button.interactable || label.font != IslandTheme.BoldFont || !label.resizeTextForBestFit || label.raycastTarget)
                    throw new InvalidOperationException("Оформление изменило доступность кнопки или настройки подписи");
                button.interactable = true;
                IslandTheme.StyleAction(button, image, false);
                CheckButton(button, image, IslandTheme.Secondary);
                IslandTheme.StyleText(label, 26);
                if (label.font != IslandTheme.RegularFont || label.resizeTextForBestFit)
                    throw new InvalidOperationException("Обычный текст использует неверный шрифт");
                button.onClick.Invoke();
                if (invocations != 1)
                    throw new InvalidOperationException("Оформление изменило обработчик кнопки");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("Проверка дизайн-системы завершена: шрифты, палитра и оформление кнопок.");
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

        private static void CheckButton(Button button, Image image, Color normal)
        {
            ColorBlock colors = button.colors;
            if (button.targetGraphic != image || image.type != Image.Type.Sliced || !image.sprite ||
                button.transition != Selectable.Transition.ColorTint || colors.normalColor != normal ||
                colors.normalColor == colors.pressedColor || colors.normalColor == colors.highlightedColor ||
                colors.normalColor == colors.disabledColor || colors.pressedColor == colors.highlightedColor)
                throw new InvalidOperationException("Состояния кнопки визуально не различаются");
            CheckContrast(colors.normalColor);
            CheckContrast(colors.highlightedColor);
            CheckContrast(colors.pressedColor);
            CheckContrast(colors.selectedColor);
            CheckContrast(colors.disabledColor);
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
