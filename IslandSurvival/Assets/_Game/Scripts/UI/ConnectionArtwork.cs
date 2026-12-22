using UnityEngine;

namespace IslandSurvival.UI
{
    internal enum NoticeTone { Info, Waiting, Success, Offline, Error }

    // Shared presentation of real connection outcomes in the canvas menu and IMGUI.
    internal static class ConnectionArtwork
    {
        private static readonly string[] Names = { "info", "waiting", "success", "offline", "error" };
        private static readonly Sprite[] Icons = new Sprite[Names.Length];

        internal static ArtSurface Surface(NoticeTone tone) => (ArtSurface)((int)ArtSurface.AccessInfo + (int)tone);

        internal static Sprite Icon(NoticeTone tone)
        {
            int index = (int)tone;
            if (!Icons[index])
                Icons[index] = Resources.Load<Sprite>("IslandUI/Access/status_" + Names[index]);
            return Icons[index];
        }

        internal static void DrawIcon(Rect rect, NoticeTone tone)
        {
            if (Event.current.type != EventType.Repaint) return;
            var sprite = Icon(tone);
            if (!sprite) return;
            Matrix4x4 matrix = GUI.matrix;
            try
            {
                if (tone == NoticeTone.Waiting)
                    GUIUtility.RotateAroundPivot(Mathf.Repeat(Time.unscaledTime * 180f, 360f), rect.center);
                GUI.DrawTexture(rect, sprite.texture, ScaleMode.ScaleToFit, true);
            }
            finally { GUI.matrix = matrix; }
        }
    }
}
