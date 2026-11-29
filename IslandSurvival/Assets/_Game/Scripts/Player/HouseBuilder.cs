using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class HouseBuilder : MonoBehaviour
    {
        private enum Piece { Foundation, Wall, Doorway, Door, Roof }
        private static readonly int[] Costs = { 50, 30, 35, 25, 40 };
        private static readonly string[] Names = { "Foundation", "Wall", "Doorway", "Door", "Roof" };
        private sealed class Placed
        {
            public Piece Kind;
            public Vector3 Position;
            public int Rotation;
            public Transform Root;
        }
        private readonly List<Placed> placed = new List<Placed>();
        private PlayerInventory inventory;
        private Camera view;
        private Material timber, trim, ghost;
        private GameObject preview;
        private int selected, rotation;
        private bool valid;
        private Vector3 position;
        public bool Active { get; private set; }
        private Rect Button(int i) => new Rect(12 + i * (Screen.width * .125f), Screen.height * .13f, Screen.width * .12f, Screen.height * .085f);
        private Rect ToggleRect => new Rect(Screen.width * .25f, 12, Screen.width * .14f, Screen.height * .07f);
        private Rect PlaceRect => new Rect(Screen.width * .84f, Screen.height * .45f, Screen.width * .13f, Screen.height * .09f);
        private Rect RotateRect => new Rect(Screen.width * .84f, Screen.height * .34f, Screen.width * .13f, Screen.height * .09f);
        private void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            view = GetComponentInChildren<Camera>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            timber = new Material(shader) { color = new Color(.48f,.29f,.13f) };
            trim = new Material(shader) { color = new Color(.27f,.15f,.07f) };
            ghost = new Material(shader);
        }
        private void Toggle()
        {
            Active = !Active;
            if (!Active && preview) { Destroy(preview); preview = null; }
        }
        private void Select(int index)
        {
            if (selected == index) return;
            selected = index;
            if (preview) { Destroy(preview); preview = null; }
        }
        public void Interact() { if (view && Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 4f)) { var door = hit.collider.GetComponentInParent<WoodDoor>(); if (door) door.Toggle(); } }
        public bool HandleTouch(Vector2 p)
        {
            p.y = Screen.height - p.y;
            if (ToggleRect.Contains(p)) { Toggle(); return true; }
            if (!Active) { if (Application.isMobilePlatform && RotateRect.Contains(p)) { Interact(); return true; } return false; }
            for (int i=0;i<5;i++) if (Button(i).Contains(p)) { Select(i); return true; }
            if (PlaceRect.Contains(p)) { Place(); return true; }
            if (RotateRect.Contains(p)) { rotation = (rotation+1)%4; return true; }
            return false;
        }
        private void Update()
        {
            if (!inventory || !view) return;
            var k = Keyboard.current;
            if (k != null && !inventory.IsOpen && k.bKey.wasPressedThisFrame) Toggle();
            if (!Active || inventory.IsOpen)
            {
                if (!inventory.IsOpen && k != null && k.fKey.wasPressedThisFrame) Interact();
                if (preview) preview.SetActive(false);
                return;
            }
            if (k != null)
            {
                if (k.qKey.wasPressedThisFrame) Select((selected+4)%5);
                if (k.tKey.wasPressedThisFrame) Select((selected+1)%5);
                if (k.rKey.wasPressedThisFrame) rotation = (rotation+1)%4;
            }
            Refresh();
            if (k != null && k.eKey.wasPressedThisFrame) Place();
            if (!Application.isMobilePlatform && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) Place();
        }
        private void Refresh()
        {
            if (!preview) preview = Model((Piece)selected, true);
            preview.SetActive(true);
            valid = false;
            var ray = new Ray(view.transform.position, view.transform.forward);
            if (!Physics.Raycast(ray, out var hit, 9f, ~0, QueryTriggerInteraction.Ignore)) { preview.SetActive(false); return; }
            var kind = (Piece)selected;
            int angle = rotation;
            if (kind == Piece.Foundation)
            {
                position = new Vector3(Mathf.Round(hit.point.x/3)*3,hit.point.y,Mathf.Round(hit.point.z/3)*3);
                var terrain = Terrain.activeTerrain;
                if (terrain)
                {
                    position.y = terrain.SampleHeight(position)+terrain.transform.position.y;
                    valid = true;
                    for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                    {
                        var corner = position + new Vector3(x*1.4f,0,z*1.4f);
                        if (Mathf.Abs(terrain.SampleHeight(corner)+terrain.transform.position.y-position.y) > .65f) valid=false;
                    }
                }
                foreach(var p in placed) if(p.Kind==Piece.Foundation && Vector2.Distance(new Vector2(p.Position.x,p.Position.z),new Vector2(position.x,position.z))<2.9f) valid=false;
                if (Physics.CheckBox(position+Vector3.up*.35f,new Vector3(1.35f,.25f,1.35f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore)) valid=false;
            }
            else
            {
                Placed nearest = null;
                float distance = 4.5f;
                foreach(var p in placed)
                {
                    if (p.Kind != (kind==Piece.Door ? Piece.Doorway : Piece.Foundation)) continue;
                    float d = Vector3.Distance(hit.point,p.Position);
                    if(d<distance) { nearest=p; distance=d; }
                }
                if(nearest!=null)
                {
                    valid=true;
                    position=nearest.Position;
                    if(kind==Piece.Door) angle=nearest.Rotation;
                    else if(kind==Piece.Roof) position.y+=3.1f;
                    else position+=Quaternion.Euler(0,angle*90,0)*new Vector3(0,.4f,1.5f);
                    foreach(var p in placed)
                    {
                        if(Vector3.Distance(p.Position,position)>.12f) continue;
                        if(p.Kind==kind || ((kind==Piece.Wall || kind==Piece.Doorway) && (p.Kind==Piece.Wall || p.Kind==Piece.Doorway))) valid=false;
                    }
                }
                else position=hit.point;
            }
            valid &= inventory.Count(ResourceKind.Wood)>=Costs[selected];
            valid &= Vector3.Distance(transform.position,position)>1.1f;
            preview.transform.SetPositionAndRotation(position,Quaternion.Euler(0,angle*90,0));
            ghost.color=valid?new Color(.25f,.8f,.45f):new Color(.85f,.22f,.2f);
        }
        private void Place()
        {
            if (!Active || inventory.IsOpen) return;
            Refresh();
            if (!valid || !preview.activeSelf || !inventory.SpendWood(Costs[selected])) return;
            var root=Model((Piece)selected,false);
            root.transform.SetPositionAndRotation(preview.transform.position,preview.transform.rotation);
            placed.Add(new Placed { Kind=(Piece)selected, Position=root.transform.position, Rotation=Mathf.RoundToInt(root.transform.eulerAngles.y/90)%4, Root=root.transform });
            valid=false;
        }
        private GameObject Model(Piece kind,bool isPreview)
        {
            var root=new GameObject((isPreview?"Preview ":"Wood ")+kind);
            void Beam(Vector3 p,Vector3 s,bool dark=false)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.transform.SetParent(root.transform,false);
                obj.transform.localPosition=p; obj.transform.localScale=s;
                obj.GetComponent<Renderer>().sharedMaterial=isPreview?ghost:dark?trim:timber;
                if(isPreview) obj.GetComponent<Collider>().enabled=false;
            }
            if(kind==Piece.Foundation || kind==Piece.Roof)
            {
                for(int i=0;i<10;i++) Beam(new Vector3(-1.35f+i*.3f,kind==Piece.Foundation?.32f:0,0),new Vector3(.29f,.16f,3));
                for(int i=-1;i<=1;i++) Beam(new Vector3(0,kind==Piece.Foundation?.12f:-.16f,i*1.3f),new Vector3(3,.24f,.18f),true);
            }
            else if(kind==Piece.Wall || kind==Piece.Doorway)
            {
                for(int i=0;i<10;i++)
                {
                    float x=-1.35f+i*.3f;
                    bool opening=kind==Piece.Doorway && Mathf.Abs(x)<.65f;
                    Beam(new Vector3(x,opening?2.4f:1.35f,0),new Vector3(.29f,opening?.6f:2.7f,.16f));
                }
                for(int i=-1;i<=1;i+=2) Beam(new Vector3(i*1.43f,1.35f,0),new Vector3(.14f,2.7f,.24f),true);
                Beam(new Vector3(0,2.63f,0),new Vector3(3,.14f,.24f),true);
            }
            else
            {
                for(int i=0;i<4;i++) Beam(new Vector3(-.45f+i*.3f,1.02f,0),new Vector3(.29f,2.04f,.12f));
                Beam(new Vector3(0,.35f,.08f),new Vector3(1.2f,.14f,.1f),true);
                Beam(new Vector3(0,1.7f,.08f),new Vector3(1.2f,.14f,.1f),true);
                Beam(new Vector3(.45f,1.05f,.13f),new Vector3(.08f,.08f,.1f),true);
                if(!isPreview) root.AddComponent<WoodDoor>();
            }
            return root;
        }
        private void OnGUI()
        {
            if(!inventory || inventory.IsOpen) return;
            GUI.Box(ToggleRect,Active?"Exit build [B]":"Build [B]");
            if(!Active) { if(Application.isMobilePlatform) GUI.Box(RotateRect,"DOOR"); return; }
            for(int i=0;i<5;i++)
            {
                var old=GUI.color;
                if(i==selected) GUI.color=Color.yellow;
                GUI.Box(Button(i),Names[i]+" / "+Costs[i]);
                GUI.color=old;
            }
            GUI.Box(new Rect(Screen.width*.3f,Screen.height*.23f,Screen.width*.4f,30),"Wood: "+inventory.Count(ResourceKind.Wood)+" | Q/T select | R rotate");
            if(Application.isMobilePlatform) { GUI.Box(PlaceRect,"PLACE"); GUI.Box(RotateRect,"ROTATE"); }
            else GUI.Label(new Rect(Screen.width*.35f,Screen.height*.29f,Screen.width*.5f,30),"E / Click: place");
        }
        private void OnDestroy()
        {
            if(preview) Destroy(preview);
            Destroy(ghost);
        }
    }

    public sealed class WoodDoor : MonoBehaviour
    {
        private Quaternion closed;
        private Vector3 closedPosition;
        private bool open;
        private void Start() { closed=transform.rotation; closedPosition=transform.position; }
        public void Toggle()
        {
            open=!open;
            var hinge = closedPosition + closed * Vector3.left * .6f;
            transform.rotation=closed*Quaternion.Euler(0,open?90:0,0);
            transform.position=hinge + transform.rotation * Vector3.right * .6f;
        }
    }
}
