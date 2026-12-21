using UnityEngine.UI;

namespace IslandSurvival.UI
{
    // Extends the standard button so event dispatch, keyboard navigation and
    // interactable semantics remain those of Unity UI. Only the artwork changes.
    public sealed class IslandButton : Button
    {
        private Text label;
        private Image icon;
        private ArtSurface surface;
        private bool selected;

        internal void ApplyArt(Text text, ArtSurface family, bool active = false, Image glyph = null)
        {
            label = text;
            icon = glyph;
            surface = family;
            selected = active;
            IslandArt.StyleSelectable(this, GetComponent<Image>(), surface, selected);
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!label) return;
            ArtState visual = IslandArt.State(state != SelectionState.Disabled,
                selected || state == SelectionState.Highlighted || state == SelectionState.Selected,
                state == SelectionState.Pressed);
            label.color = IslandArt.Foreground(surface, visual);
            if (icon) icon.color = label.color;
        }
    }
}
