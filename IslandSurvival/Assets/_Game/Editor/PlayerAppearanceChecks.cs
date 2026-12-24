using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "other players appear and are
    // displayed": one named avatar per peer with the humanoid body and the
    // carried-item view, placed at the pose, plus the shared map/status labels.
    // Like the co-op checks, a second device and simultaneous Play Mode sessions
    // cannot run on the VPS, so this command validates the contracts on the Mac
    // and keeps the runtime-only parts explicit: a second player actually joining,
    // appearing, being labelled and leaving still needs Play Mode on the Mac and
    // on devices.
    public static class PlayerAppearanceChecks
    {
        [MenuItem("Island Survival/Проверить появление и отображение других игроков")]
        public static void Check()
        {
            SandboxNetwork.CheckPeerAppearance();
            Debug.Log("Появление и отображение других игроков проверены. Фактическое появление второго игрока требует Play Mode на Mac и устройствах.");
        }
    }
}
