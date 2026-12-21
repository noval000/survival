using System;
using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IslandSurvival.Editor
{
    public static class ItemVisualChecks
    {
        [MenuItem("Island Survival/Проверить иконки и модели предметов")]
        public static void Check()
        {
            foreach (ResourceKind kind in Enum.GetValues(typeof(ResourceKind)))
            {
                var definition = ItemCatalog.Get(kind);
                var icon = Resources.Load<Texture2D>("IslandUI/Items/" + definition.Id);
                var importer = icon ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(icon)) as TextureImporter : null;
                Require(icon && icon.width == 128 && icon.height == 128 && importer != null &&
                    importer.alphaIsTransparency && !importer.mipmapEnabled && !importer.isReadable,
                    "Настройки импорта иконки: " + definition.Name);
                Require(ItemVisuals.Model(kind), "Не импортирована модель: " + definition.Name);

                var position = new Vector3(3f, 5f, 7f);
                int count = Mathf.Min(2, definition.StackLimit);
                int durability = definition.Durability > 0 ? 4 : -1;
                var drop = DroppedItem.Spawn(position, kind, count, durability);
                try
                {
                    var collider = drop.GetComponent<BoxCollider>();
                    Require(drop.Kind == kind && drop.Count == count && drop.Durability == durability &&
                        drop.transform.localScale == Vector3.one * .25f && drop.transform.position == position &&
                        collider && collider.size == Vector3.one && drop.GetComponent<Rigidbody>() &&
                        !drop.GetComponent<Renderer>().enabled && drop.transform.childCount == 1,
                        "Неверная физическая стопка: " + definition.Name);
                    var model = drop.transform.GetChild(0);
                    Require(model.GetComponentsInChildren<Collider>().Length == 0,
                        "Модель добавила коллайдер: " + definition.Name);
                    var renderers = model.GetComponentsInChildren<MeshRenderer>();
                    Require(renderers.Length == 1 && renderers[0].sharedMaterial,
                        "Модель должна иметь один меш с материалом: " + definition.Name);
                    var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                    Require(mesh && mesh.subMeshCount == 1 && mesh.GetIndexCount(0) <= 12000,
                        "Превышен бюджет модели: " + definition.Name);
                    var bounds = renderers[0].bounds;
                    var expected = new Bounds(position, Vector3.one * .25f);
                    Require(Inside(bounds, expected) && Mathf.Abs(bounds.min.y - expected.min.y) < .001f,
                        "Модель выходит за размер стопки: " + definition.Name);
                    if (kind == ResourceKind.Wood) drop.CheckVisualReuse();
                }
                finally { Object.DestroyImmediate(drop.gameObject); }
            }

            CheckFit(ResourceKind.ClaimCore, new Vector3(.45f, .30f, .35f));
            CheckFit(ResourceKind.WoodenStorage, new Vector3(1.1f, .7f, .7f));
            CheckFit(ResourceKind.Furnace, new Vector3(.9f, 1f, .9f));
            Debug.Log("Проверка предметов завершена: иконки, материалы, физические границы и смена модели стопки.");
        }

        private static void CheckFit(ResourceKind kind, Vector3 size)
        {
            var root = new GameObject("Проверка модели станции");
            try
            {
                var expected = new Bounds(Vector3.up * size.y * .5f, size);
                var model = ItemVisuals.Attach(root.transform, kind, expected, false);
                Require(model && ItemVisuals.TryBounds(root.transform, out var actual) &&
                    Vector3.Distance(actual.center, expected.center) < .001f &&
                    Vector3.Distance(actual.size, expected.size) < .001f,
                    "Изменены границы размещения: " + ItemCatalog.Get(kind).Name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static bool Inside(Bounds actual, Bounds expected)
        {
            expected.Expand(.002f);
            return expected.Contains(actual.min) && expected.Contains(actual.max);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
