using UnityEngine;
using UnityEngine.UI;

namespace IslandSurvival.UI
{
    [RequireComponent(typeof(Text))]
    internal sealed class IslandStatusMotion : MonoBehaviour
    {
        private Text label;
        private string previous;
        private Color original;
        private float changedAt = float.NegativeInfinity;

        private void Awake()
        {
            label = GetComponent<Text>();
            original = label.color;
        }

        private void OnEnable()
        {
            previous = label.text;
            changedAt = float.NegativeInfinity;
            label.color = original;
        }

        private void Update()
        {
            if (previous != label.text)
            {
                previous = label.text;
                changedAt = Time.unscaledTime;
            }
            Color color = Color.Lerp(original, IslandTheme.Accent,
                IslandMotion.Pulse(Time.unscaledTime - changedAt) * .8f);
            if (label.color != color) label.color = color;
        }
    }
}
