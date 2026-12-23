using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of the "recover after the app is
    // closed, the network drops, or the server restarts" path. The live Unity
    // transport, process suspension and a restarting game server cannot run on
    // the VPS, so this command validates the contracts on the Mac and keeps the
    // runtime-only parts explicit: an actual app suspension/resume, network drop
    // and server restart still need Play Mode on the Mac and on devices.
    public static class RecoveryChecks
    {
        [MenuItem("Island Survival/Проверить восстановление после закрытия, обрыва сети и перезапуска сервера")]
        public static void ValidateRecovery()
        {
            // Network drop / server restart: a disconnected client retries on a
            // bounded interval and never silently extends its admission window.
            SandboxNetwork.CheckReconnectScheduling();
            // Exit / disconnect must clear temporary admission state so a later
            // join cannot reuse a stale one-time ticket.
            SandboxNetwork.CheckPendingSecureJoinCleanup();
            // Reconnection statuses keep the Island 39 session and the LAN
            // sandbox separate while the client is retrying.
            SandboxNetwork.CheckConnectionStatusLabels();
            // Server restart / host crash: the host world snapshot is only
            // authorized after .hash/.bak recovery replays exactly one debit,
            // and a missing main file with a .bak/.tmp copy fails loudly.
            DropPersistence.CheckHostWorldRecovery();

            EditorUtility.DisplayDialog("Проверка восстановления после закрытия, обрыва сети и перезапуска сервера",
                "Проверены планирование повторного подключения после обрыва сети, очистка временного допуска при выходе, " +
                "статусы повторного подключения и восстановление снимка мира хоста после перезапуска сервера (.hash/.bak и .bak/.tmp). " +
                "Фактическое закрытие приложения, обрыв сети и перезапуск сервера подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
