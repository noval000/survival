using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    public sealed class HouseBuilder : MonoBehaviour
    {
        private enum Piece { Foundation, Wall, Doorway, Door, Roof }
        private static readonly int[] Costs = { 50, 30, 35, 25, 40 };
        private static readonly string[] Names = { "Фундамент", "Стена", "Проём", "Дверь", "Крыша" };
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
        private bool valid, menu;
        private string reason;
        private readonly Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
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
            LoadBuildings();
        }
        private void Toggle()
        {
            Active = !Active;
            CloseMenu();
            if (!Active && preview) { Destroy(preview); preview = null; }
        }
        private void CloseMenu() { if (!menu) return; menu=false; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
        private void Select(int index)
        {
            if (selected == index) return;
            selected = index;
            if (preview) { Destroy(preview); preview = null; }
        }
        public void Interact() { if (view && Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 4f)) { var door = hit.collider.GetComponentInParent<WoodDoor>(); if (door) { door.Toggle(); SaveBuildings(); } } }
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
                if (!Application.isMobilePlatform && k.gKey.wasPressedThisFrame) { if(menu) CloseMenu(); else { menu=true; Cursor.lockState=CursorLockMode.None; Cursor.visible=true; } }
                for(int i=0;i<keys.Length;i++) if(k[keys[i]].wasPressedThisFrame) Select(i);
                if (k.qKey.wasPressedThisFrame) Select((selected+4)%5);
                if (k.tKey.wasPressedThisFrame) Select((selected+1)%5);
                if (k.rKey.wasPressedThisFrame) rotation = (rotation+1)%4;
            }
            if(menu) { if(preview) preview.SetActive(false); return; }
            Refresh();
            if (k != null && k.eKey.wasPressedThisFrame) Place();
            if (!Application.isMobilePlatform && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) Place();
        }
        private void Refresh()
        {
            if (!preview) preview = Model((Piece)selected, true);
            preview.SetActive(true);
            valid = false;
            reason = "Наведитесь на землю";
            var ray = new Ray(view.transform.position, view.transform.forward);
            var kind = (Piece)selected;
            int angle = rotation;
            var hits = Physics.RaycastAll(ray, 25f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));
            Vector3 aim = ray.GetPoint(6f);
            bool found = false;
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform)) continue;
                if(kind==Piece.Foundation && !(hit.collider is TerrainCollider)) continue;
                aim=hit.point; found=true; break;
            }
            if(kind==Piece.Foundation)
            {
                var terrain=Terrain.activeTerrain;
                if(!terrain) { preview.SetActive(false); return; }
                position=aim;
                float nearest=2.1f;
                Placed snapped=null;
                foreach(var p in placed)
                {
                    if(p.Kind!=Piece.Foundation) continue;
                    for(int side=0;side<4;side++)
                    {
                        var candidate=p.Position+Quaternion.Euler(0,side*90,0)*Vector3.forward*3;
                        float d=Vector2.Distance(new Vector2(candidate.x,candidate.z),new Vector2(aim.x,aim.z));
                        if(d<nearest) { nearest=d; position=candidate; snapped=p; }
                    }
                }
                var local=position-terrain.transform.position;
                valid=local.x>=1.5f && local.z>=1.5f && local.x<=terrain.terrainData.size.x-1.5f && local.z<=terrain.terrainData.size.z-1.5f;
                position.y=terrain.SampleHeight(position)+terrain.transform.position.y;
                float high=position.y, low=position.y;
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                {
                    float h=terrain.SampleHeight(position+new Vector3(x*1.45f,0,z*1.45f))+terrain.transform.position.y;
                    high=Mathf.Max(high,h); low=Mathf.Min(low,h);
                }
                position.y=snapped!=null?snapped.Position.y:high-.1f;
                if(snapped!=null) angle=snapped.Rotation;
                if(high>position.y+.23f) { valid=false; reason="Мешает грунт"; }
                if(position.y-low>1.5f) { valid=false; reason="Слишком крутой склон"; }
                foreach(var p in placed)
                    if(p.Kind==Piece.Foundation && Mathf.Abs(p.Position.x-position.x)<2.95f && Mathf.Abs(p.Position.z-position.z)<2.95f)
                    { valid=false; reason="Фундамент пересекается"; }
                foreach(var c in Physics.OverlapBox(position+Vector3.up*.5f,new Vector3(1.42f,.35f,1.42f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
                {
                    if(c is TerrainCollider) continue;
                    valid=false; reason="Место занято"; break;
                }
            }
            else
            {
                Placed best=null;
                float distance=5f;
                Vector3 bestPosition=aim;
                foreach(var p in placed)
                {
                    if(p.Kind!=(kind==Piece.Door?Piece.Doorway:Piece.Foundation)) continue;
                    int sides=(kind==Piece.Wall || kind==Piece.Doorway)?4:1;
                    for(int side=0;side<sides;side++)
                    {
                        var candidate=p.Position;
                        int candidateAngle=kind==Piece.Door?p.Rotation:rotation;
                        if(kind==Piece.Roof) candidate.y+=3.1f;
                        else if(sides==4) { candidateAngle=(side+rotation)%4; candidate+=Quaternion.Euler(0,candidateAngle*90,0)*new Vector3(0,.4f,1.5f); }
                        float d=Vector3.Distance(aim,candidate+(sides==4?Vector3.up:Vector3.zero));
                        if(d<distance) { distance=d; best=p; bestPosition=candidate; angle=candidateAngle; }
                    }
                }
                position=bestPosition;
                valid=best!=null;
                reason=kind==Piece.Door?"Наведитесь на проём":"Наведитесь на фундамент";
                foreach(var p in placed)
                {
                    if(Vector3.Distance(p.Position,position)>.15f) continue;
                    if(p.Kind==kind || ((kind==Piece.Wall || kind==Piece.Doorway) && (p.Kind==Piece.Wall || p.Kind==Piece.Doorway))) { valid=false; reason="Место занято"; }
                }
            }
            if(inventory.Count(ResourceKind.Wood)<Costs[selected]) { valid=false; reason="Недостаточно дерева"; }
            if(valid) reason="Можно строить";
            preview.transform.SetPositionAndRotation(position,Quaternion.Euler(0,angle*90,0));
            ghost.color=valid?new Color(.25f,.8f,.45f):new Color(.85f,.22f,.2f);
        }
        private void Place()
        {
            if (menu || !Active || inventory.IsOpen) return;
            Refresh();
            if (!valid || !preview.activeSelf || !inventory.SpendWood(Costs[selected])) return;
            var root=Model((Piece)selected,false);
            root.transform.SetPositionAndRotation(preview.transform.position,preview.transform.rotation);
            placed.Add(new Placed { Kind=(Piece)selected, Position=root.transform.position, Rotation=Mathf.RoundToInt(root.transform.eulerAngles.y/90)%4, Root=root.transform });
            valid=false;
            SaveBuildings();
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
                if(kind==Piece.Foundation) for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) Beam(new Vector3(x*1.3f,-.65f,z*1.3f),new Vector3(.22f,1.6f,.22f),true);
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
            GUI.Box(ToggleRect,Active?"Выйти [B]":"Строить [B]");
            if(!Active) { if(Application.isMobilePlatform) GUI.Box(RotateRect,"ДВЕРЬ"); return; }
            for(int i=0;i<5;i++)
            {
                var old=GUI.color;
                if(i==selected) GUI.color=Color.yellow;
                if(menu) { if(GUI.Button(Button(i),(i+1)+": "+Names[i]+" / "+Costs[i])) { Select(i); CloseMenu(); } } else GUI.Box(Button(i),(i+1)+": "+Names[i]+" / "+Costs[i]);
                GUI.color=old;
            }
            GUI.Box(new Rect(Screen.width*.3f,Screen.height*.23f,Screen.width*.4f,30),"Дерево: "+inventory.Count(ResourceKind.Wood)+" | "+reason);
            if(Application.isMobilePlatform) { GUI.Box(PlaceRect,"ПОСТАВИТЬ"); GUI.Box(RotateRect,"ПОВЕРНУТЬ"); }
            else GUI.Label(new Rect(Screen.width*.35f,Screen.height*.29f,Screen.width*.5f,30),"1-5 выбор | G меню | E поставить | R поворот");
        }
        [System.Serializable]
        private sealed class BuildingRecord
        {
            public int kind, rotation;
            public Vector3 position;
            public bool open;
        }
        [System.Serializable]
        private sealed class BuildingSave
        {
            public int version = 1;
            public List<BuildingRecord> pieces = new List<BuildingRecord>();
        }
        private bool buildingsReady;
        private string BuildingPath => System.IO.Path.Combine(Application.persistentDataPath,
            "buildings-" + gameObject.scene.name + ".json");
        private void LoadBuildings()
        {
            try
            {
                if (System.IO.File.Exists(BuildingPath))
                {
                    var data = JsonUtility.FromJson<BuildingSave>(System.IO.File.ReadAllText(BuildingPath));
                    if (data == null || data.version != 1 || data.pieces == null)
                        throw new System.IO.InvalidDataException("Invalid buildings save");
                    foreach (var record in data.pieces)
                        if (record == null || record.kind < 0 || record.kind >= Costs.Length ||
                            record.rotation < 0 || record.rotation > 3 ||
                            float.IsNaN(record.position.sqrMagnitude) || float.IsInfinity(record.position.sqrMagnitude))
                            throw new System.IO.InvalidDataException("Invalid building record");
                    foreach (var record in data.pieces)
                    {
                        var root = Model((Piece)record.kind, false);
                        root.transform.SetPositionAndRotation(record.position, Quaternion.Euler(0, record.rotation * 90, 0));
                        var door = root.GetComponent<WoodDoor>();
                        if (door) door.Initialize(record.open);
                        placed.Add(new Placed { Kind = (Piece)record.kind, Position = record.position,
                            Rotation = record.rotation, Root = root.transform });
                    }
                }
                buildingsReady = true;
            }
            catch (System.Exception e) { Debug.LogError("Ошибка загрузки построек: " + e.Message); }
        }
        private void SaveBuildings()
        {
            if (!buildingsReady) return;
            try
            {
                var data = new BuildingSave();
                foreach (var p in placed)
                {
                    if (!p.Root) continue;
                    var door = p.Root.GetComponent<WoodDoor>();
                    data.pieces.Add(new BuildingRecord { kind = (int)p.Kind, position = p.Position,
                        rotation = p.Rotation, open = door && door.IsOpen });
                }
                string temp = BuildingPath + ".tmp";
                System.IO.File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (System.IO.File.Exists(BuildingPath))
                    System.IO.File.Replace(temp, BuildingPath, BuildingPath + ".bak");
                else System.IO.File.Move(temp, BuildingPath);
            }
            catch (System.Exception e) { Debug.LogWarning("Ошибка сохранения построек: " + e.Message); }
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveBuildings(); }
        private void OnApplicationQuit() => SaveBuildings();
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
        private bool initialized;
        public bool IsOpen => open;
        private void Start() { if (!initialized) Initialize(false); }
        public void Initialize(bool opened) { closed=transform.rotation; closedPosition=transform.position; initialized=true; open=false; if (opened) Toggle(); }
        public void Toggle()
        {
            open=!open;
            var hinge = closedPosition + closed * Vector3.left * .6f;
            transform.rotation=closed*Quaternion.Euler(0,open?90:0,0);
            transform.position=hinge + transform.rotation * Vector3.right * .6f;
        }
    }
}
