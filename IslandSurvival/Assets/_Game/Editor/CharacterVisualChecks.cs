using System;
using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace IslandSurvival.Editor
{
    public static class CharacterVisualChecks
    {
        [MenuItem("Island Survival/Проверить экипировку и движения предметов")]
        public static void Check()
        {
            var root = new GameObject("Проверка экипировки");
            try
            {
                root.transform.SetPositionAndRotation(new Vector3(3f, 4f, 5f), Quaternion.Euler(12f, 75f, 8f));
                var held = new HeldItemVisual(root.transform, true);
                int equipped = 0;
                foreach (ResourceKind kind in Enum.GetValues(typeof(ResourceKind)))
                {
                    var previous = held.Model;
                    held.Select(kind);
                    Require(!previous, "При смене предмета осталась предыдущая модель");
                    if (!HeldItemVisual.TryGrip(kind, out float length, out float grip))
                    {
                        Require(!held.Model && root.transform.childCount == 0,
                            "Объект размещения не должен появляться в руке");
                        continue;
                    }
                    equipped++;
                    Require(held.Model && root.transform.childCount == 1,
                        "Не импортирована модель в руке: " + ItemCatalog.Get(kind).Name);
                    Require(ItemVisuals.TryBounds(root.transform, out var bounds),
                        "Нет границ модели в руке");
                    float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    Require(Mathf.Abs(extent - length) < .001f &&
                        Mathf.Abs(Mathf.Lerp(bounds.min.y, bounds.max.y, grip)) < .001f &&
                        Mathf.Abs(bounds.center.x) < .001f && Mathf.Abs(bounds.center.z) < .001f,
                        "Неверные размер или точка хвата: " + ItemCatalog.Get(kind).Name);
                    foreach (var collider in held.Model.GetComponentsInChildren<Collider>(true))
                        Require(!collider.enabled, "Модель экипировки участвует в физике");
                    foreach (var renderer in held.Model.GetComponentsInChildren<Renderer>(true))
                        Require(renderer.shadowCastingMode == ShadowCastingMode.Off,
                            "Модель от первого лица отбрасывает тень");
                    var instance = held.Model;
                    held.Select(kind);
                    Require(held.Model == instance, "Повтор выбора пересоздал модель");
                }
                Require(equipped == 16, "Неполный набор переносимых предметов");
                held.Select(null);
                Require(!held.Model && root.transform.childCount == 0, "Пустой слот сохранил предмет");

                var position = root.transform.position;
                var rotation = root.transform.rotation;
                var peer = root.AddComponent<PeerItemView>();
                peer.SetItem(ResourceKind.WoodenSpear);
                Require(root.transform.childCount == 1, "Не создан визуальный узел сетевого предмета");
                var gripNode = root.transform.GetChild(0);
                Require(gripNode.childCount == 1, "Копьё другого игрока не отображается");
                var spear = gripNode.GetChild(0);
                peer.SetItem(ResourceKind.WoodenSpear);
                Require(gripNode.GetChild(0) == spear, "Повтор сетевой позы пересоздал экипировку");
                peer.SetItem(ResourceKind.StoneAxe);
                Require(!spear && gripNode.childCount == 1, "Смена экипировки оставила копьё");
                peer.SetItem(null);
                Require(gripNode.childCount == 0 && root.transform.position == position &&
                    Quaternion.Angle(root.transform.rotation, rotation) < .001f,
                    "Экипировка изменила игровую позицию или оставила модель");
            }
            finally { Object.DestroyImmediate(root); }

            CheckMotion();
            Debug.Log("Проверка экипировки завершена: модели, точки хвата, смена слота, сетевой визуальный узел и фазы движения.");
        }

        private static void CheckMotion()
        {
            const float duration = .55f;
            const float contact = .16f;
            Require(ToolView.SwingPose(0f, duration) == Vector2.zero &&
                ToolView.SwingPose(duration, duration) == Vector2.zero &&
                Vector2.Distance(ToolView.SwingPose(contact, duration), Vector2.up) < .0001f,
                "Фаза контакта не совпадает с моментом удара");
            Vector2 previous = Vector2.zero;
            for (int i = 1; i <= 550; i++)
            {
                Vector2 pose = ToolView.SwingPose(i * .001f, duration);
                Require(pose.x >= 0f && pose.y >= 0f && pose.x <= 1f && pose.y <= 1f &&
                    Vector2.Distance(previous, pose) < .04f, "Рывок или выход за пределы фазы удара");
                previous = pose;
            }

            var motion = new CarryMotion();
            motion.Step(Vector3.zero, .02f);
            for (int i = 1; i <= 50; i++) motion.Step(Vector3.forward * (i * .09f), .02f);
            Require(motion.Blend > .95f, "Отсутствует плавное движение при ходьбе");
            for (int i = 0; i < 50; i++) motion.Step(Vector3.forward * 4.5f, .02f);
            Require(motion.Blend < .01f, "Движение не затухает после остановки");
            motion.Step(Vector3.one * 100f, .02f);
            Require(motion.Blend == 0f && motion.Phase == 0f, "Телепортация запустила движение");
            motion.Step(Vector3.one * 100f + Vector3.up, .02f);
            Require(motion.Blend == 0f, "Вертикальный скачок запустил ходьбу");
            motion.Reset();
            motion.Step(Vector3.one * 200f, .02f);
            Require(motion.Blend == 0f, "После возврата из меню сохранилась скорость");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
