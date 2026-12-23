using System;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the unified compact-minimalist interface style (R11).
    // The visual acceptance of the style itself runs on the Mac and on devices;
    // like the other release checks, this command validates the deterministic
    // part without touching scenes, Build Settings or saves: the compact metric
    // tokens in IslandTheme.Compact, the floor for primary touch targets and the
    // compact bounds of the large HUD panels. The unified palette and typography
    // (no screen inventing its own colours or fonts) are verified statically by
    // tools/validate_ui_compact_style.py.
    public static class CompactStyleChecks
    {
        [MenuItem("Island Survival/Проверить единый компактный стиль интерфейса")]
        public static void ValidateCompactStyle()
        {
            CheckCompactStyleContract();
            CheckPrimaryTouchTargets();
            CheckCompactPanels();

            EditorUtility.DisplayDialog("Проверка единого компактного стиля интерфейса",
                "Проверены единый компактный стиль: метрики IslandTheme.Compact, порог зоны касания первичных " +
                "действий (вкладки и быстрые слоты) и компактные пределы панелей HUD, строительства и карты. " +
                "Фактическое визуальное восприятие стиля подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }

        internal static bool MeetsTouchTarget(float shortestSide) =>
            shortestSide >= IslandTheme.Compact.MinTouchTarget;

        internal static bool MeetsPrimaryActionTarget(float shortestSide) =>
            shortestSide >= IslandTheme.Compact.MinPrimaryAction;

        internal static bool MeetsReadableFont(float size) =>
            size >= IslandTheme.Compact.MinReadableFont;

        internal static bool MeetsPanelRatio(float widthRatio, float heightRatio) =>
            widthRatio <= IslandTheme.Compact.MaxPanelWidthRatio &&
            heightRatio <= IslandTheme.Compact.MaxPanelHeightRatio;

        internal static bool MeetsCornerRadius(float radius) =>
            radius >= IslandTheme.Compact.MinCornerRadius &&
            radius <= IslandTheme.Compact.MaxCornerRadius;

        // Validates the token values themselves and the boundary behaviour of
        // every helper so a future edit that breaks the compact style fails here.
        internal static void CheckCompactStyleContract()
        {
            if (IslandTheme.Compact.MinTouchTarget < 40f ||
                IslandTheme.Compact.MinPrimaryAction < IslandTheme.Compact.MinTouchTarget)
                throw new InvalidOperationException("Неверный порог зоны касания");
            if (IslandTheme.Compact.MinReadableFont < 10f || IslandTheme.Compact.MinReadableFont > 18f)
                throw new InvalidOperationException("Неверный порог читаемости компактного шрифта");
            if (IslandTheme.Compact.MaxPanelWidthRatio <= .5f || IslandTheme.Compact.MaxPanelWidthRatio >= 1f ||
                IslandTheme.Compact.MaxPanelHeightRatio <= .5f || IslandTheme.Compact.MaxPanelHeightRatio >= 1f)
                throw new InvalidOperationException("Неверный предел компактной панели");
            if (IslandTheme.Compact.MinCornerRadius < 2f ||
                IslandTheme.Compact.MaxCornerRadius < IslandTheme.Compact.MinCornerRadius ||
                IslandTheme.Compact.MaxCornerRadius > 24f)
                throw new InvalidOperationException("Неверный диапазон радиуса скругления");

            if (!MeetsTouchTarget(44f) || MeetsTouchTarget(43.9f) ||
                !MeetsPrimaryActionTarget(52f) || MeetsPrimaryActionTarget(44f) ||
                !MeetsReadableFont(12f) || MeetsReadableFont(11.9f) ||
                !MeetsPanelRatio(.86f, .92f) || MeetsPanelRatio(.87f, .92f) || MeetsPanelRatio(.86f, .93f) ||
                !MeetsCornerRadius(6f) || !MeetsCornerRadius(12f) ||
                MeetsCornerRadius(5.9f) || MeetsCornerRadius(12.1f))
                throw new InvalidOperationException("Неверные границы компактных метрик");
        }

        // Realistic landscape mobile Safe Areas, smallest first. The game is
        // landscape-only, so these are the supported shapes.
        private static Rect[] TargetSafeAreas() => new[]
        {
            new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
            new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
            new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
            new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
            new Rect(0f, 0f, 2796f, 1290f)
        };

        private static void CheckPrimaryTouchTargets()
        {
            foreach (Rect safe in TargetSafeAreas())
            {
                var hud = new GameplayHudLayout(safe);
                for (int i = 0; i < 6; i++)
                    RequireTouch(hud.Tab((HudTab)i), "вкладка HUD", safe);
                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                    for (int i = 0; i < 6; i++)
                        RequireTouch(hud.QuickSlot(i, mirrored, mobile), "быстрый слот", safe);
            }
        }

        private static void RequireTouch(Rect rect, string label, Rect safe)
        {
            float shortest = Mathf.Min(rect.width, rect.height);
            if (rect.width <= 0f || rect.height <= 0f ||
                shortest < IslandTheme.Compact.MinTouchTarget)
                throw new InvalidOperationException(
                    $"{label} меньше порога зоны касания на {safe.width}x{safe.height}: {shortest:F1}px");
        }

        private static void CheckCompactPanels()
        {
            foreach (Rect safe in TargetSafeAreas())
            {
                var hud = new GameplayHudLayout(safe);
                RequirePanel(hud.Vitals, "панель характеристик", safe);
                RequirePanel(hud.Network, "панель сети", safe);
                RequirePanel(hud.ClaimStatus, "статус дома", safe);

                var build = new ConstructionHudLayout(hud);
                RequirePanel(build.LeftPanel, "панель строительства слева", safe);
                RequirePanel(build.RightPanel, "панель строительства справа", safe);
                RequirePanel(build.Target, "цель строительства", safe);
                RequirePanel(build.Pickup, "подбор", safe);

                var map = new GameplayMapLayout(safe);
                RequirePanel(map.Frame, "карта", safe);
            }
        }

        private static void RequirePanel(Rect rect, string label, Rect safe)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            float widthRatio = rect.width / safe.width;
            float heightRatio = rect.height / safe.height;
            if (!MeetsPanelRatio(widthRatio, heightRatio))
                throw new InvalidOperationException(
                    $"{label} выходит за компактный предел на {safe.width}x{safe.height}: " +
                    $"{widthRatio:F2}x{heightRatio:F2}");
        }
    }
}
