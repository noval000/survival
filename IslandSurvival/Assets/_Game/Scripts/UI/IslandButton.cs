using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IslandSurvival.UI
{
    // Unity's Button continues to own input and navigation. A child graphic
    // animates independently of the stationary raycast rectangle.
    public sealed class IslandButton : Button
    {
        private Text label;
        private Image icon, artwork, sheen;
        private ArtState lastVisual;
        private float selectedAt = float.NegativeInfinity;
        private ArtSurface surface;
        private bool selected;
        private IslandMotion.Tween scale;

        internal void ApplyArt(Text text, ArtSurface family, bool active = false, Image glyph = null)
        {
            label = text;
            icon = glyph;
            surface = family;
            selected = active;
            if (!artwork)
            {
                var hit = GetComponent<Image>();
                var visual = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
                visual.transform.SetParent(transform, false);
                var rect = (RectTransform)visual.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                artwork = visual.GetComponent<Image>();
                artwork.raycastTarget = false;
                hit.color = Color.clear;
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                label.transform.SetParent(rect, false);
                if (icon) icon.transform.SetParent(rect, false);
                var light = new GameObject("Selection light", typeof(RectTransform), typeof(Image));
                light.transform.SetParent(rect, false);
                sheen = light.GetComponent<Image>();
                sheen.sprite = IslandArt.FeedbackSprite();
                sheen.raycastTarget = false;
                sheen.rectTransform.anchorMin = new Vector2(.12f, .71f);
                sheen.rectTransform.anchorMax = new Vector2(.88f, .88f);
                sheen.rectTransform.offsetMin = sheen.rectTransform.offsetMax = Vector2.zero;
                sheen.color = Color.clear;
                scale.Reset(1f);
            }
            IslandArt.StyleSelectable(this, artwork, surface, selected);
            DoStateTransition(currentSelectionState, true);
        }

        // The main menu buttons (uGUI) own input through Unity's Button; a click
        // on an active, interactable button emits the interface tap sound. The
        // IMGUI system buttons and HUD buttons do the same through
        // SystemArtwork.Button and GameplayHud.Button.
        public override void OnPointerClick(PointerEventData eventData)
        {
            bool canFire = IsActive() && IsInteractable();
            base.OnPointerClick(eventData);
            if (canFire) IslandUiAudio.Click();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!label || !artwork) return;
            ArtState visual = IslandArt.State(state != SelectionState.Disabled,
                selected || state == SelectionState.Highlighted || state == SelectionState.Selected,
                state == SelectionState.Pressed);
            if (Application.isPlaying && visual == ArtState.Active && lastVisual != visual)
                selectedAt = Time.unscaledTime;
            lastVisual = visual;
            label.color = IslandArt.Foreground(surface, visual);
            if (surface == ArtSurface.MenuPrimary || surface == ArtSurface.MenuSecondary)
            {
                bool focus = visual == ArtState.Active || visual == ArtState.Pressed;
                artwork.color = focus ? new Color32(130, 105, 78, 235) : surface == ArtSurface.MenuPrimary ? new Color32(43, 46, 50, 222) : new Color32(145, 153, 165, 208);
                label.color = visual == ArtState.Disabled ? IslandTheme.MutedText : IslandTheme.TextColor;
                if (icon) icon.color = focus || surface == ArtSurface.MenuPrimary ? IslandTheme.Accent : label.color;
            }
            else if (icon) icon.color = label.color;
            float target = visual == ArtState.Pressed ? IslandMotion.PressScale : 1f;
            if (instant || !Application.isPlaying || visual == ArtState.Disabled) scale.Reset(target);
            else scale.To(target, Time.unscaledTime,
                visual == ArtState.Pressed ? IslandMotion.PressDuration : IslandMotion.ReleaseDuration);
            ApplyScale();
        }

        private void Update() => ApplyScale();

        private void ApplyScale()
        {
            if (artwork)
            {
                Vector3 size = Vector3.one * scale.Value(Time.unscaledTime);
                if (artwork.rectTransform.localScale != size) artwork.rectTransform.localScale = size;
            }
            if (sheen)
            {
                float alpha = lastVisual == ArtState.Active ? IslandMotion.Pulse(Time.unscaledTime - selectedAt) : 0f;
                Color color = IslandTheme.WithAlpha(Color.white, alpha);
                if (sheen.color != color) sheen.color = color;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            scale.Reset(1f);
            selectedAt = float.NegativeInfinity;
            ApplyScale();
        }
    }
}
