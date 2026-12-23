using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of the "two or more users play
    // together" path: unique account binding per client, avatars built from
    // authorized poses, per-peer presence isolation, monotonic peer health,
    // server-approved peer respawn, player-to-player combat and the shared
    // clock. Like the scene, menu and save checks, the live Unity transport, a
    // second device and simultaneous Play Mode sessions cannot run on the VPS,
    // so this command validates the contracts on the Mac and keeps the
    // runtime-only parts explicit: a second player actually joining, appearing,
    // interacting and leaving still needs Play Mode on the Mac and on devices.
    public static class MultiplayerCoopChecks
    {
        [MenuItem("Island Survival/Проверить совместную игру двух и более пользователей")]
        public static void ValidateMultiplayerCoop()
        {
            // One account can never drive two clients, and disconnecting
            // releases the binding so the same account can rejoin cleanly.
            SandboxNetwork.CheckAuthenticatedPlayerBinding();
            // Avatars are built from authorized poses, never from NGO player
            // objects, so admission does not depend on a scene player prefab.
            SandboxNetwork.CheckGameApprovalPlayerObjectPolicy();
            // Two players present at once: respawn gating honours every player,
            // and one player leaving never disturbs another's state.
            SandboxNetwork.CheckMultiplayerPresence();
            // Client poses must never restore health the host already deducted.
            SandboxNetwork.CheckPeerHealthMerge();
            // Only a connected, genuinely dead peer may be approved to respawn.
            SandboxNetwork.CheckPeerRespawnApproval();
            // Player-to-player melee and combat receipts.
            SandboxNetwork.CheckMeleeValidation();
            SandboxNetwork.CheckCombatReceiptValidation();
            // The shared time of day stays within range and smooths corrections.
            SandboxNetwork.CheckClockSync();
            // Player counting: a LAN host counts as a player, a dedicated
            // server does not, and the server-list heartbeat stays in range.
            SandboxNetwork.CheckGameServerHeartbeatSerialization();

            EditorUtility.DisplayDialog("Проверка совместной игры двух и более пользователей",
                "Проверены уникальная привязка аккаунта к клиенту, аватары из авторизованных поз, " +
                "изоляция состояния нескольких игроков и их учёт рядом с ресурсами, монотонное здоровье peer, " +
                "одобрение возрождения, бой между игроками и общее время суток. " +
                "Фактическая игра двух и более пользователей подтверждается только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
