using System.Collections.Generic;
using IslandSurvival.UI;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace IslandSurvival.Player
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerController))]
    public sealed class MobileControls : MonoBehaviour
    {
        [SerializeField] private bool showInEditor;
        private PlayerController player;
        private ResourceGatherer gatherer;
        private SurvivalVitals vitals;
        private PlayerInventory inventory;
        private GamePause pause;
        private HouseBuilder builder;
        private SandboxNetwork network;
        private int moveId = -1, lookId = -1, sprintId = -1, attackId = -1, jumpId = -1;
        private Vector2 origin, joystickCenter, movement, lastLookPosition;
        private readonly HashSet<int> consumedStarts = new HashSet<int>();
        private bool active, suspended, unfocused, blockedThisFrame, sprintSwipe;
        private ControlLayout lastLayout;
        private Vector2Int lastScreenSize;
        private ScreenOrientation lastOrientation;
        private bool hasLayout;
        private ControlLayout paintedLayout;
        private Vector2 paintedCenter, paintedMovement;
        private float paintedAt = float.NegativeInfinity;

        internal bool UsesTouchHud => active;
        private bool NetworkLoading => SandboxNetwork.RequestedMode != 0 &&
            (!network || !network.InitialSyncReady);
        private bool MapOpen => (inventory && inventory.GameplayMapOpen) ||
            (network && network.GameplayMapOpen);
        internal bool GameplayInputBlocked => suspended || unfocused || blockedThisFrame ||
            GamePause.Paused || NetworkLoading || MapOpen || (inventory && inventory.IsOpen);

        internal static float LayoutRadius(Rect area, float scale) =>
            Mathf.Min(Mathf.Min(area.width * .75f, area.height) * .115f,
                Mathf.Min(area.width * .14f, area.height * .18f)) * GetLayoutScale(scale);

        // Mouse gestures use the same path as EnhancedTouch in the Editor only.
        // Set by GameplayHudPreview when Unity enters Play Mode.
        internal static bool MousePreview { get; set; }
        internal static bool TouchInput => Application.isMobilePlatform || MousePreview;

        private readonly struct Contact
        {
            internal readonly int touchId;
            internal readonly Vector2 screenPosition;
            internal readonly TouchPhase phase;
            internal Contact(int id, Vector2 position, TouchPhase touchPhase)
            {
                touchId = id;
                screenPosition = position;
                phase = touchPhase;
            }
        }

        private readonly List<Contact> contacts = new List<Contact>(10);
#if UNITY_EDITOR
        private bool releasePreviewContact;
#endif
        private void ReadContacts()
        {
            contacts.Clear();
            foreach (var touch in Touch.activeTouches)
                contacts.Add(new Contact(touch.touchId, touch.screenPosition, touch.phase));
#if UNITY_EDITOR
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (!MousePreview || contacts.Count != 0 || mouse == null)
            {
                releasePreviewContact = false;
                return;
            }
            var button = mouse.leftButton;
            // Keep a complete press/release pair for taps shorter than one editor frame.
            if (releasePreviewContact && !button.wasPressedThisFrame)
            {
                contacts.Add(new Contact(int.MaxValue, mouse.position.ReadValue(), TouchPhase.Ended));
                releasePreviewContact = false;
                return;
            }
            releasePreviewContact = button.wasPressedThisFrame && !button.isPressed;
            if (!button.isPressed && !button.wasPressedThisFrame && !button.wasReleasedThisFrame) return;
            TouchPhase phase = button.wasPressedThisFrame ? TouchPhase.Began :
                button.wasReleasedThisFrame ? TouchPhase.Ended : TouchPhase.Moved;
            contacts.Add(new Contact(int.MaxValue, mouse.position.ReadValue(), phase));
#endif
        }

        private static Rect SafeArea => IslandSafeArea.ScreenArea;

        internal static ControlLayout Layout => new ControlLayout(SafeArea,
            PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0,
            GetLayoutScale(PlayerPrefs.GetFloat("game.mobileControlScale", 1f)));

        // Touch coordinates use a bottom-left origin. Hit testing and rendering share
        // the same geometry, including the space reserved for the floating base.
        internal readonly struct ControlLayout
        {
            internal readonly Rect Safe, MoveZone, Jump, Attack, Sprint, Rotate;
            internal readonly Vector2 Home;
            internal readonly float Radius, Scale;
            internal readonly bool Mirrored;

            internal ControlLayout(Rect safe, bool mirrored, float scale)
            {
                Safe = safe;
                Mirrored = mirrored;
                Scale = GetLayoutScale(scale);
                Radius = LayoutRadius(safe, Scale);
                float unit = Mathf.Min(safe.height, safe.width * .75f);
                float envelope = LayoutRadius(safe, 1.4f) + unit * .014f;
                Home = new Vector2(mirrored ? safe.xMax - unit * .23f : safe.xMin + unit * .23f,
                    safe.yMin + envelope + unit * .018f);
                MoveZone = Around(Home, envelope);

                // The primary thumb rests above the two lower actions. Keep its
                // centre stationary across size changes, handedness and tool swaps.
                float primary = Mathf.Min(unit * .166f, IslandTheme.Compact.MinPrimaryAction);
                float small = Mathf.Min(unit * .138f, IslandTheme.Compact.MinTouchTarget);
                float attackSize = Mathf.Max(primary, unit * .135f * Scale);
                float jumpSize = Mathf.Max(primary, unit * .106f * Scale);
                float utilitySize = Mathf.Max(small, unit * .097f * Scale);
                float edge = mirrored ? safe.xMin : safe.xMax;
                float inward = mirrored ? unit : -unit;
                Attack = Around(new Vector2(edge + inward * .14f, safe.yMin + unit * .274f), attackSize * .5f);
                Rotate = Around(new Vector2(edge + inward * .33f, safe.yMin + unit * .274f), utilitySize * .5f);
                Jump = Around(new Vector2(edge + inward * .101f, safe.yMin + unit * .096f), jumpSize * .5f);
                Sprint = Around(new Vector2(edge + inward * .274f, safe.yMin + unit * .096f), utilitySize * .5f);
            }

            internal Vector2 FloatingCenter(Vector2 start) => ClampJoystickCenter(start, MoveZone, Radius);
            internal Rect Joystick(Vector2 center) => Around(center, Radius);
            internal bool Matches(ControlLayout other) =>
                Safe == other.Safe && Mirrored == other.Mirrored && Scale == other.Scale;

            private static Rect Around(Vector2 center, float radius) =>
                new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
        }

        internal static Rect ToGuiSafeArea(Rect safeArea, float screenHeight) =>
            IslandSafeArea.ToGui(safeArea, screenHeight);

        internal static Rect FitRectToArea(Rect rect, Rect area)
        {
            float width = Mathf.Min(Mathf.Max(0f, rect.width), area.width);
            float height = Mathf.Min(Mathf.Max(0f, rect.height), area.height);
            return new Rect(Mathf.Clamp(rect.x, area.xMin, area.xMax - width),
                Mathf.Clamp(rect.y, area.yMin, area.yMax - height), width, height);
        }

        internal static Rect FitRectToSafeArea(Rect guiRect, Rect screenSafeArea, float screenHeight) =>
            FitRectToArea(guiRect, ToGuiSafeArea(screenSafeArea, screenHeight));

        internal static Vector2 ClampJoystickCenter(Vector2 center, Rect safeArea, float radius)
        {
            if (safeArea.width <= 0f || safeArea.height <= 0f) return safeArea.center;
            float boundedRadius = Mathf.Clamp(radius, 0f, Mathf.Min(safeArea.width, safeArea.height) * .5f);
            return new Vector2(
                Mathf.Clamp(center.x, safeArea.xMin + boundedRadius, safeArea.xMax - boundedRadius),
                Mathf.Clamp(center.y, safeArea.yMin + boundedRadius, safeArea.yMax - boundedRadius));
        }

        internal static void CheckSafeAreaLayout()
        {
            var safe = new Rect(80f, 60f, 1000f, 1800f);
            var guiArea = ToGuiSafeArea(safe, 1920f);
            var fitted = FitRectToSafeArea(new Rect(1040f, 20f, 220f, 80f), safe, 1920f);
            var oversized = FitRectToSafeArea(new Rect(-50f, -20f, 1400f, 2000f), safe, 1920f);
            if (guiArea != new Rect(80f, 60f, 1000f, 1800f) ||
                fitted.xMax > guiArea.xMax || fitted.yMin < guiArea.yMin ||
                oversized != guiArea || FitRectToSafeArea(new Rect(1f, 2f, 30f, 40f),
                    new Rect(0f, 0f, 0f, 0f), 100f).width != 0f)
                throw new System.InvalidOperationException("Проверка адаптации интерфейса к безопасной области");
        }

        internal static float GetLayoutScale(float scale) =>
            float.IsNaN(scale) || float.IsInfinity(scale) ? 1f : Mathf.Clamp(scale, .75f, 1.4f);

        internal static Vector2 JoystickMovement(Vector2 offset, float radius)
        {
            if (radius <= 0f || float.IsNaN(offset.sqrMagnitude) || float.IsInfinity(offset.sqrMagnitude))
                return Vector2.zero;
            const float deadZone = .12f;
            Vector2 normalized = Vector2.ClampMagnitude(offset / radius, 1f);
            float strength = Mathf.InverseLerp(deadZone, 1f, normalized.magnitude);
            return normalized.normalized * strength;
        }

        internal static Rect SafeAreaPointRect(Rect safeArea, float screenWidth, float screenHeight, float x, float y, float size)
        {
            if (safeArea.width <= 0f || safeArea.height <= 0f)
                safeArea = new Rect(0f, 0f, screenWidth, screenHeight);
            size = Mathf.Clamp(size, 0f, Mathf.Min(safeArea.width, safeArea.height));
            return new Rect(Mathf.Clamp(safeArea.xMin + safeArea.width * x, safeArea.xMin, safeArea.xMax - size),
                Mathf.Clamp(safeArea.yMin + safeArea.height * y, safeArea.yMin, safeArea.yMax - size), size, size);
        }

        private void OnEnable()
        {
            player = GetComponent<PlayerController>();
            gatherer = GetComponent<ResourceGatherer>();
            vitals = GetComponent<SurvivalVitals>();
            inventory = GetComponent<PlayerInventory>();
            pause = GetComponent<GamePause>();
            builder = GetComponent<HouseBuilder>();
            network = GetComponent<SandboxNetwork>();
            active = TouchInput || (Application.isEditor && showInEditor);
            hasLayout = false;
            unfocused = !Application.isFocused;
            suspended = false;
            if (active) EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            if (active) EnhancedTouchSupport.Disable();
            active = false;
            ResetInput();
        }

        private void OnApplicationFocus(bool focused)
        {
            unfocused = !focused;
            if (!focused) ResetInput();
        }

        private void OnApplicationPause(bool paused)
        {
            suspended = paused;
            if (paused) ResetInput();
        }

        private void ResetInput(bool cancelInventoryPointer = true)
        {
            moveId = lookId = sprintId = attackId = jumpId = -1;
            movement = Vector2.zero;
            sprintSwipe = false;
            blockedThisFrame = true;
            if (player) player.ClearMobileInput();
            if (cancelInventoryPointer && inventory) inventory.CancelInventoryPointer();
        }

        internal static bool IsValidLookDelta(Vector2 delta, float screenHeight)
        {
            return screenHeight > 0f && !float.IsNaN(screenHeight) && !float.IsInfinity(screenHeight) &&
                !float.IsNaN(delta.x) && !float.IsInfinity(delta.x) &&
                !float.IsNaN(delta.y) && !float.IsInfinity(delta.y) &&
                delta.sqrMagnitude <= screenHeight * screenHeight * .25f;
        }

        internal static Vector2 ScaleLookDelta(Vector2 delta, float screenHeight)
        {
            return IsValidLookDelta(delta, screenHeight) ? delta * (1080f / screenHeight) : Vector2.zero;
        }

        internal static Vector2 ScaleGyroDelta(Vector3 angularVelocity, float deltaTime, float sensitivity)
        {
            if (float.IsNaN(angularVelocity.x) || float.IsInfinity(angularVelocity.x) ||
                float.IsNaN(angularVelocity.y) || float.IsInfinity(angularVelocity.y) ||
                float.IsNaN(angularVelocity.z) || float.IsInfinity(angularVelocity.z) ||
                float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f ||
                float.IsNaN(sensitivity) || float.IsInfinity(sensitivity)) return Vector2.zero;
            angularVelocity = Vector3.ClampMagnitude(angularVelocity, 20f);
            float scale = Mathf.Clamp(sensitivity, .2f, 2f) * Mathf.Rad2Deg * Mathf.Min(deltaTime, .1f);
            return new Vector2(angularVelocity.y, -angularVelocity.x) * scale;
        }

        internal static void CheckMobileInputValidation()
        {
            var insetArea = new Rect(80f, 60f, 1000f, 1800f);
            var insetButton = SafeAreaPointRect(insetArea, 1200f, 1920f, .86f, .22f, 120f);
            var fullButton = SafeAreaPointRect(new Rect(0f, 0f, 1200f, 1920f), 1200f, 1920f, .86f, .22f, 120f);
            if (!IsValidLookDelta(new Vector2(12f, -8f), 1920f) ||
                IsValidLookDelta(new Vector2(float.NaN, 0f), 1920f) ||
                IsValidLookDelta(new Vector2(float.PositiveInfinity, 0f), 1920f) ||
                IsValidLookDelta(Vector2.one * 1000f, 1920f) ||
                IsValidLookDelta(Vector2.one, 0f) ||
                ScaleLookDelta(new Vector2(12f, -8f), 1920f) != new Vector2(6.75f, -4.5f) ||
                ScaleLookDelta(new Vector2(float.NaN, 0f), 1920f) != Vector2.zero ||
                ScaleGyroDelta(new Vector3(1f, 2f, 0f), .5f, 1f) != new Vector2(2f, -1f) * (Mathf.Rad2Deg * .1f) ||
                ScaleGyroDelta(new Vector3(float.NaN, 0f, 0f), .02f, 1f) != Vector2.zero ||
                ScaleGyroDelta(Vector3.one * 10000f, .02f, 1f).magnitude > 20f * Mathf.Rad2Deg * .02f + .001f ||
                insetButton.xMin < insetArea.xMin || insetButton.yMin < insetArea.yMin ||
                insetButton.xMax > insetArea.xMax || insetButton.yMax > insetArea.yMax ||
                insetButton == fullButton ||
                SafeAreaPointRect(new Rect(0f, 0f, 0f, 0f), 1200f, 1920f, .86f, .22f, 120f).xMin < 0f)
                throw new System.InvalidOperationException("Проверка дельты мобильного обзора");
            if (GetLayoutScale(.1f) != .75f || GetLayoutScale(2f) != 1.4f ||
                GetLayoutScale(float.NaN) != 1f ||
                JoystickMovement(Vector2.zero, 100f) != Vector2.zero ||
                JoystickMovement(new Vector2(11f, 0f), 100f) != Vector2.zero ||
                JoystickMovement(new Vector2(200f, 0f), 100f) != Vector2.right ||
                Mathf.Abs(JoystickMovement(new Vector2(56f, 0f), 100f).x - .5f) > .001f ||
                JoystickMovement(new Vector2(float.NaN, 0f), 100f) != Vector2.zero ||
                ScaleLookDelta(new Vector2(60f, -30f), 720f) !=
                ScaleLookDelta(new Vector2(120f, -60f), 1440f))
                throw new System.InvalidOperationException("Проверка движения и чувствительности камеры");

            foreach (var safeArea in new[]
            {
                new Rect(0f, 0f, 320f, 568f),
                new Rect(0f, 0f, 480f, 240f),
                new Rect(40f, 12f, 844f, 366f),
                new Rect(40f, 20f, 2300f, 1060f),
                new Rect(0f, 0f, 854f, 480f),
                new Rect(48f, 12f, 1024f, 768f)
            })
            foreach (bool mirrored in new[] { false, true })
            foreach (float scale in new[] { .75f, 1f, 1.4f })
            {
                var layout = new ControlLayout(safeArea, mirrored, scale);
                var controls = new[] { layout.MoveZone, layout.Jump, layout.Sprint, layout.Attack, layout.Rotate };
                for (int i = 0; i < controls.Length; i++)
                {
                    Rect control = controls[i];
                    if (control.xMin < safeArea.xMin - .01f || control.yMin < safeArea.yMin - .01f ||
                        control.xMax > safeArea.xMax + .01f || control.yMax > safeArea.yMax + .01f)
                        throw new System.InvalidOperationException("Сенсорная зона выходит за безопасную область");
                    for (int j = 0; j < i; j++)
                        if (control.Overlaps(controls[j]))
                            throw new System.InvalidOperationException("Пересечение сенсорных зон");
                }
                foreach (Vector2 startPoint in new[] { layout.MoveZone.min, layout.MoveZone.max, layout.Home })
                {
                    Rect joystick = layout.Joystick(layout.FloatingCenter(startPoint));
                    if (joystick.xMin < layout.MoveZone.xMin - .01f || joystick.yMin < layout.MoveZone.yMin - .01f ||
                        joystick.xMax > layout.MoveZone.xMax + .01f || joystick.yMax > layout.MoveZone.yMax + .01f)
                        throw new System.InvalidOperationException("Плавающий джойстик выходит из своей зоны");
                }
            }
        }

        // R12: the thumb actions (attack/jump/sprint/rotate) live on
        // the right side of the default right-handed layout while the joystick
        // stays on the left; the mirrored layout is their exact horizontal
        // reflection. The buttons stay inside the Safe Area, never overlap the
        // joystick envelope or one another, and meet the compact touch-target
        // metrics (jump/attack are primary thumb actions, sprint and rotate are smaller).
        internal static void CheckActionButtonsRight()
        {
            foreach (Rect safe in new[]
            {
                new Rect(0f, 0f, 1136f, 640f), new Rect(0f, 0f, 1280f, 720f),
                new Rect(0f, 0f, 1334f, 750f), new Rect(0f, 0f, 1920f, 1080f),
                new Rect(0f, 0f, 2208f, 1080f), new Rect(0f, 0f, 2340f, 1080f),
                new Rect(0f, 0f, 2400f, 1080f), new Rect(0f, 0f, 2556f, 1179f),
                new Rect(0f, 0f, 2796f, 1290f)
            })
            foreach (bool mirrored in new[] { false, true })
            foreach (float scale in new[] { .75f, 1f, 1.4f })
            {
                var layout = new ControlLayout(safe, mirrored, scale);
                Rect[] actions = { layout.Attack, layout.Jump, layout.Sprint, layout.Rotate };

                // Actions sit entirely on the thumb half; the joystick is opposite.
                bool actionsRight = !mirrored;
                foreach (Rect action in actions)
                {
                    if (actionsRight ? action.xMin < safe.center.x : action.xMax > safe.center.x)
                        throw new System.InvalidOperationException("Кнопка действия не на нужной стороне экрана");
                    if (action.xMin < safe.xMin - .01f || action.yMin < safe.yMin - .01f ||
                        action.xMax > safe.xMax + .01f || action.yMax > safe.yMax + .01f)
                        throw new System.InvalidOperationException("Кнопка действия выходит за безопасную область");
                    if (action.Overlaps(layout.MoveZone))
                        throw new System.InvalidOperationException("Кнопка действия пересекает зону джойстика");
                }
                for (int i = 0; i < actions.Length; i++)
                    for (int j = 0; j < i; j++)
                        if (actions[i].Overlaps(actions[j]))
                            throw new System.InvalidOperationException("Пересечение кнопок действий");

                if (actionsRight ? layout.Home.x >= safe.center.x : layout.Home.x <= safe.center.x)
                    throw new System.InvalidOperationException("Джойстик не на противоположной от кнопок стороне");

                RequireActionSize(layout.Jump, primary: true, safe);
                RequireActionSize(layout.Attack, primary: true, safe);
                RequireActionSize(layout.Sprint, primary: false, safe);
                RequireActionSize(layout.Rotate, primary: false, safe);
            }
        }

        private static void RequireActionSize(Rect rect, bool primary, Rect safe)
        {
            float floor = primary ? IslandTheme.Compact.MinPrimaryAction : IslandTheme.Compact.MinTouchTarget;
            if (Mathf.Min(rect.width, rect.height) < floor)
                throw new System.InvalidOperationException(
                    "Кнопка действия меньше порога зоны касания на " + safe.width + "x" + safe.height);
        }

        private static bool IsLiveTouch(Contact touch) =>
            touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;

        private void Update()
        {
            if (SandboxNetwork.Dedicated) return;
            if (!active) return;
            blockedThisFrame = false;
            if (!inventory) inventory = GetComponent<PlayerInventory>();
            if (!gatherer) gatherer = GetComponent<ResourceGatherer>();
            if (!builder) builder = GetComponent<HouseBuilder>();
            if (!pause) pause = GetComponent<GamePause>();
            if (!network) network = GetComponent<SandboxNetwork>();
            ControlLayout layout = Layout;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            if (!hasLayout || !layout.Matches(lastLayout) || lastScreenSize != screenSize ||
                lastOrientation != Screen.orientation)
            {
                lastLayout = layout;
                lastScreenSize = screenSize;
                lastOrientation = Screen.orientation;
                hasLayout = true;
                ResetInput();
                return;
            }
            if (suspended || unfocused || GamePause.Paused || SurvivalVitals.Waiting)
            {
                ResetInput();
                return;
            }

            bool inventoryOpen = inventory && inventory.IsOpen;
            bool mapOpen = MapOpen;
            ReadContacts();
            var touches = contacts;
            consumedStarts.Clear();

            // Panel switches are handled before context actions or game input.
            // A simultaneous contact cannot initiate an attack or place an item
            // when the same frame opens or closes the map or pause menu.
            foreach (var touch in touches)
            {
                if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                if (pause && pause.HandleTouch(touch.screenPosition))
                {
                    ResetInput();
                    return;
                }
            }
            if (NetworkLoading)
            {
                ResetInput();
                return;
            }
            if (!inventoryOpen)
            {
                foreach (var touch in touches)
                {
                    if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                    if ((inventory && inventory.HandleGameplayMapTouch(touch.screenPosition)) ||
                        (network && network.HandleGameplayMapTouch(touch.screenPosition)))
                    {
                        ResetInput();
                        return;
                    }
                }
            }

            var hud = GameplayHudLayout.Current;
            if (!mapOpen && inventory)
            {
                foreach (var touch in touches)
                {
                    if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                    Vector2 guiPoint = new Vector2(touch.screenPosition.x, Screen.height - touch.screenPosition.y);
                    if ((hud.Tab(HudTab.Inventory).Contains(guiPoint) || hud.Tab(HudTab.Craft).Contains(guiPoint)) &&
                        inventory.HandleTouch(touch.screenPosition))
                    {
                        ResetInput();
                        return;
                    }
                }
            }

            if (inventoryOpen && inventory.InventoryPanelOpen)
            {
                // A single finger owns the inventory gesture through release. All other
                // contacts are consumed by the open panel, including those outside it.
                int owner = inventory.InventoryPointerId;
                if (owner >= 0)
                {
                    bool found = false;
                    foreach (var touch in touches)
                    {
                        if (touch.touchId != owner || touch.phase == TouchPhase.Began) continue;
                        found = true;
                        inventory.HandleInventoryPointer(owner, touch.screenPosition, touch.phase);
                        break;
                    }
                    if (!found) inventory.CancelInventoryPointer();
                }
                else
                {
                    foreach (var touch in touches)
                    {
                        if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                        inventory.HandleInventoryPointer(touch.touchId, touch.screenPosition, touch.phase);
                        break;
                    }
                }
                ResetInput(false);
                return;
            }

            // Construction tabs switch the entire context panel before other touches act.
            if (!inventoryOpen && !mapOpen && builder)
            {
                foreach (var touch in touches)
                {
                    if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                    Vector2 guiPoint = new Vector2(touch.screenPosition.x, Screen.height - touch.screenPosition.y);
                    if ((hud.Tab(HudTab.Build).Contains(guiPoint) || builder.Active && hud.Tab(HudTab.Maintenance).Contains(guiPoint)) &&
                        builder.HandleTouch(touch.screenPosition))
                    {
                        ResetInput();
                        return;
                    }
                }
            }

            // A second finger must not hit something if the first consumed the last station.
            bool stationAtStart = inventory && inventory.StationPlacementActive;
            // Remaining UI contacts claim their starts before game contacts are assigned.
            foreach (var touch in touches)
            {
                if (touch.phase != TouchPhase.Began || !layout.Safe.Contains(touch.screenPosition)) continue;
                Vector2 point = touch.screenPosition;
                if (mapOpen) continue;
                if (!inventoryOpen && network && network.BlocksMobileHudTouch(point))
                {
                    consumedStarts.Add(touch.touchId);
                    continue;
                }
                if (inventory && inventory.HandleTouch(point))
                {
                    consumedStarts.Add(touch.touchId);
                    if (inventoryOpen || inventory.IsOpen != inventoryOpen)
                    {
                        ResetInput();
                        return;
                    }
                    continue;
                }
                if (builder && builder.HandleTouch(point))
                    consumedStarts.Add(touch.touchId);
            }
            if (inventoryOpen || mapOpen)
            {
                ResetInput();
                return;
            }

            // Release old owners before assigning new starts. A finger crossing
            // another control retains its original role until release.
            bool StillHeld(int id)
            {
                if (id < 0) return false;
                foreach (var touch in touches)
                    if (touch.touchId == id && IsLiveTouch(touch) && touch.phase != TouchPhase.Began)
                        return true;
                return false;
            }
            if (!StillHeld(moveId)) { moveId = -1; movement = Vector2.zero; }
            if (!StillHeld(lookId))
            {
                foreach (var touch in touches)
                    if (touch.touchId == lookId && touch.phase == TouchPhase.Ended)
                        player.AddLook(ScaleLookDelta(touch.screenPosition - lastLookPosition, Screen.height));
                lookId = -1;
            }
            if (!StillHeld(sprintId)) sprintId = -1;
            bool replacingAttack = stationAtStart || (builder && builder.Active) || (inventory && inventory.StationPlacementActive);
            if (!StillHeld(attackId) || replacingAttack) attackId = -1;
            if (!StillHeld(jumpId)) jumpId = -1;

            foreach (var touch in touches)
            {
                if (!IsLiveTouch(touch)) continue;
                int id = touch.touchId;
                Vector2 point = touch.screenPosition;
                if (touch.phase == TouchPhase.Began)
                {
                    if (consumedStarts.Contains(id) || !layout.Safe.Contains(point) ||
                        Screen.height - point.y < hud.Tab(HudTab.Inventory).yMax + hud.Gap) continue;
                    if (layout.Attack.Contains(point))
                    {
                        // A disabled placement target still owns the entire contact.
                        if (replacingAttack || attackId >= 0) continue;
                        attackId = id;
                        if (lookId < 0) { lookId = id; lastLookPosition = point; }
                    }
                    else if (replacingAttack && layout.Rotate.Contains(point)) continue;
                    else if (layout.Jump.Contains(point))
                    {
                        if (jumpId < 0) { jumpId = id; player.Jump(); }
                    }
                    else if (layout.Sprint.Contains(point))
                    {
                        if (sprintId < 0) sprintId = id;
                    }
                    else if (layout.MoveZone.Contains(point))
                    {
                        if (moveId < 0)
                        {
                            moveId = id;
                            origin = point;
                            joystickCenter = layout.FloatingCenter(point);
                        }
                    }
                    else if (lookId < 0)
                    {
                        lookId = id;
                        lastLookPosition = point;
                    }
                }
                if (id == moveId) movement = JoystickMovement(point - origin, layout.Radius);
                if (id == lookId)
                {
                    player.AddLook(ScaleLookDelta(point - lastLookPosition, Screen.height));
                    lastLookPosition = point;
                }
            }
            player.SetMove(movement);
            sprintSwipe = false;
            if (moveId >= 0 && movement.y > .83f)
                foreach (var contact in touches)
                    if (contact.touchId == moveId && contact.screenPosition.y - origin.y > layout.Radius * 1.18f)
                        sprintSwipe = true;
            player.SetSprint(sprintId >= 0 || sprintSwipe);
        }

        private void LateUpdate()
        {
            // The camera has consumed this frame's look input before aiming the attack.
            if (active && !GameplayInputBlocked && attackId >= 0 && gatherer &&
                (!builder || !builder.Active) && (!inventory || !inventory.StationPlacementActive))
                gatherer.Gather();
        }

        private void OnGUI()
        {
            if (SurvivalVitals.Waiting) return;
            if (!active || GamePause.Paused || NetworkLoading || MapOpen ||
                (inventory && inventory.IsOpen) || Event.current.type != EventType.Repaint) return;
            using var theme = IslandTheme.UseGuiSkin();
            if (!vitals) vitals = GetComponent<SurvivalVitals>();
            ControlLayout layout = Layout;
            bool held = moveId >= 0;
            Vector2 center = held ? joystickCenter : layout.Home;
            float now = Time.unscaledTime;
            float elapsed = now - paintedAt;
            if (held || elapsed < 0f || elapsed > .35f || !paintedLayout.Matches(layout))
            {
                paintedCenter = center;
                paintedMovement = movement;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-elapsed / .045f);
                paintedCenter = Vector2.Lerp(paintedCenter, center, blend);
                paintedMovement = Vector2.Lerp(paintedMovement, Vector2.zero, blend);
            }
            paintedAt = now;
            paintedLayout = layout;
            float knobRadius = layout.Radius * .385f;
            Vector2 knob = paintedCenter + paintedMovement * layout.Radius * .615f;
            bool moving = held && movement.sqrMagnitude > .0001f;
            bool returning = !held && paintedMovement.sqrMagnitude > .0001f;
            HudArtwork.Joystick(ToGuiSafeArea(layout.Joystick(paintedCenter), Screen.height),
                ToGuiSafeArea(new Rect(knob.x - knobRadius, knob.y - knobRadius,
                    knobRadius * 2f, knobRadius * 2f), Screen.height),
                IslandArt.State(!GameplayInputBlocked, moving, held && !moving),
                IslandArt.State(!GameplayInputBlocked, returning, held));
            DrawAction(layout.Jump, "jump", "Прыжок", jumpId >= 0, !vitals || vitals.Stamina >= 8f);
            if ((!builder || !builder.Active) && (!inventory || !inventory.StationPlacementActive))
            {
                bool enabled = gatherer && gatherer.GatherReady && vitals && vitals.Health > 0f &&
                    vitals.Stamina >= SurvivalVitals.MeleeStaminaCost;
                float cooldown = gatherer ? gatherer.CooldownRemaining : 0f;
                Rect attack = DrawAction(layout.Attack, "attack", "Удар", attackId >= 0, enabled, cooldown > 0f);
                IslandArt.Cooldown(attack, cooldown);
            }
            DrawAction(layout.Sprint, "run", "Бег", sprintId >= 0, !vitals || vitals.CanSprint, sprintSwipe);
        }

        private Rect DrawAction(Rect rect, string icon, string label, bool pressed, bool enabled, bool activeState = false)
        {
            return HudArtwork.Action(ToGuiSafeArea(rect, Screen.height), icon, label,
                IslandArt.State(!GameplayInputBlocked && enabled, activeState, pressed));
        }
    }
}
