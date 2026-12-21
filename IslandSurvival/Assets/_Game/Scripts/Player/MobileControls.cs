using IslandSurvival.UI;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class MobileControls : MonoBehaviour
    {
        [SerializeField] private bool showInEditor;
        private PlayerController player;
        private ResourceGatherer gatherer;
        private PlayerInventory inventory;
        private bool rightHanded => PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0;
        private float layoutScale => GetLayoutScale(PlayerPrefs.GetFloat("game.mobileControlScale", 1f));
        private Rect GatherRect => SafeRect(rightHanded ? .14f : .86f, .43f);
        private int moveId = -1, lookId = -1, sprintId = -1, attackId = -1;
        private Vector2 origin, movement;
        private bool active;
        private float Radius => LayoutRadius(SafeArea, layoutScale);
        internal bool UsesTouchHud => active;
        internal static float LayoutRadius(Rect area, float scale) =>
            Mathf.Min(Mathf.Min(area.width, area.height) * .115f,
                Mathf.Min(area.width * .14f, area.height * .18f)) * GetLayoutScale(scale);
        private Rect SafeArea => Screen.safeArea.width > 0f && Screen.safeArea.height > 0f
            ? Screen.safeArea : new Rect(0f, 0f, Screen.width, Screen.height);
        internal static Rect ToGuiSafeArea(Rect safeArea, float screenHeight) =>
            new Rect(safeArea.xMin, screenHeight - safeArea.yMax, safeArea.width, safeArea.height);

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
                throw new System.InvalidOperationException("Проверка адаптации интерфейса к safe area");

            foreach (var area in new[]
            {
                new Rect(0f, 0f, 320f, 568f),
                new Rect(48f, 24f, 320f, 568f),
                new Rect(0f, 0f, 568f, 320f),
                new Rect(40f, 12f, 844f, 366f)
            })
            {
                float radius = Mathf.Min(Mathf.Min(area.width, area.height) * .115f,
                    Mathf.Min(area.width * .14f, area.height * .18f)) * GetLayoutScale(1.4f);
                foreach (float x in new[] { .15f, .85f })
                {
                    Vector2 center = ClampJoystickCenter(
                        new Vector2(area.xMin + area.width * x, area.yMin + area.height * .22f), area, radius);
                    Rect joystick = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
                    if (joystick.xMin < area.xMin || joystick.yMin < area.yMin ||
                        joystick.xMax > area.xMax || joystick.yMax > area.yMax)
                        throw new System.InvalidOperationException("Джойстик выходит за Safe Area при максимальном масштабе");
                }
            }
        }
        private Vector2 Home => SafePoint(rightHanded ? .85f : .15f, .22f);
        private Rect JumpRect => SafeRect(rightHanded ? .14f : .86f, .24f);
        private Rect SprintRect => SafeRect(rightHanded ? .26f : .74f, .05f);

        internal static float GetLayoutScale(float scale) =>
            float.IsNaN(scale) || float.IsInfinity(scale) ? 1f : Mathf.Clamp(scale, .75f, 1.4f);

        internal static bool IsMovementTouch(Vector2 point, float screenWidth, bool rightHandedLayout) =>
            screenWidth > 0f && (rightHandedLayout ? point.x >= screenWidth * .55f : point.x < screenWidth * .45f);

        internal static bool IsMovementTouch(Vector2 point, Rect safeArea, bool rightHandedLayout)
        {
            if (safeArea.width <= 0f || safeArea.height <= 0f || !safeArea.Contains(point)) return false;
            return rightHandedLayout ? point.x >= safeArea.center.x : point.x < safeArea.center.x;
        }

        // Touch coordinates use a bottom-left origin, matching Screen.safeArea.
        // OnGUI converts the resulting rects back to its top-left origin in Draw.
        private Vector2 SafePoint(float x, float y)
        {
            var area = SafeArea;
            return new Vector2(area.xMin + area.width * x, area.yMin + area.height * y);
        }

        private Rect SafeRect(float x, float y)
        {
            var point = SafePoint(x, y);
            var area = SafeArea;
            float size = Mathf.Min(Radius, Mathf.Min(area.width, area.height));
            return new Rect(Mathf.Clamp(point.x, area.xMin, area.xMax - size),
                Mathf.Clamp(point.y, area.yMin, area.yMax - size), size, size);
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
            inventory = GetComponent<PlayerInventory>();
            active = Application.isMobilePlatform || showInEditor;
            // Enhanced Touch uses paired Enable/Disable calls for its global
            // lifetime; each active consumer must own one matching reference.
            if (active) EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            if (active) EnhancedTouchSupport.Disable();
            ResetInput();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) ResetInput();
        }

        private void ResetInput()
        {
            moveId = lookId = sprintId = attackId = -1;
            movement = Vector2.zero;
            if (player) player.ResetMobileLook();
            if (player) { player.SetMove(Vector2.zero); player.SetSprint(false); }
        }

        internal static bool IsValidLookDelta(Vector2 delta, float screenHeight)
        {
            return screenHeight > 0f && !float.IsNaN(screenHeight) && !float.IsInfinity(screenHeight) &&
                !float.IsNaN(delta.x) && !float.IsInfinity(delta.x) &&
                !float.IsNaN(delta.y) && !float.IsInfinity(delta.y) && delta.sqrMagnitude <= 250000f;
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
                !IsMovementTouch(new Vector2(900f, 300f), 1200f, true) ||
                IsMovementTouch(new Vector2(300f, 300f), 1200f, true) ||
                !IsMovementTouch(new Vector2(300f, 300f), 1200f, false) ||
                IsMovementTouch(new Vector2(900f, 300f), 1200f, false) ||
                !IsMovementTouch(new Vector2(700f, 400f), insetArea, true) ||
                IsMovementTouch(new Vector2(500f, 400f), insetArea, true) ||
                !IsMovementTouch(new Vector2(500f, 400f), insetArea, false) ||
                IsMovementTouch(new Vector2(40f, 400f), insetArea, false) ||
                IsMovementTouch(new Vector2(1100f, 400f), insetArea, true) ||
                IsMovementTouch(new Vector2(500f, 400f), new Rect(0f, 0f, 0f, 0f), false))
                throw new System.InvalidOperationException("Проверка раскладки сенсорного управления");

            foreach (var safeArea in new[]
            {
                new Rect(0f, 0f, 640f, 900f),
                new Rect(80f, 40f, 1080f, 2250f),
                new Rect(40f, 20f, 2300f, 1060f),
                new Rect(0f, 0f, 854f, 480f)
            })
            {
                foreach (bool right in new[] { false, true })
                {
                    float radius = Mathf.Min(Mathf.Min(safeArea.width, safeArea.height) * .115f,
                        Mathf.Min(safeArea.width * .14f, safeArea.height * .18f)) * GetLayoutScale(1.4f);
                    Rect jump = SafeAreaPointRect(safeArea, 2400f, 2400f, right ? .14f : .86f,
                        .24f, radius);
                    Rect sprint = SafeAreaPointRect(safeArea, 2400f, 2400f, right ? .26f : .74f,
                        .05f, radius);
                    Rect gather = SafeAreaPointRect(safeArea, 2400f, 2400f, right ? .14f : .86f,
                        .43f, radius);
                    Vector2 joystickCenter = ClampJoystickCenter(new Vector2(
                        safeArea.xMin + safeArea.width * (right ? .85f : .15f),
                        safeArea.yMin + safeArea.height * .22f), safeArea, radius);
                    Rect joystick = new Rect(joystickCenter.x - radius, joystickCenter.y - radius,
                        radius * 2f, radius * 2f);
                    if (jump.Overlaps(sprint) || jump.Overlaps(gather) || sprint.Overlaps(gather) ||
                        joystick.Overlaps(jump) || joystick.Overlaps(sprint) || joystick.Overlaps(gather) ||
                        jump.xMin < safeArea.xMin || jump.yMin < safeArea.yMin ||
                        jump.xMax > safeArea.xMax || jump.yMax > safeArea.yMax ||
                        sprint.xMin < safeArea.xMin || sprint.yMin < safeArea.yMin ||
                        sprint.xMax > safeArea.xMax || sprint.yMax > safeArea.yMax ||
                        gather.xMin < safeArea.xMin || gather.yMin < safeArea.yMin ||
                        gather.xMax > safeArea.xMax || gather.yMax > safeArea.yMax ||
                        joystick.xMin < safeArea.xMin || joystick.yMin < safeArea.yMin ||
                        joystick.xMax > safeArea.xMax || joystick.yMax > safeArea.yMax)
                        throw new System.InvalidOperationException("Мобильные кнопки или джойстик перекрываются либо выходят за Safe Area");
                }
            }
        }

        private void Update()
        {
            if (!active) return;
            if(GamePause.Paused){ResetInput();return;}
            if (!inventory) inventory = GetComponent<PlayerInventory>();
            if (!gatherer) gatherer = GetComponent<ResourceGatherer>();
            var network = GetComponent<SandboxNetwork>();
            bool mapOpen = (inventory && inventory.GameplayMapOpen) || (network && network.GameplayMapOpen);
            bool inventoryWasOpen = inventory && inventory.IsOpen;
            if (mapOpen || inventoryWasOpen) ResetInput();
            bool moveSeen = false, lookSeen = false, sprintSeen = false, attackSeen = false;
            foreach (var touch in Touch.activeTouches)
            {
                int id = touch.touchId;
                Vector2 p = touch.screenPosition;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) continue;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    var pause = GetComponent<GamePause>();
                    if (pause && pause.HandleTouch(p))
                    {
                        if (GamePause.Paused) { ResetInput(); return; }
                        continue;
                    }
                    if (mapOpen) continue;
                    if ((!inventory || !inventory.IsOpen) && network && network.BlocksMobileHudTouch(p)) continue;
                    if (inventory && inventory.HandleTouch(p))
                    {
                        if (!inventoryWasOpen && inventory.IsOpen) { ResetInput(); return; }
                        continue;
                    }
                    var builder = GetComponent<HouseBuilder>();
                    if (builder && builder.HandleTouch(p)) continue;
                    if (inventory && inventory.IsOpen) continue;
                    var safeArea = SafeArea;
                    if (!safeArea.Contains(p)) continue;
                    if (GatherRect.Contains(p) && (!builder || !builder.Active)) { if (attackId < 0) attackId = id; }
                    else if (JumpRect.Contains(p)) player.Jump();
                    else if (SprintRect.Contains(p) && sprintId < 0) sprintId = id;
                    else if (IsMovementTouch(p, safeArea, rightHanded) && moveId < 0)
                    { moveId = id; origin = p; }
                    else if (!IsMovementTouch(p, safeArea, rightHanded) && lookId < 0) lookId = id;
                }
                if (id == moveId)
                {
                    moveSeen = true;
                    movement = Vector2.ClampMagnitude((p - origin) / Radius, 1f);
                }
                if (id == lookId)
                {
                    lookSeen = true;
                    player.AddLook(ScaleLookDelta(touch.delta, Screen.height));
                }
                if (id == sprintId) sprintSeen = true;
                if (id == attackId) { attackSeen = true; if (gatherer) gatherer.Gather(); }
            }
            if (!moveSeen) { moveId = -1; movement = Vector2.zero; }
            if (!lookSeen) lookId = -1;
            if (!sprintSeen) sprintId = -1;
            if (!attackSeen) attackId = -1;
            player.SetMove(movement);
            player.SetSprint(sprintSeen);
        }

        private Texture2D circle;
        private GUIStyle actionLabel;
        private Texture2D Circle()
        {
            if(circle) return circle;
            const int size=128;
            circle=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f;
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01((1-d)*size*.5f));
            }
            circle.SetPixels(pixels);circle.Apply(false,true);return circle;
        }
        private void OnDestroy(){if(circle) Destroy(circle);}
        private void OnGUI()
        {
            if (GamePause.Paused || !active || (inventory && (inventory.IsOpen || inventory.GameplayMapOpen))) return;
            var network = GetComponent<SandboxNetwork>();
            if (network && network.GameplayMapOpen) return;
            using var theme = IslandTheme.UseGuiSkin();
            Vector2 center=ClampJoystickCenter(moveId>=0?origin:Home,SafeArea,Radius);
            Draw(new Rect(center.x-Radius,center.y-Radius,Radius*2,Radius*2),"",false);
            Vector2 knob=center+movement*Radius*.65f;
            Draw(new Rect(knob.x-Radius*.35f,knob.y-Radius*.35f,Radius*.7f,Radius*.7f),"",moveId>=0);
            Draw(JumpRect,"Прыжок",false);
            var builder=GetComponent<HouseBuilder>();
            if(!builder || !builder.Active) Draw(GatherRect,"Удар",attackId>=0);
            Draw(SprintRect,"Бег",sprintId>=0);
        }
        private void Draw(Rect rect,string label,bool pressed)
        {
            rect.y=Screen.height-rect.y-rect.height;
            var old=GUI.color;
            GUI.color=pressed?IslandTheme.WithAlpha(IslandTheme.Accent,.85f):IslandTheme.WithAlpha(IslandTheme.MutedText,.48f);
            GUI.DrawTexture(rect,Circle());
            GUI.color=IslandTheme.WithAlpha(IslandTheme.Panel,.72f);
            GUI.DrawTexture(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),Circle());
            GUI.color=Color.white;
            if(actionLabel==null) actionLabel=IslandTheme.CenteredLabel(false);
            actionLabel.fontSize=Mathf.Max(12,Mathf.RoundToInt(rect.height*.20f));
            GUI.Label(rect,label,actionLabel);
            GUI.color=old;
        }
    }
}
