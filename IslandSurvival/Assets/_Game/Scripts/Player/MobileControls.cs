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
        private Rect GatherRect => new Rect(Screen.width * .86f, Screen.height * .39f, Radius, Radius);
        private int moveId = -1, lookId = -1, sprintId = -1, attackId = -1;
        private Vector2 origin, movement;
        private bool active;
        private float Radius => Screen.height * .09f;
        private Vector2 Home => new Vector2(Screen.width * .15f, Screen.height * .22f);
        private Rect JumpRect => new Rect(Screen.width * .86f, Screen.height * .22f, Radius, Radius);
        private Rect SprintRect => new Rect(Screen.width * .74f, Screen.height * .12f, Radius, Radius);

        private void OnEnable()
        {
            player = GetComponent<PlayerController>();
            gatherer = GetComponent<ResourceGatherer>();
            inventory = GetComponent<PlayerInventory>();
            active = Application.isMobilePlatform || showInEditor;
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
            if (player) { player.SetMove(Vector2.zero); player.SetSprint(false); }
        }

        private void Update()
        {
            if (!active) return;
            if (!inventory) inventory = GetComponent<PlayerInventory>();
            if (!gatherer) gatherer = GetComponent<ResourceGatherer>();
            if (inventory && inventory.IsOpen) ResetInput();
            bool moveSeen = false, lookSeen = false, sprintSeen = false, attackSeen = false;
            foreach (var touch in Touch.activeTouches)
            {
                int id = touch.touchId;
                Vector2 p = touch.screenPosition;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) continue;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    if (inventory && inventory.HandleTouch(p)) continue;
                    var builder = GetComponent<HouseBuilder>();
                    if (builder && builder.HandleTouch(p)) continue;
                    if (GatherRect.Contains(p)) { if (attackId < 0) attackId = id; }
                    else if (JumpRect.Contains(p)) player.Jump();
                    else if (SprintRect.Contains(p) && sprintId < 0) sprintId = id;
                    else if (p.x < Screen.width * .45f && moveId < 0)
                    { moveId = id; origin = p; }
                    else if (p.x >= Screen.width * .45f && lookId < 0) lookId = id;
                }
                if (id == moveId)
                {
                    moveSeen = true;
                    movement = Vector2.ClampMagnitude((p - origin) / Radius, 1f);
                }
                if (id == lookId)
                {
                    lookSeen = true;
                    player.AddLook(touch.delta * (1080f / Screen.height));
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

        private void OnGUI()
        {
            if (!active || (inventory && inventory.IsOpen)) return;
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, .55f);
            Vector2 center = moveId >= 0 ? origin : Home;
            Draw(new Rect(center.x - Radius, center.y - Radius, Radius * 2, Radius * 2), "");
            Vector2 knob = center + movement * Radius * .65f;
            Draw(new Rect(knob.x - Radius * .35f, knob.y - Radius * .35f, Radius * .7f, Radius * .7f), "");
            Draw(JumpRect, "ПРЫЖОК");
            Draw(GatherRect, "УДАР");
            Draw(SprintRect, "БЕГ");
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
            GUI.color = previous;
        }

        private static void Draw(Rect rect, string label)
        {
            rect.y = Screen.height - rect.y - rect.height;
            GUI.Box(rect, label);
        }
    }
}
