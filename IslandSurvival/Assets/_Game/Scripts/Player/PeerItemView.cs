using UnityEngine;

namespace IslandSurvival.Player
{
    // The existing network avatar is also the target used by melee and map code.
    // Only its visual child moves; the authoritative/smoothed root stays untouched.
    public sealed class PeerItemView : MonoBehaviour
    {
        private Transform grip;
        private HeldItemVisual itemView;
        private readonly CarryMotion motion = new CarryMotion();
        private ResourceKind? item;

        internal void SetItem(ResourceKind? selected)
        {
            if (!grip)
            {
                grip = new GameObject("Carried item").transform;
                grip.SetParent(transform, false);
                itemView = new HeldItemVisual(grip, false);
                grip.gameObject.SetActive(isActiveAndEnabled);
            }
            if (item != selected) motion.Reset();
            item = selected;
            itemView.Select(item);
        }

        private void LateUpdate()
        {
            if (!grip || !itemView.Model) return;
            motion.Step(transform.position, Time.unscaledDeltaTime);
            float swing = Mathf.Sin(motion.Phase) * motion.Blend;
            float lift = Mathf.Cos(motion.Phase * 2f) * motion.Blend;
            grip.localPosition = new Vector3(.57f, -.26f + lift * .025f, .22f + swing * .065f);
            grip.localRotation = item == ResourceKind.WoodenSpear
                ? Quaternion.Euler(55f + swing * 6f, 0f, -8f)
                : Quaternion.Euler(12f + swing * 12f, -12f, -15f);
        }

        private void OnDisable()
        {
            motion.Reset();
            if (grip) grip.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (grip) grip.gameObject.SetActive(true);
        }
    }
}
