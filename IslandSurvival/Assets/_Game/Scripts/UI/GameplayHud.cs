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
        internal Rect CoastMap => new Rect(Vitals.x, Vitals.yMax + Gap, Unit * .155f, Unit * .155f);
        private float TabHeight => Unit * .082f;
        internal Rect Tab(HudTab tab)
        {
            // Keep the backpack and crafting within the outer thumb's reach.
            // Every tab has one square target, regardless of caption length.
            int index = tab == HudTab.Pause ? 1 : tab == HudTab.Inventory ? 2 :
                tab == HudTab.Craft ? 3 : tab == HudTab.Build ? 4 : tab == HudTab.Map ? 5 : 6;
            return new Rect(Safe.xMax - index * (TabHeight + Gap), Safe.yMin + Gap, TabHeight, TabHeight);
        }

        // R16: the side display panels (vitals, network, claim status) are
        // reduced so they take less of the world view, while the touch targets
        // (tabs, quick slots) and readable captions stay untouched.
        internal Rect Vitals => new Rect(Safe.xMin + Gap, Tab(HudTab.Inventory).yMax + Gap,
            Mathf.Min(Safe.width * .32f, Unit * .356f), Unit * .219f);
        internal Rect MiniMap => MapInset(MobileControls.TouchInput);
        // R15: the map has a single tappable entry — the «Карта» tab. The
        // minimap stays a read-only display, so no duplicate button opens it.
        internal bool MapHit(Vector2 point) => Tab(HudTab.Map).Contains(point);
        internal Rect Network => new Rect(Safe.xMax - Gap - Mathf.Min(Safe.width * .32f, Unit * .62f),
            Tab(HudTab.Inventory).yMax + Gap, Mathf.Min(Safe.width * .32f, Unit * .62f), Unit * .09f);
        internal Rect ClaimStatus => new Rect(CoastMap.xMax + Gap, CoastMap.y,
            Mathf.Min(Safe.width * .29f, Unit * .49f), Unit * .115f);

        // Centre the compass between the left gauges and the full navigation cluster.
        internal Rect Compass
        {
            get
            {
                float half = Mathf.Min(Unit * .295f, Tab(HudTab.Maintenance).xMin - Gap - Safe.center.x);
                return new Rect(Safe.center.x - half, Safe.yMin + Gap, half * 2f, Unit * .067f);
            }
        }

        internal Rect MapInset(bool mobile)
        {
            if (!mobile) return CoastMap;
            return new Rect(Safe.xMin + Gap, CompactVitals(false, true).yMax + Gap, Unit * .151f, Unit * .151f);
        }

        internal Rect StationAction(int index, bool mobile = false, bool mirrored = false)
        {
            return new Rect(Safe.xMin + Safe.width * .61f,
                Safe.yMin + Safe.height * (.23f + index * .067f), Safe.width * .174f, Safe.height * .061f);
        }

        // Use the same packing for drawing, hit testing, queue and survival readouts.
        private Rect QuickbarBounds(bool mirrored, bool mobile, out int columns, out float cell)
        {
            // Even a mirrored joystick at 140% stays outside this centred belt.
            columns = 6;
            float margin = mobile ? Unit * .416f : Gap;
            cell = Mathf.Min(Unit * .097f, (Safe.width - 2f * margin - (columns - 1) * Gap) / columns);
            float width = columns * cell + (columns - 1) * Gap;
            return new Rect(Safe.center.x - width * .5f, Safe.yMax - Gap - cell, width, cell);
        }

        internal Rect Quickbar(bool mirrored, bool mobile) => QuickbarBounds(mirrored, mobile, out _, out _);

        internal Rect QuickSlot(int index, bool mirrored, bool mobile)
        {
            Rect row = QuickbarBounds(mirrored, mobile, out int columns, out float cell);
            return new Rect(row.x + index % columns * (cell + Gap), row.y + index / columns * (cell + Gap), cell, cell);
        }

        internal Rect EquippedLabel(bool mirrored, bool mobile)
        {
            Rect row = Quickbar(mirrored, mobile);
            return new Rect(row.x, row.y - Gap - Unit * .047f, row.width, Unit * .047f);
        }

        internal Rect QueueReadout(bool mirrored, bool mobile)
        {
            Rect label = EquippedLabel(mirrored, mobile);
            return new Rect(label.x, label.y - Gap - Unit * .052f, label.width, Unit * .052f);
        }

        internal Rect CompactVitals(bool mirrored, bool mobile) =>
            new Rect(Safe.xMin + Gap, Safe.yMin + Gap, Mathf.Min(Safe.width * .303f, Unit * .47f), Unit * .073f);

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
                CheckDisjoint(layout.CompactVitals(false, true), layout.Compass);
                CheckDisjoint(layout.CompactVitals(false, true), layout.MapInset(true));
                CheckDisjoint(layout.MapInset(true), layout.ClaimStatus);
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
                    Rect queue = layout.QueueReadout(mirrored, mobile);
                    CheckContained(queue);
                    CheckDisjoint(label, queue);
                    CheckDisjoint(row, queue);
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
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint, controls.Rotate })
                        {
                            Rect gui = MobileControls.ToGuiSafeArea(control, screenHeight);
                            foreach (Rect rect in new[] { row, label, compact, queue, layout.Vitals, layout.MapInset(true), layout.Network, layout.ClaimStatus })
                                CheckDisjoint(rect, gui);
                            for (int i = 0; i < 3; i++)
                                CheckDisjoint(layout.StationAction(i, true, mirrored), gui);
                        }
                    }
                }
            }
        }

        // R13: the centre of the screen belongs to the game world. Only the
        // reticle and its contextual target hint may appear there; every
        // permanent control (tabs, vitals, network, minimap, claim status,
        // quickbar and the mobile action/joystick zones) must stay outside the
        // central aim band. The reticle and the context hint are preserved
        // inside the Safe Area. Actual on-screen feel still needs Play Mode on
        // the Mac and on devices.
        internal static void CheckCenterScreenFree()
        {
            void RequireContained(Rect rect, Rect safe, string label)
            {
                if (rect.width <= 0f || rect.height <= 0f ||
                    rect.xMin < safe.xMin - .01f || rect.yMin < safe.yMin - .01f ||
                    rect.xMax > safe.xMax + .01f || rect.yMax > safe.yMax + .01f)
                    throw new System.InvalidOperationException(label + " выходит за безопасную область");
            }
            void RequireClear(Rect control, Rect clear, Rect safe)
            {
                if (control.Overlaps(clear))
                    throw new System.InvalidOperationException(
                        "Постоянный элемент HUD занимает центр экрана на " + safe.width + "x" + safe.height);
            }

            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            {
                var layout = new GameplayHudLayout(safe);
                float unit = layout.Unit;
                float gap = Mathf.Max(2f, unit * .006f);
                float length = Mathf.Max(3f, unit * .012f);
                float reticle = (gap + length) * 2.56f;
                float hintWidth = Mathf.Min(safe.width * .32f, unit * .48f);
                float hintHeight = unit * .077f;

                // Reticle and context hint, matching ResourceGatherer.OnGUI.
                Rect reticleRect = new Rect(safe.center.x - reticle * .5f,
                    safe.center.y - reticle * .5f, reticle, reticle);
                Rect hintRect = MobileControls.FitRectToArea(new Rect(safe.center.x - hintWidth * .5f,
                    safe.center.y + gap + length + layout.Gap, hintWidth, hintHeight), safe);
                RequireContained(reticleRect, safe, "прицел");
                RequireContained(hintRect, safe, "контекстная подсказка");

                // The central aim band (reticle plus hint) stays clear of
                // permanent controls.
                Rect clear = Rect.MinMaxRect(safe.center.x - hintWidth * .5f,
                    safe.center.y - reticle * .5f, safe.center.x + hintWidth * .5f, hintRect.yMax);

                foreach (Rect permanent in new[]
                {
                    layout.Vitals, layout.Network, layout.ClaimStatus, layout.MiniMap,
                    layout.Tab(HudTab.Inventory), layout.Tab(HudTab.Craft), layout.Tab(HudTab.Build),
                    layout.Tab(HudTab.Maintenance), layout.Tab(HudTab.Map), layout.Tab(HudTab.Pause)
                })
                    RequireClear(permanent, clear, safe);

                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                {
                    RequireClear(layout.Quickbar(mirrored, mobile), clear, safe);
                    RequireClear(layout.EquippedLabel(mirrored, mobile), clear, safe);
                    RequireClear(layout.CompactVitals(mirrored, mobile), clear, safe);
                }

                if (safe.width >= safe.height)
                {
                    float screenHeight = safe.yMax + 27f;
                    Rect screen = MobileControls.ToGuiSafeArea(safe, screenHeight);
                    foreach (bool mirrored in new[] { false, true })
                    foreach (float scale in new[] { .75f, 1f, 1.4f })
                    {
                        var controls = new MobileControls.ControlLayout(screen, mirrored, scale);
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint, controls.Rotate })
                            RequireClear(MobileControls.ToGuiSafeArea(control, screenHeight), clear, safe);
                    }
                }
            }
        }

        // R15: no duplicate buttons, and actions appear only by situation. The
        // map has a single tappable entry — the «Карта» tab — while the minimap
        // is a read-only display, so no two controls open the same screen. The
        // six navigation tabs are distinct, and the situational action lane
        // (station placement/consume and pickup) stays inside the Safe Area,
        // never overlaps the permanent controls, the quickbar or the mobile
        // thumb zones, and never overlaps itself. Actual feel still needs Play
        // Mode on the Mac and on devices.
        internal static void CheckNoDuplicateButtons()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            {
                var hud = new GameplayHudLayout(safe);
                var construction = new ConstructionHudLayout(hud);

                // Six distinct navigation tabs: every screen has exactly one entry.
                for (int i = 0; i < 6; i++)
                for (int j = 0; j < i; j++)
                    if (hud.Tab((HudTab)i).Overlaps(hud.Tab((HudTab)j)))
                        throw new System.InvalidOperationException(
                            "Дублирование вкладок навигации на " + safe.width + "x" + safe.height);

                // The map tab is the single map entry; the minimap is a display.
                if (hud.Tab(HudTab.Map).Overlaps(hud.MiniMap))
                    throw new System.InvalidOperationException(
                        "Мини-карта дублирует кнопку карты на " + safe.width + "x" + safe.height);

                Rect[] situational =
                {
                    hud.StationAction(0), hud.StationAction(1), hud.StationAction(2),
                    construction.Pickup
                };
                Rect[] permanent =
                {
                    hud.Vitals, hud.Network, hud.ClaimStatus, hud.MiniMap,
                    hud.Tab(HudTab.Inventory), hud.Tab(HudTab.Craft), hud.Tab(HudTab.Build),
                    hud.Tab(HudTab.Maintenance), hud.Tab(HudTab.Map), hud.Tab(HudTab.Pause)
                };

                void RequireContained(Rect rect)
                {
                    if (rect.width <= 0f || rect.height <= 0f ||
                        rect.xMin < safe.xMin - .01f || rect.yMin < safe.yMin - .01f ||
                        rect.xMax > safe.xMax + .01f || rect.yMax > safe.yMax + .01f)
                        throw new System.InvalidOperationException(
                            "Ситуативное действие выходит за безопасную область на " + safe.width + "x" + safe.height);
                }

                foreach (Rect action in situational)
                {
                    RequireContained(action);
                    foreach (Rect control in permanent)
                        if (action.Overlaps(control))
                            throw new System.InvalidOperationException(
                                "Ситуативное действие пересекает постоянный элемент на " + safe.width + "x" + safe.height);
                }
                for (int i = 0; i < situational.Length; i++)
                for (int j = 0; j < i; j++)
                    if (situational[i].Overlaps(situational[j]))
                        throw new System.InvalidOperationException(
                            "Пересечение ситуативных действий на " + safe.width + "x" + safe.height);

                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                {
                    Rect row = hud.Quickbar(mirrored, mobile);
                    Rect label = hud.EquippedLabel(mirrored, mobile);
                    Rect compact = hud.CompactVitals(mirrored, mobile);
                    foreach (Rect action in situational)
                    foreach (Rect control in new[] { row, label, compact })
                        if (action.Overlaps(control))
                            throw new System.InvalidOperationException(
                                "Ситуативное действие пересекает быстрый ряд на " + safe.width + "x" + safe.height);
                }

                if (safe.width >= safe.height)
                {
                    float screenHeight = safe.yMax + 27f;
                    Rect screen = MobileControls.ToGuiSafeArea(safe, screenHeight);
                    foreach (bool mirrored in new[] { false, true })
                    foreach (float scale in new[] { .75f, 1f, 1.4f })
                    {
                        var controls = new MobileControls.ControlLayout(screen, mirrored, scale);
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint, controls.Rotate })
                        {
                            Rect gui = MobileControls.ToGuiSafeArea(control, screenHeight);
                            foreach (Rect action in situational)
                                if (action.Overlaps(gui))
                                    throw new System.InvalidOperationException(
                                        "Ситуативное действие пересекает зону управления на " + safe.width + "x" + safe.height);
                        }
                    }
                }
            }
        }

        // R16: reduce panels and fonts while preserving readability and
        // comfortable touch zones. The shared IMGUI font shrinks to the
        // readable floor, the side display panels (vitals, network, claim
        // status) become smaller, and the primary touch targets (tabs, quick
        // slots) stay at or above the compact floor. Actual visual feel still
        // needs Play Mode on the Mac and on devices.
        internal static void CheckCompactPanelsAndFonts()
        {
            if (IslandTheme.GuiFontSize != (int)IslandTheme.Compact.MinReadableFont ||
                IslandTheme.GuiFontSize < IslandTheme.Compact.MinReadableFont)
                throw new System.InvalidOperationException(
                    "Базовый шрифт интерфейса не уменьшен до читаемого минимума");

            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            {
                var hud = new GameplayHudLayout(safe);
                float unit = hud.Unit;

                // The side display panels are genuinely reduced (their former
                // heights were .285/.11/.14 of Unit) and stay within compact caps.
                RequireReduced(hud.Vitals, "панель характеристик", safe, unit, .24f);
                RequireReduced(hud.Network, "панель сети", safe, unit, .09f);
                RequireReduced(hud.ClaimStatus, "статус дома", safe, unit, .115f);

                // Comfortable touch zones are preserved after the reduction.
                for (int i = 0; i < 6; i++)
                    RequireTouch(hud.Tab((HudTab)i), "вкладка HUD", safe);
                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                    for (int i = 0; i < 6; i++)
                        RequireTouch(hud.QuickSlot(i, mirrored, mobile), "быстрый слот", safe);
            }
        }

        // R19: the map, its markers, the compass and the player's home display
        // form one deterministic contract. The compass maps the player's forward
        // to one of eight Russian cardinal points (with «С» north, matching the
        // north-up map), the compact compass strip stays inside the Safe Area
        // clear of every permanent control, and marker labels (player, home,
        // bed, death, peers) stay inside the map frame. Actual feel still needs
        // Play Mode on the Mac and on devices.
        internal static void CheckMapCompassAndHome()
        {
            // Eight cardinal + intercardinal directions and the neutral case.
            var samples = new (Vector3 forward, string heading)[]
            {
                (Vector3.forward, "С"), (new Vector3(1f, 0f, 1f), "СВ"),
                (Vector3.right, "В"), (new Vector3(1f, 0f, -1f), "ЮВ"),
                (Vector3.back, "Ю"), (new Vector3(-1f, 0f, -1f), "ЮЗ"),
                (Vector3.left, "З"), (new Vector3(-1f, 0f, 1f), "СЗ"),
                (Vector3.zero, "—")
            };
            foreach (var (forward, heading) in samples)
                if (GameplayHud.CompassHeading(forward) != heading)
                    throw new System.InvalidOperationException(
                        "Компас неверно определяет направление " + forward);

            // All eight points round-trip through their own index.
            for (int i = 0; i < GameplayHud.CompassPoints.Length; i++)
                if (GameplayHud.CompassIndex(GameplayHud.CompassPointVector(i)) != i)
                    throw new System.InvalidOperationException(
                        "Компас неверно индексирует направление " + GameplayHud.CompassPoints[i]);

            // Map squares follow the Russian grid (А–И columns, 1–10 rows).
            if (GameplayMapLayout.Square(0, 0) != "А1" ||
                GameplayMapLayout.Square(9, 9) != "И10" ||
                GameplayMapLayout.Square(9, 0) != "И1" ||
                GameplayMapLayout.Square(0, 9) != "А10")
                throw new System.InvalidOperationException("Клетки карты неверно названы по русской сетке");

            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            {
                var hud = new GameplayHudLayout(safe);
                Rect compass = hud.Compass;
                if (compass.width <= 0f || compass.height <= 0f ||
                    compass.xMin < safe.xMin - .01f || compass.yMin < safe.yMin - .01f ||
                    compass.xMax > safe.xMax + .01f || compass.yMax > safe.yMax + .01f)
                    throw new System.InvalidOperationException(
                        "Компас выходит за безопасную область на " + safe.width + "x" + safe.height);

                foreach (Rect permanent in new[]
                {
                    hud.Vitals, hud.Network, hud.ClaimStatus, hud.MiniMap,
                    hud.Tab(HudTab.Inventory), hud.Tab(HudTab.Craft), hud.Tab(HudTab.Build),
                    hud.Tab(HudTab.Maintenance), hud.Tab(HudTab.Map), hud.Tab(HudTab.Pause)
                })
                    if (compass.Overlaps(permanent))
                        throw new System.InvalidOperationException(
                            "Компас пересекает постоянный элемент на " + safe.width + "x" + safe.height);

                // Marker labels (player, home, bed, death, peers) stay inside the map.
                Rect map = new GameplayMapLayout(safe).Map;
                foreach (Vector2 uv in new[] { Vector2.zero, Vector2.one, new Vector2(.5f, .5f),
                    new Vector2(1f, 0f), new Vector2(0f, 1f) })
                {
                    Vector2 point = new Vector2(map.x + uv.x * map.width, map.y + uv.y * map.height);
                    Rect label = GameplayHud.MapMarkerLabelRect(map, point);
                    if (label.xMin < map.xMin - .01f || label.yMin < map.yMin - .01f ||
                        label.xMax > map.xMax + .01f || label.yMax > map.yMax + .01f)
                        throw new System.InvalidOperationException(
                            "Подпись метки карты выходит за карту на " + safe.width + "x" + safe.height);
                }
            }
        }

        // R20: the controls must stay inside the Safe Area, never overlap one
        // another or the permanent HUD, and keep comfortable touch targets
        // across the full range of phone and tablet resolutions and on screens
        // with a notch, punch hole or other cutout. Everything is derived from
        // the Safe Area and Unit, so the audit proves the contract
        // deterministically; actual thumb reach and comfort on real hardware
        // still need Play Mode on the Mac and on devices.
        internal static void CheckControlsAcrossResolutionsCutoutsAndTablets()
        {
            foreach (Rect safe in ControlSafeAreas())
            {
                var hud = new GameplayHudLayout(safe);

                void RequireContained(Rect rect, string label)
                {
                    if (rect.width <= 0f || rect.height <= 0f ||
                        rect.xMin < safe.xMin - .01f || rect.yMin < safe.yMin - .01f ||
                        rect.xMax > safe.xMax + .01f || rect.yMax > safe.yMax + .01f)
                        throw new System.InvalidOperationException(
                            label + " выходит за безопасную область на " + safe.width + "x" + safe.height);
                }

                // The permanent HUD stays inside the Safe Area and keeps its
                // touch floors on every resolution, including tablets and
                // cutouts.
                Rect[] permanent =
                {
                    hud.Vitals, hud.Network, hud.ClaimStatus, hud.MiniMap,
                    hud.Tab(HudTab.Inventory), hud.Tab(HudTab.Craft), hud.Tab(HudTab.Build),
                    hud.Tab(HudTab.Maintenance), hud.Tab(HudTab.Map), hud.Tab(HudTab.Pause)
                };
                foreach (Rect rect in permanent)
                    RequireContained(rect, "Постоянный элемент HUD");

                for (int i = 0; i < 6; i++)
                    RequireTouch(hud.Tab((HudTab)i), "вкладка HUD", safe);
                foreach (bool mirrored in new[] { false, true })
                foreach (bool mobile in new[] { false, true })
                    for (int i = 0; i < 6; i++)
                        RequireTouch(hud.QuickSlot(i, mirrored, mobile), "быстрый слот", safe);

                // The game runs in landscape, so the joystick and the action
                // buttons are audited there. They share the same Unit-scaled
                // geometry on phones and tablets.
                float screenHeight = safe.yMax + 27f;
                Rect screen = MobileControls.ToGuiSafeArea(safe, screenHeight);
                foreach (bool mirrored in new[] { false, true })
                foreach (float scale in new[] { .75f, 1f, 1.4f })
                {
                    var controls = new MobileControls.ControlLayout(screen, mirrored, scale);
                    Rect[] zones =
                    {
                        MobileControls.ToGuiSafeArea(controls.MoveZone, screenHeight),
                        MobileControls.ToGuiSafeArea(controls.Jump, screenHeight),
                        MobileControls.ToGuiSafeArea(controls.Attack, screenHeight),
                        MobileControls.ToGuiSafeArea(controls.Sprint, screenHeight),
                        MobileControls.ToGuiSafeArea(controls.Rotate, screenHeight)
                    };
                    for (int i = 0; i < zones.Length; i++)
                    {
                        RequireContained(zones[i], "Зона управления");
                        foreach (Rect hudRect in permanent)
                            if (zones[i].Overlaps(hudRect))
                                throw new System.InvalidOperationException(
                                    "Зона управления пересекает постоянный элемент на " + safe.width + "x" + safe.height);
                        // Touch controls and belt always use the same handedness in the same frame.
                        if (zones[i].Overlaps(hud.Quickbar(mirrored, true)) ||
                            zones[i].Overlaps(hud.EquippedLabel(mirrored, true)) ||
                            zones[i].Overlaps(hud.CompactVitals(mirrored, true)) ||
                            zones[i].Overlaps(hud.QueueReadout(mirrored, true)))
                            throw new System.InvalidOperationException(
                                "Зона управления пересекает быстрый ряд на " + safe.width + "x" + safe.height);
                        for (int j = 0; j < i; j++)
                            if (zones[i].Overlaps(zones[j]))
                                throw new System.InvalidOperationException(
                                    "Пересечение зон управления на " + safe.width + "x" + safe.height);
                    }

                    // Action buttons keep their compact touch floors on every
                    // screen. Jump and attack are the two largest targets.
                    if (Mathf.Min(zones[1].width, zones[1].height) < IslandTheme.Compact.MinPrimaryAction ||
                        Mathf.Min(zones[2].width, zones[2].height) < IslandTheme.Compact.MinPrimaryAction ||
                        Mathf.Min(zones[3].width, zones[3].height) < IslandTheme.Compact.MinTouchTarget ||
                        Mathf.Min(zones[4].width, zones[4].height) < IslandTheme.Compact.MinTouchTarget)
                        throw new System.InvalidOperationException(
                            "Кнопка действия меньше порога касания на " + safe.width + "x" + safe.height);

                    // The joystick stays on the thumb half opposite the actions.
                    bool actionsRight = !mirrored;
                    if (actionsRight ? controls.Home.x >= screen.center.x : controls.Home.x <= screen.center.x)
                        throw new System.InvalidOperationException(
                            "Джойстик не на противоположной от кнопок стороне на " + safe.width + "x" + safe.height);
                }
            }
        }

        // Phone and tablet resolutions, plus Safe Areas with a left/right notch
        // or a top/bottom cutout. Coordinates are IMGUI space (top-left origin).
        private static Rect[] ControlSafeAreas() => new[]
        {
            // Phones: 16:9 up to 19.5:9.
            new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
            new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
            new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
            new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
            new Rect(0f, 0f, 2796f, 1290f),
            // Tablets: 4:3, 3:2 and 16:10, plus the iPad Pro.
            new Rect(0f, 0f, 1024f, 768f), new Rect(0f, 0f, 2048f, 1536f),
            new Rect(0f, 0f, 2160f, 1440f), new Rect(0f, 0f, 2880f, 1920f),
            new Rect(0f, 0f, 1280f, 800f), new Rect(0f, 0f, 2560f, 1600f),
            new Rect(0f, 0f, 2388f, 1668f), new Rect(0f, 0f, 2732f, 2048f),
            // Cutouts: left notch, right notch, both notches, and top/bottom
            // insets on phones and tablets.
            new Rect(132f, 0f, 2664f, 1290f), new Rect(0f, 0f, 2664f, 1290f),
            new Rect(132f, 0f, 2532f, 1290f), new Rect(0f, 32f, 2796f, 1226f),
            new Rect(90f, 32f, 2220f, 1016f), new Rect(96f, 0f, 2256f, 1152f)
        };

        private static void RequireReduced(Rect rect, string label, Rect safe, float unit, float cap)
        {
            float maxHeight = unit * cap;
            if (rect.height > maxHeight + .01f ||
                rect.width / safe.width > IslandTheme.Compact.MaxPanelWidthRatio ||
                rect.height / safe.height > IslandTheme.Compact.MaxPanelHeightRatio)
                throw new System.InvalidOperationException(
                    label + " не уменьшена или выходит за компактный предел на " + safe.width + "x" + safe.height);
        }

        private static void RequireTouch(Rect rect, string label, Rect safe)
        {
            float shortest = Mathf.Min(rect.width, rect.height);
            if (rect.width <= 0f || rect.height <= 0f ||
                shortest < IslandTheme.Compact.MinTouchTarget)
                throw new System.InvalidOperationException(
                    label + " меньше порога зоны касания на " + safe.width + "x" + safe.height + ": " +
                    shortest.ToString("F1") + "px");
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
        internal Rect LeftPanel => R(.515f, .203f, .182f, .414f);
        internal Rect RightPanel => R(.789f, .203f, .201f, .414f);
        internal Rect Picker(bool choosing) => choosing ? RightPanel : PieceSwitch;
        internal Rect PieceSwitch => R(.765f, .211f, .223f, .09f);

        internal Rect LeftHeader => R(.522f, .206f, .168f, .041f);
        internal Rect RightHeader => R(.796f, .206f, .187f, .041f);
        internal Rect Left(int index) => R(.522f, .251f + index * .072f, .168f, .069f);
        internal Rect Right(int index) => R(.796f, .251f + index * .072f, .187f, .069f);
        internal Rect Target => R(.018f, .521f, .205f, .058f);
        internal Rect Pickup => R(.701f, .519f, .083f, .076f);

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
                    for (int j = 0; j < i; j++)
                        Disjoint(panels[i], panels[j]);
                    for (int j = 0; j < 6; j++) Disjoint(panels[i], hud.Tab((HudTab)j));
                    Disjoint(panels[i], hud.Network);
                    Disjoint(panels[i], hud.Vitals);
                }
                Contained(layout.LeftPanel, layout.LeftHeader);
                Contained(layout.RightPanel, layout.RightHeader);
                for (int i = 0; i < 5; i++)
                {
                    Contained(layout.LeftPanel, layout.Left(i));
                    Contained(layout.RightPanel, layout.Right(i));
                    Disjoint(layout.LeftHeader, layout.Left(i));
                    Disjoint(layout.RightHeader, layout.Right(i));
                    if (i > 0) { Disjoint(layout.Left(i - 1), layout.Left(i)); Disjoint(layout.Right(i - 1), layout.Right(i)); }
                }
                foreach (bool mirrored in new[] { false, true })
                foreach (float scale in new[] { .75f, 1f, 1.4f })
                {
                    float screenHeight = safe.yMax + 27f;
                    var controls = new MobileControls.ControlLayout(MobileControls.ToGuiSafeArea(safe, screenHeight), mirrored, scale);
                    foreach (Rect panel in panels)
                    {
                        foreach (Rect control in new[] { controls.MoveZone, controls.Jump, controls.Attack, controls.Sprint, controls.Rotate })
                            Disjoint(panel, MobileControls.ToGuiSafeArea(control, screenHeight));
                        foreach (Rect other in new[] { hud.Quickbar(mirrored, true), hud.EquippedLabel(mirrored, true), hud.CompactVitals(mirrored, true) })
                            Disjoint(panel, other);
                        if (safe.width >= safe.height && panel != layout.LeftPanel)
                            for (int i = 0; i < 3; i++)
                            {
                                Disjoint(panel, hud.StationAction(i, true, mirrored));
                                Disjoint(panel, hud.StationAction(i, false, mirrored));
                            }
                    }
                }
            }
        }

        // R14: a single "Построить" tab opens a compact selection of the five
        // construction pieces. The tab is the only "Построить" control — the
        // placement confirmation is "Разместить" — and the compact selection
        // stays comfortably tappable inside the right build panel. Actual feel
        // still needs Play Mode on the Mac and on devices.
        internal static void CheckSingleBuildButton()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            {
                var hud = new GameplayHudLayout(safe);
                var layout = new ConstructionHudLayout(hud);

                // The single build entry is a primary thumb action, like jump
                // and attack: building is listed as a primary action in the
                // compact style contract.
                Rect tab = hud.Tab(HudTab.Build);
                if (tab.width <= 0f || tab.height <= 0f ||
                    Mathf.Min(tab.width, tab.height) < IslandTheme.Compact.MinPrimaryAction)
                    throw new System.InvalidOperationException(
                        "Кнопка «Построить» меньше порога главного действия на " + safe.width + "x" + safe.height);

                // Five compact construction cards stay inside the right build
                // panel, do not overlap each other, and remain tappable.
                for (int i = 0; i < 5; i++)
                {
                    Rect card = layout.Right(i);
                    if (card.xMin < layout.RightPanel.xMin - .01f ||
                        card.yMin < layout.RightPanel.yMin - .01f ||
                        card.xMax > layout.RightPanel.xMax + .01f ||
                        card.yMax > layout.RightPanel.yMax + .01f)
                        throw new System.InvalidOperationException(
                            "Карточка выбора конструкции выходит за панель строительства на " + safe.width + "x" + safe.height);
                    if (i > 0 && card.Overlaps(layout.Right(i - 1)))
                        throw new System.InvalidOperationException("Перекрытие карточек выбора конструкции");
                    if (Mathf.Min(card.width, card.height) < IslandTheme.Compact.MinTouchTarget)
                        throw new System.InvalidOperationException(
                            "Карточка выбора конструкции меньше порога касания на " + safe.width + "x" + safe.height + ": " +
                            Mathf.Min(card.width, card.height).ToString("F1") + "px");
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

        internal static void MiniMap(Rect rect, Texture2D texture, bool[] visible, Vector2 position)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            Panel(rect);
            var inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            GUI.DrawTexture(inner, texture);
            for (int y = 0; y < 10; y++)
            for (int x = 0; x < 10; x++)
                if (visible == null || visible.Length != 100 || !visible[y * 10 + x])
                    Fill(new Rect(inner.x + x * inner.width / 10f, inner.y + y * inner.height / 10f,
                        inner.width / 10f + .5f, inner.height / 10f + .5f), new Color(.034f, .05f, .063f, .83f));
            var p = inner.position + Vector2.Scale(position, inner.size);
            float marker = Mathf.Max(4f, inner.width * .073f);
            Fill(new Rect(p.x - marker * .5f - 1f, p.y - marker * .5f - 1f, marker + 2f, marker + 2f), IslandTheme.Panel);
            Fill(new Rect(p.x - marker * .5f, p.y - marker * .5f, marker, marker), IslandTheme.Accent);
            Label(new Rect(inner.x, inner.y, inner.width, inner.height * .15f), "С", inner.height * .11f, Color.white);
        }

        // R19: the in-game compass. The player's forward maps to one of eight
        // Russian cardinal points, with «С» (north) matching the north-up map.
        internal static readonly string[] CompassPoints =
            { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };

        internal static Vector3 CompassPointVector(int index)
        {
            if (index < 0 || index >= CompassPoints.Length) return Vector3.zero;
            float angle = index * 45f * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }

        internal static int CompassIndex(Vector3 forward)
        {
            if (float.IsNaN(forward.x) || float.IsInfinity(forward.x) ||
                float.IsNaN(forward.z) || float.IsInfinity(forward.z))
                return -1;
            if (forward.x == 0f && forward.z == 0f) return -1;
            float degrees = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            degrees %= 360f;
            if (degrees < 0f) degrees += 360f;
            int index = Mathf.RoundToInt(degrees / 45f) % CompassPoints.Length;
            if (index < 0) index += CompassPoints.Length;
            return index;
        }

        internal static string CompassHeading(Vector3 forward)
        {
            int index = CompassIndex(forward);
            return index < 0 ? "—" : CompassPoints[index];
        }

        private static readonly string[] BearingLabels = MakeBearingLabels();

        private static string[] MakeBearingLabels()
        {
            var labels = new string[360];
            for (int i = 0; i < labels.Length; ++i)
                labels[i] = i % 45 == 0 ? CompassPoints[i / 45] : i.ToString();
            return labels;
        }

        internal static void DrawCompass(Rect rect, Vector3 forward)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f ||
                CompassIndex(forward) < 0) return;
            float bearing = Mathf.Repeat(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 360f);
            int current = Mathf.RoundToInt(bearing) % 360;
            float h = rect.height;
            float step = Mathf.Max(h * 1.28f, rect.width / 6f);
            float mid = rect.center.x;
            float half = h * .64f;
            // Keep ticks moving continuously across north. Reuse the 360 cached labels.
            int near = Mathf.RoundToInt(bearing / 5f);
            for (int i = near - 10; i <= near + 10; ++i)
            {
                float x = mid + (i * 5f - bearing) * step / 15f;
                if (Mathf.Abs(x - mid) <= half || x <= rect.x || x >= rect.xMax) continue;
                bool major = i % 3 == 0;
                float length = h * (major ? .21f : .103f);
                Fill(new Rect(x, rect.yMax - length, Mathf.Max(1f, h * .028f), length),
                    major ? IslandTheme.TextColor : IslandTheme.MutedText);
                if (!major || x - .5f * step < rect.x || x + .5f * step > rect.xMax ||
                    Mathf.Abs(x - mid) < half + step * .49f) continue;
                Rect title = new Rect(x - step * .49f, rect.y, step * .98f, h * .73f);
                string value = BearingLabels[(i * 5 + 360) % 360];
                Label(new Rect(title.x + 1f, title.y + 1f, title.width, title.height), value, h * .34f, Color.black, emphasis: true);
                Label(title, value, h * .34f, IslandTheme.TextColor, emphasis: true);
            }
            var marker = new Rect(mid - half, rect.y, half * 2f, h * .92f);
            IslandArt.DrawStill(marker, ArtSurface.HudPanel);
            Label(marker, BearingLabels[current], h * .415f, IslandTheme.TextColor, emphasis: true);
            Fill(new Rect(mid - .21f * h, marker.yMax - 2f, .42f * h, 2f), IslandTheme.Accent);
        }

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
            int limit = Mathf.Max(1, Mathf.FloorToInt(rect.height * .77f));
            int minimum = Mathf.Min((int)IslandTheme.Compact.MinReadableFont, limit);
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(fontSize), minimum, limit);
            style.clipping = TextClipping.Clip;
            style.wordWrap = false;
            content.text = value;
            float available = Mathf.Max(1f, rect.width - style.padding.horizontal);
            float measured = style.CalcSize(content).x - style.padding.horizontal;
            if (measured > available)
                style.fontSize = Mathf.Max(minimum, Mathf.FloorToInt(style.fontSize * available / measured));
            if (style.fontSize == minimum && rect.height >= minimum * 2.45f &&
                style.CalcSize(content).x > rect.width)
                style.wordWrap = true;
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

        internal static void Heading(Rect rect, string title, string icon, Color accent, string readout = null)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            float size = Mathf.Min(rect.height * .55f, rect.width * .13f);
            float pad = rect.height * .19f;
            IslandArt.DrawIcon(new Rect(rect.x + pad, rect.center.y - size * .5f, size, size), icon, accent);
            float titleLeft = rect.x + pad * 2f + size;
            bool hasReadout = !string.IsNullOrEmpty(readout);
            float readoutWidth = hasReadout ? Mathf.Min(rect.width * .37f, rect.height * 6f) : 0f;
            Rect titleRect = new Rect(titleLeft, rect.y,
                Mathf.Max(0f, rect.xMax - readoutWidth - pad - titleLeft), rect.height);
            GameplayHud.Label(titleRect, title, rect.height * .48f, IslandTheme.TextColor, TextAnchor.MiddleLeft, true);
            if (hasReadout)
                GameplayHud.Label(new Rect(rect.xMax - readoutWidth - pad, rect.y, readoutWidth, rect.height),
                    readout, rect.height * .40f, IslandTheme.MutedText, TextAnchor.MiddleRight, true);
        }

        internal static void Divider(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0f || rect.height <= 0f) return;
            Fill(rect, color);
        }

        // R30: the unified panel card — a panel surface, the shared Heading and
        // a divider that separates the title row from the card body. The craft
        // and construction panels draw this over their own surface, so every
        // full-screen gameplay panel shares one visual hierarchy with the
        // station and system panels.
        internal static void Card(Rect panel, Rect header, string title, string icon, string readout = null,
            ArtSurface surface = ArtSurface.Panel)
        {
            if (Event.current.type != EventType.Repaint || panel.width <= 0f || panel.height <= 0f) return;
            IslandArt.DrawStill(panel, surface);
            Heading(header, title, icon, IslandTheme.Accent, readout);
            Divider(new Rect(header.x, header.yMax, header.width, Mathf.Max(1f, header.height * .025f)), IslandTheme.Border);
        }

        internal static void DrawMapBase(GameplayMapLayout layout, Texture2D texture, bool[] visible)
        {
            if (Event.current.type != EventType.Repaint || !texture) return;
            Rect map = layout.Map;
            if (map.width <= 0f || map.height <= 0f) return;
            IslandArt.DrawStill(layout.Frame, ArtSurface.Panel);
            Heading(layout.Title, "Карта острова", "map", IslandTheme.Accent);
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
                        Mathf.Min(map.height - y * cell, cell)), IslandTheme.Panel);
                }
            }
            float line = Mathf.Min(map.width, Mathf.Max(1f, map.width * .0015f));
            var grid = new Color(.93f, .97f, 1f, .20f);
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
            if (clicked) IslandUiAudio.Click();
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
