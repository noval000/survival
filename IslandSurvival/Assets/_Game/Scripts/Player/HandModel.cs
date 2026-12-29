using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // Deterministic procedural hand that replaces the placeholder sphere in the
    // first-person view until a rigged hand mesh is imported (docs/3d-assets.md).
    // The palm and finger layout are a single source of truth shared by ToolView
    // and the R31 contract check.
    internal static class HandModel
    {
        internal static readonly Vector3 PalmSize = new Vector3(0.09f, 0.07f, 0.10f);
        internal const int FingerCount = 4;
        internal static readonly Vector3 FingerSize = new Vector3(0.02f, 0.02f, 0.10f);
        internal static readonly Vector3 ThumbSize = new Vector3(0.02f, 0.02f, 0.06f);
        internal static readonly float[] FingerX = { -0.030f, -0.010f, 0.010f, 0.030f };

        internal static GameObject Create(Transform parent, Material skin, bool firstPerson)
        {
            var glove=FieldModels.Wear("gloved_hand",parent,Vector3.zero);
            if (glove)
            {
                if (firstPerson)
                    foreach (var renderer in glove.GetComponentsInChildren<Renderer>(true))
                        renderer.shadowCastingMode=ShadowCastingMode.Off;
                return glove;
            }
            var hand = new GameObject("Рука");
            hand.transform.SetParent(parent, false);

            var palm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            palm.name = "Ладонь";
            palm.transform.SetParent(hand.transform, false);
            palm.transform.localPosition = Vector3.zero;
            palm.transform.localScale = PalmSize;
            Style(palm, skin, firstPerson);

            for (int i = 0; i < FingerCount; i++)
            {
                var finger = GameObject.CreatePrimitive(PrimitiveType.Cube);
                finger.name = "Палец";
                finger.transform.SetParent(hand.transform, false);
                finger.transform.localPosition = new Vector3(FingerX[i], 0.015f, 0.10f);
                finger.transform.localScale = FingerSize;
                Style(finger, skin, firstPerson);
            }

            var thumb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thumb.name = "Большой палец";
            thumb.transform.SetParent(hand.transform, false);
            thumb.transform.localPosition = new Vector3(0.055f, 0f, 0.02f);
            thumb.transform.localScale = ThumbSize;
            thumb.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            Style(thumb, skin, firstPerson);

            return hand;
        }

        private static void Style(GameObject part, Material skin, bool firstPerson)
        {
            var collider = part.GetComponent<Collider>();
            if (collider)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(collider);
                else UnityEngine.Object.DestroyImmediate(collider);
            }
            var renderer = part.GetComponent<Renderer>();
            if (renderer)
            {
                if (skin) renderer.sharedMaterial = skin;
                if (firstPerson) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

#if UNITY_EDITOR
        internal static void CheckHandContract()
        {
            if (FingerCount != FingerX.Length || FingerCount <= 0)
                throw new InvalidOperationException("Неверное число пальцев кисти");
            if (PalmSize.x <= 0f || PalmSize.y <= 0f || PalmSize.z <= 0f ||
                FingerSize.x <= 0f || FingerSize.y <= 0f || FingerSize.z <= 0f ||
                ThumbSize.x <= 0f || ThumbSize.y <= 0f || ThumbSize.z <= 0f)
                throw new InvalidOperationException("Вырожденные размеры кисти");
            for (int i = 1; i < FingerX.Length; i++)
                if (FingerX[i] <= FingerX[i - 1])
                    throw new InvalidOperationException("Пальцы кисти должны идти слева направо");

            var root = new GameObject("Проверка кисти");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var skin = shader ? new Material(shader) : null;
            try
            {
                var hand = Create(root.transform, skin, true);
                if (!hand || !hand.GetComponentInChildren<MeshFilter>() || hand.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount < 100)
                    throw new InvalidOperationException("Кисть не создала ладонь, пальцы и большой палец");
                if (hand.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new InvalidOperationException("Кисть участвует в физике");
                foreach (var renderer in hand.GetComponentsInChildren<Renderer>(true))
                    if (renderer.shadowCastingMode != ShadowCastingMode.Off)
                        throw new InvalidOperationException("Кисть от первого лица отбрасывает тень");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (skin) UnityEngine.Object.DestroyImmediate(skin);
            }
        }
#endif
    }
}
