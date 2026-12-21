using UnityEngine;
using UnityEngine.EventSystems;

namespace IslandSurvival.UI
{
    // Canvas screens remain renderable during the exit, with input disabled
    // immediately. Incoming screens can be used from the first frame.
    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class IslandScreenMotion : MonoBehaviour
    {
        private CanvasGroup group;
        private IslandMotion.Tween opacity;
        private bool visible;

        internal void Initialize()
        {
            group = GetComponent<CanvasGroup>();
            visible = gameObject.activeSelf;
            opacity.Reset(visible && !Application.isPlaying ? 1f : 0f);
            if (visible && Application.isPlaying) opacity.To(1f, Time.unscaledTime, IslandMotion.EnterDuration);
            group.interactable = group.blocksRaycasts = visible;
            Apply(opacity.Value(Time.unscaledTime));
        }

        internal void Show(bool show)
        {
            if (visible == show) return;
            visible = show;
            if (show)
            {
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
            }
            else
            {
                var events = EventSystem.current;
                if (events && events.currentSelectedGameObject &&
                    events.currentSelectedGameObject.transform.IsChildOf(transform))
                    events.SetSelectedGameObject(null);
            }
            group.interactable = group.blocksRaycasts = show;
            opacity.To(show ? 1f : 0f, Time.unscaledTime,
                show ? IslandMotion.EnterDuration : IslandMotion.ExitDuration);
            Apply(opacity.Value(Time.unscaledTime));
        }

        private void Update()
        {
            if (!group) return;
            float alpha = opacity.Value(Time.unscaledTime);
            Apply(alpha);
            if (!visible && alpha <= 0f) gameObject.SetActive(false);
        }

        private void Apply(float alpha)
        {
            if (group.alpha != alpha) group.alpha = alpha;
        }
    }

}
