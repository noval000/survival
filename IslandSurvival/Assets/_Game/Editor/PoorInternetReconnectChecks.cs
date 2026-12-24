using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "reconnection under poor
    // internet" (R39): a flapping link (repeated drops) must recover on a
    // bounded interval and every reconnect must reset the whole session, so a
    // stale transaction, endpoint owner, box identity, team or world snapshot
    // can never leak into the next session or be replayed. The live transport,
    // a flapping link and a second device cannot run on the VPS, so this
    // command validates the contracts on the Mac and keeps the runtime-only
    // parts explicit: an actual poor-internet session still needs Play Mode on
    // the Mac and devices.
    public static class PoorInternetReconnectChecks
    {
        [MenuItem("Island Survival/Проверить переподключение при плохом интернете")]
        public static void Check()
        {
            // Bounded retry interval and admission window (R07): a reconnect
            // attempt always fits inside the client startup window and a fresh
            // disconnect starts a full window without silently extending an
            // in-progress one.
            SandboxNetwork.CheckReconnectScheduling();

            // A reconnect clears all four world snapshots at once (R35): the
            // client re-requests the full world and never trusts a stale one.
            SandboxNetwork.CheckWorldStateConsistency();

            // A reconnect resets all transaction, owner, team and identity
            // state and is idempotent under repeated drops (R39).
            SandboxNetwork.CheckPoorInternetReconnect();

            EditorUtility.DisplayDialog("Проверка переподключения при плохом интернете",
                "Проверены ограниченный интервал повторного подключения, полный сброс состояния сессии при каждом " +
                "переподключении (транзакции, владельцы конечных точек, команда, снимок мира) и идемпотентность сброса " +
                "при повторных обрывах. Фактическое переподключение при нестабильном интернете подтверждается только " +
                "в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
