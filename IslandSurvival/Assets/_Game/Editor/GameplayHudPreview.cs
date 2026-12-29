using System;
using IslandSurvival.Player;
using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public sealed class GameplayHudPreview : EditorWindow
    {
        private bool mirrored, playing = true, compact, obstructed;
        private float controlScale = 1f, time;
        private double previous;
        private Sprite panorama;
        private Texture2D axe;
        private IslandMotion.Meter health, stamina;

        private const string TouchMenu = "Island Survival/Мышь как палец в Play Mode";
        private const string TouchKey = "IslandSurvival.PreviewTouches";

        [InitializeOnLoadMethod]
        private static void ConfigureEditorInput()
        {
            MobileControls.MousePreview = EditorPrefs.GetBool(TouchKey, true);
        }

        [MenuItem(TouchMenu)]
        private static void ToggleEditorInput()
        {
            EditorPrefs.SetBool(TouchKey, !EditorPrefs.GetBool(TouchKey, true));
            ConfigureEditorInput();
        }

        [MenuItem(TouchMenu, true)]
        private static bool CanToggleEditorInput()
        {
            UnityEditor.Menu.SetChecked(TouchMenu, EditorPrefs.GetBool(TouchKey, true));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem("Island Survival/Предпросмотр игрового HUD")]
        private static void Open()
        {
            var window = GetWindow<GameplayHudPreview>("Игровой интерфейс");
            window.minSize = new Vector2(780f, 500f);
            window.Show();
        }

        private void OnEnable()
        {
            panorama = Resources.Load<Sprite>("IslandUI/Menu/panorama");
            axe = Resources.Load<Texture2D>("IslandUI/Items/stone_axe");
            previous = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        private void OnDisable() => EditorApplication.update -= Tick;

        private void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (playing)
            {
                time = Mathf.Repeat(time + (float)(now - previous), 3f);
                Repaint();
            }
            previous = now;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Игровой HUD • Предпросмотр графики", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(playing ? "Пауза" : "Воспроизвести")) playing = !playing;
            mirrored = GUILayout.Toggle(mirrored, "Джойстик справа");
            compact = GUILayout.Toggle(compact, "Строительство");
            if (compact) obstructed = GUILayout.Toggle(obstructed, "Место занято");
            EditorGUILayout.EndHorizontal();
            controlScale = EditorGUILayout.Slider("Масштаб управления", controlScale, .75f, 1.4f);
            EditorGUI.BeginChangeCheck();
            time = EditorGUILayout.Slider("Время, с", time, 0f, 3f);
            if (EditorGUI.EndChangeCheck()) playing = false;
            Rect bounds = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint || bounds.height <= 0f) return;
            using var theme = IslandTheme.UsePreviewSkin();
            float width = Mathf.Min(bounds.width, bounds.height * 2f);
            var screen = new Rect(bounds.center - new Vector2(width, width * .5f) * .5f, new Vector2(width, width * .5f));
            if (panorama) GUI.DrawTexture(screen, panorama.texture, ScaleMode.ScaleAndCrop, true);
            else GameplayHud.Fill(screen, IslandTheme.Surface);
            var safe = new Rect(screen.x + width * .035f, screen.y + width * .012f, width * .93f, screen.height - width * .024f);
            DrawHud(new GameplayHudLayout(safe), screen.center);
        }

        private void DrawHud(GameplayHudLayout hud, Vector2 center)
        {
            HudArtwork.Navigation(hud.Tab(HudTab.Inventory), "bag", "Инвентарь", ArtState.Normal);
            HudArtwork.Navigation(hud.Tab(HudTab.Craft), "hammer", "Крафт", ArtState.Normal);
            HudArtwork.Navigation(hud.Tab(HudTab.Build), compact ? "close" : "build", compact ? "Закрыть" : "Построить", IslandArt.State(true, compact));
            HudArtwork.Navigation(hud.Tab(HudTab.Map), "map", "Карта • Б4", ArtState.Normal);
            HudArtwork.Navigation(hud.Tab(HudTab.Pause), "pause", "Меню", ArtState.Normal);

            float actualHealth = time < 1f ? .82f : .23f;
            float actualStamina = time < 1.5f ? .72f : .18f;
            float displayedHealth = health.Sample(actualHealth, time);
            float displayedStamina = stamina.Sample(actualStamina, time);
            Rect panel = hud.CompactVitals(mirrored, true);
            IslandArt.DrawStill(panel, ArtSurface.HudPanel);
            HudArtwork.Metric(HudArtwork.VitalRow(panel, hud.Gap, 0, true), "Здоровье", actualHealth * 100f,
                displayedHealth, ArtSurface.HudHealth, "heart", true);
            HudArtwork.Metric(HudArtwork.VitalRow(panel, hud.Gap, 1, true), "Голод", 68, .68f, ArtSurface.HudHunger, "food", true);
            HudArtwork.Metric(HudArtwork.VitalRow(panel, hud.Gap, 2, true), "Жажда", 43, .43f, ArtSurface.HudThirst, "water", true);
            HudArtwork.Metric(HudArtwork.VitalRow(panel, hud.Gap, 3, true), "Силы", actualStamina * 100f,
                displayedStamina, ArtSurface.HudEnergy, "energy", true);
            if (!compact) GameplayHud.DrawCompass(hud.Compass, Quaternion.Euler(0, time * 120f, 0) * Vector3.forward);

            var controls = new MobileControls.ControlLayout(MobileControls.ToGuiSafeArea(hud.Safe, position.height), mirrored, controlScale);
            Rect GuiRect(Rect rect) => MobileControls.ToGuiSafeArea(rect, position.height);
            float movement = Mathf.Sin(time * Mathf.PI / 3f);
            Rect track = GuiRect(controls.Joystick(controls.Home));
            float knobSize = track.width * .385f;
            Vector2 knobCenter = track.center + new Vector2(track.width * .25f, -track.width * .15f) * movement;
            HudArtwork.Joystick(track, new Rect(knobCenter - Vector2.one * knobSize * .5f, Vector2.one * knobSize),
                IslandArt.State(true, movement > .01f), IslandArt.State(true, pressed: movement > .01f));
            HudArtwork.DrawActionStill(GuiRect(controls.Jump), "jump", "Прыжок", ArtState.Normal);
            HudArtwork.DrawActionStill(GuiRect(controls.Sprint), "run", "Бег", IslandArt.State(actualStamina > .25f));
            if (!compact)
            {
                float press = IslandMotion.Ease((time - .25f) / IslandMotion.PressDuration) *
                    (1f - IslandMotion.Ease((time - .62f) / IslandMotion.ReleaseDuration));
                Rect attack = IslandMotion.Scale(GuiRect(controls.Attack), Mathf.Lerp(1f, IslandMotion.PressScale, press));
                float cooldown = time >= .25f ? Mathf.Clamp01(1f - (time - .25f) / .55f) : 0f;
                HudArtwork.DrawActionStill(attack, "attack", "Удар", IslandArt.State(true, cooldown > 0f, time >= .25f && time < .62f));
                IslandArt.Cooldown(attack, cooldown);
            }
            else
            {
                var layout = new ConstructionHudLayout(hud);
                ConstructionArtwork.Card(layout.PieceSwitch, "Фундамент", obstructed ? "Место занято" : "50 дерева",
                    ConstructionArtwork.Piece(0), ArtState.Normal, obstructed ? ConstructionArtwork.Missing : ConstructionArtwork.Ready);
                HudArtwork.Placement(GuiRect(controls.Attack), GuiRect(controls.Rotate), !obstructed);
            }

            Rect equipped = hud.EquippedLabel(mirrored, true);
            float maxWidth = Mathf.Min(equipped.width, equipped.height * 7f);
            equipped = new Rect(equipped.center.x - maxWidth * .5f, equipped.y, maxWidth, equipped.height);
            IslandArt.DrawStill(equipped, ArtSurface.HudHint);
            GameplayHud.Label(equipped, "Топор", equipped.height * .63f, IslandTheme.TextColor, emphasis: true);
            for (int i = 0; i < 6; i++)
            {
                Rect slot = HudArtwork.Slot(hud.QuickSlot(i, mirrored, true), IslandArt.State(true, i == 0));
                if (i == 0 && axe)
                {
                    GUI.DrawTexture(new Rect(slot.x + slot.width * .075f, slot.y + slot.height * .075f,
                        slot.width * .85f, slot.height * .67f), axe, ScaleMode.ScaleToFit, true);
                    GameplayHud.Label(new Rect(slot.x + slot.width * .075f, slot.y + slot.height * .745f,
                        slot.width * .85f, slot.height * .17f), "44/60", slot.height * .18f, IslandTheme.TextColor, TextAnchor.MiddleRight, true);
                    HudArtwork.Progress(new Rect(slot.x + slot.width * .075f, slot.y + slot.height * .885f,
                        slot.width * .85f, slot.height * .04f), 44f / 60f, ArtSurface.HudEnergy);
                }
                else if (i <= 2 && i > 0)
                    InventoryArtwork.Supply(IslandMotion.Scale(slot, .75f), i == 1 ? "wood" : "stone");
            }
            float reticle = hud.Unit * .046f;
            HudArtwork.Reticle(new Rect(center - Vector2.one * reticle * .5f, Vector2.one * reticle), !compact);
            if (!compact)
            {
                float width = Mathf.Min(hud.Safe.width * .32f, hud.Unit * .48f);
                HudArtwork.TargetHint(new Rect(center.x - width * .5f, center.y + hud.Unit * .03f, width, hud.Unit * .077f), "Дерево", "Осталось: 85 • Удар");
            }
        }

        internal static void CheckArtwork()
        {
            foreach (string glyph in new[] { "thumb_place", "thumb_hit", "thumb_turn", "thumb_jump", "thumb_run" })
                if (!IslandArt.NavigationGlyph(glyph)) throw new InvalidOperationException("Не создан знак управления " + glyph);
            foreach (string icon in new[] { "thumb_hit", "thumb_jump", "thumb_run", "thumb_place", "thumb_turn" })
                if (!IslandArt.NavigationGlyph(icon)) throw new InvalidOperationException("Не создан знак управления " + icon);
            foreach (string name in new[] { "attack", "jump", "run", "heart", "food", "water", "energy", "bleeding", "reticle" })
            {
                Sprite sprite = IslandArt.HudGlyph(name);
                if (!sprite || sprite.rect.size != Vector2.one * 128f || sprite.border != Vector4.zero ||
                    sprite.texture.isReadable || sprite.texture.mipmapCount != 1)
                    throw new InvalidOperationException("Некорректный импорт пиктограммы HUD: " + name);
            }
            foreach (ArtSurface surface in new[] { ArtSurface.HudAction, ArtSurface.HudNav, ArtSurface.HudSlot, ArtSurface.HudStickTrack, ArtSurface.HudStickKnob })
            {
                var variants = new System.Collections.Generic.HashSet<Sprite>();
                foreach (ArtState state in Enum.GetValues(typeof(ArtState)))
                {
                    var sprite = IslandArt.Sprite(surface, state);
                    if (!sprite || !variants.Add(sprite) || sprite.texture.isReadable || sprite.texture.mipmapCount != 1)
                        throw new InvalidOperationException("Некорректное состояние HUD: " + surface + " / " + state);
                }
            }
            foreach (ArtSurface surface in new[] { ArtSurface.HudPanel, ArtSurface.HudHint, ArtSurface.HudTrack, ArtSurface.HudHealth, ArtSurface.HudHunger, ArtSurface.HudThirst, ArtSurface.HudEnergy })
                if (!IslandArt.Sprite(surface)) throw new InvalidOperationException("Не импортирован спрайт HUD: " + surface);
            foreach (Rect safe in new[] { new Rect(0, 0, 480, 240), new Rect(40, 12, 844, 366), new Rect(80, 40, 2300, 1060), new Rect(0, 0, 1024, 768) })
            foreach (bool mirror in new[] { false, true })
            foreach (bool small in new[] { false, true })
            {
                var hud = new GameplayHudLayout(safe);
                Rect panel = small ? hud.CompactVitals(mirror, true) : hud.Vitals;
                Rect previousRow = default;
                for (int i = 0; i < (small ? 4 : 6); i++)
                {
                    Rect row = HudArtwork.VitalRow(panel, hud.Gap, i, small);
                    if (row.width <= 0f || row.height <= 0f || row.xMin < panel.xMin - .01f || row.xMax > panel.xMax + .01f ||
                        row.yMin < panel.yMin - .01f || row.yMax > panel.yMax + .01f ||
                        (i > 0 && (small ? row.xMin < previousRow.xMax - .01f : row.yMin < previousRow.yMax - .01f)))
                        throw new InvalidOperationException("Неверная геометрия шкал HUD");
                    previousRow = row;
                }
            }
        }
    }
}
