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
        private float Radius => Screen.height * .115f;
        private Vector2 Home => new Vector2(Screen.width * .15f, Screen.height * .22f);
        private Rect JumpRect => new Rect(Screen.width * .86f, Screen.height * .22f, Radius, Radius);
        private Rect SprintRect => new Rect(Screen.width * .74f, Screen.height * .12f, Radius, Radius);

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

        internal static void CheckMobileInputValidation()
        {
            if (!IsValidLookDelta(new Vector2(12f, -8f), 1920f) ||
                IsValidLookDelta(new Vector2(float.NaN, 0f), 1920f) ||
                IsValidLookDelta(new Vector2(float.PositiveInfinity, 0f), 1920f) ||
                IsValidLookDelta(Vector2.one * 1000f, 1920f) ||
                IsValidLookDelta(Vector2.one, 0f) ||
                ScaleLookDelta(new Vector2(12f, -8f), 1920f) != new Vector2(6.75f, -4.5f) ||
                ScaleLookDelta(new Vector2(float.NaN, 0f), 1920f) != Vector2.zero)
                throw new System.InvalidOperationException("Проверка дельты мобильного обзора");
        }

        private void Update()
        {
            if (!active) return;
            if(GamePause.Paused){ResetInput();return;}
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
                    var pause=GetComponent<GamePause>();if(pause&&pause.HandleTouch(p))continue;
                    if (inventory && inventory.HandleTouch(p)) continue;
                    var builder = GetComponent<HouseBuilder>();
                    if (builder && builder.HandleTouch(p)) continue;
                    if (inventory && inventory.IsOpen) continue;
                    if (GatherRect.Contains(p) && (!builder || !builder.Active)) { if (attackId < 0) attackId = id; }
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
            if (GamePause.Paused || !active || (inventory && inventory.IsOpen)) return;
            Vector2 center=moveId>=0?origin:Home;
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
            GUI.color=pressed?new Color(.83f,.59f,.30f,.85f):new Color(.75f,.78f,.77f,.48f);
            GUI.DrawTexture(rect,Circle());
            GUI.color=new Color(.08f,.11f,.12f,.72f);
            GUI.DrawTexture(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),Circle());
            GUI.color=Color.white;
            if(actionLabel==null) actionLabel=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
            actionLabel.fontSize=Mathf.Max(12,Mathf.RoundToInt(rect.height*.20f));
            GUI.Label(rect,label,actionLabel);
            GUI.color=old;
        }
    }
}
