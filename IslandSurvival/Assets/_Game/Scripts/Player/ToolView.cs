using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed class ToolView : MonoBehaviour
    {
        private PlayerInventory inventory;
        private Transform pivot;
        private GameObject axe, pick, fist;
        private Material wood, stone, rope, skin;
        private float start = -10f, duration = .55f;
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
            axe = Build("Stone axe", false);
            pick = Build("Stone pickaxe", true);
            fist = new GameObject("Fist"); fist.transform.SetParent(pivot,false);
            Part(fist.transform, PrimitiveType.Sphere, skin, Vector3.zero, new Vector3(.15f,.13f,.19f), 0);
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
            axe.SetActive(item == ResourceKind.StoneAxe);
            pick.SetActive(item == ResourceKind.StonePickaxe);
            fist.SetActive(!axe.activeSelf && !pick.activeSelf);
            pivot.gameObject.SetActive(!inventory.IsOpen);
            float t = Mathf.Clamp01((Time.time-start)/duration);
            float swing = Mathf.Sin(t*Mathf.PI);
            pivot.localPosition = new Vector3(.27f,-.27f,.55f + .16f*swing);
            pivot.localRotation = Quaternion.Euler(15+65*swing,-12-25*swing,-18);
        }
        private void OnDestroy()
        {
            if (pivot) Destroy(pivot.gameObject);
            Destroy(wood); Destroy(stone); Destroy(rope); Destroy(skin);
        }
    }
}
