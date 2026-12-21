using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed class ToolView : MonoBehaviour
    {
        [SerializeField] private GameObject axeModel;
        [SerializeField] private GameObject pickaxeModel;
        private PlayerInventory inventory;
        private Transform pivot;
        private GameObject axe, pick, fist;
        private Material wood, stone, rope, skin;
        private float start = -10f, duration = .55f;
        private Vector3 previousPosition;
        private float bobPhase, movementBlend;
        private bool positionReady;
        private float equipAt = -10f;
        private ResourceKind? previousItem;
        private void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            var camera = GetComponentInChildren<Camera>();
            if (!camera) return;
            pivot = new GameObject("Held item").transform;
            pivot.SetParent(camera.transform, false);
            wood = Make(new Color(.34f,.19f,.09f));
            stone = Make(new Color(.36f,.39f,.41f));
            rope = Make(new Color(.58f,.46f,.28f));
            skin = Make(new Color(.65f,.43f,.30f));
            axe = BuildImported(axeModel ? axeModel : ItemVisuals.Model(ResourceKind.StoneAxe), "Stone axe") ?? Build("Stone axe", false);
            pick = BuildImported(pickaxeModel ? pickaxeModel : ItemVisuals.Model(ResourceKind.StonePickaxe), "Stone pickaxe") ?? Build("Stone pickaxe", true);
            fist = new GameObject("Fist"); fist.transform.SetParent(pivot,false);
            Part(fist.transform, PrimitiveType.Sphere, skin, Vector3.zero, new Vector3(.15f,.13f,.19f), 0);
        }
        private GameObject BuildImported(GameObject asset, string label)
        {
            if (!asset) return null;
            var root = new GameObject(label);
            root.transform.SetParent(pivot,false);
            var model = Instantiate(asset,root.transform,false);
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Destroy(root); return null; }
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var collider in model.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            // Measure in the model root coordinate system, independent of camera rotation.
            var localBounds = new Bounds();
            bool first = true;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh) continue;
                var b = filter.sharedMesh.bounds;
                for (int i=0;i<8;i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,new Vector3(
                        (i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var p = root.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (first) { localBounds = new Bounds(p,Vector3.zero); first=false; }
                    else localBounds.Encapsulate(p);
                }
            }
            float extent = Mathf.Max(localBounds.size.x,localBounds.size.y,localBounds.size.z);
            if (first || extent < .001f) { Destroy(root); return null; }
            float scale = .48f/extent;
            model.transform.localScale *= scale;
            model.transform.localPosition = model.transform.localPosition*scale -
                new Vector3(localBounds.center.x,localBounds.min.y,localBounds.center.z)*scale;
            Part(root.transform,PrimitiveType.Sphere,skin,new Vector3(0,-.04f,0),new Vector3(.14f,.13f,.17f),0);
            return root;
        }
        private static Material Make(Color color) => new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        private GameObject Build(string label, bool pickaxe)
        {
            var root = new GameObject(label); root.transform.SetParent(pivot,false);
            Part(root.transform, PrimitiveType.Cylinder, wood, new Vector3(0,.13f,0), new Vector3(.055f,.27f,.055f), 0);
            Part(root.transform, PrimitiveType.Cube, stone, new Vector3(.045f,.36f,0), new Vector3(pickaxe?.32f:.18f,.10f,.065f), pickaxe?15:0);
            if (pickaxe) Part(root.transform, PrimitiveType.Cube, stone, new Vector3(-.12f,.32f,0), new Vector3(.13f,.065f,.055f), -35);
            for (int i=0;i<3;i++) Part(root.transform, PrimitiveType.Cylinder, rope, new Vector3(0,.30f+i*.025f,0), new Vector3(.085f,.012f,.085f), 0);
            Part(root.transform, PrimitiveType.Sphere, skin, new Vector3(0,-.04f,0), new Vector3(.14f,.13f,.17f), 0);
            return root;
        }
        private static void Part(Transform parent, PrimitiveType type, Material material, Vector3 position, Vector3 scale, float angle)
        {
            var obj = GameObject.CreatePrimitive(type);
            var collider = obj.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            obj.transform.SetParent(parent,false); obj.transform.localPosition = position;
            obj.transform.localScale = scale; obj.transform.localRotation = Quaternion.Euler(0,0,angle);
            var renderer = obj.GetComponent<Renderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Swing(float seconds) { start = Time.time; duration = seconds; }
        private void LateUpdate()
        {
            if (!pivot || !inventory) return;
            var item = inventory.Equipped;
            if (item != previousItem) { previousItem = item; equipAt = Time.time; }
            float dt = Mathf.Max(Time.deltaTime,.001f);
            var displacement = transform.position - previousPosition;
            displacement.y = 0;
            float speed = positionReady ? Mathf.Min(displacement.magnitude/dt,8f) : 0f;
            previousPosition = transform.position; positionReady = true;
            movementBlend = Mathf.Lerp(movementBlend,Mathf.Clamp01(speed/4f),1-Mathf.Exp(-dt*10f));
            bobPhase += dt*(5f+speed*1.4f);
            axe.SetActive(item == ResourceKind.StoneAxe);
            pick.SetActive(item == ResourceKind.StonePickaxe);
            fist.SetActive(!axe.activeSelf && !pick.activeSelf);
            pivot.gameObject.SetActive(!inventory.IsOpen);
            float t = Mathf.Clamp01((Time.time-start)/duration);
            float windup = t < .18f ? Mathf.SmoothStep(0,1,t/.18f) : 0f;
            float strike = t < .18f ? 0f : t < .30f ? Mathf.SmoothStep(0,1,(t-.18f)/.12f) : 1-Mathf.SmoothStep(0,1,(t-.30f)/.70f);
            float equip = 1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-equipAt)/.28f));
            float bobX = Mathf.Sin(bobPhase)*.018f*movementBlend;
            float bobY = Mathf.Cos(bobPhase*2f)*.016f*movementBlend;
            float idle = Mathf.Sin(Time.time*1.8f)*.004f;
            pivot.localPosition = new Vector3(.27f+bobX-.06f*strike,-.27f+bobY+idle-.22f*equip,.55f+.16f*strike-.08f*windup);
            pivot.localRotation = Quaternion.Euler(15-32*windup+72*strike+35*equip,-12-25*strike,-18+Mathf.Sin(bobPhase)*2f*movementBlend);
        }
        private void OnDestroy()
        {
            if (pivot) Destroy(pivot.gameObject);
            Destroy(wood); Destroy(stone); Destroy(rope); Destroy(skin);
        }
    }
}
