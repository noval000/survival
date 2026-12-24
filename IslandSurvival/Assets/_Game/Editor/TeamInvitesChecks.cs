using IslandSurvival.Player;
using UnityEditor;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "invitations, cooperative
    // connection and group markers" (R37): the tier-capped team model, the
    // invitation lifecycle, the host-authoritative roster snapshot and the
    // dedicated teammate markers. Like the other multiplayer checks, the live
    // transport and a second device cannot run on the VPS, so this command
    // validates the contracts on the Mac and keeps the runtime-only parts
    // explicit: actually inviting, accepting, joining and leaving as a team and
    // seeing teammates on the map still needs Play Mode on the Mac and devices.
    public static class TeamInvitesChecks
    {
        [MenuItem("Island Survival/Проверить приглашения, совместное подключение и групповые метки")]
        public static void Check()
        {
            SandboxNetwork.CheckTeamInvites();

            EditorUtility.DisplayDialog("Проверка приглашений, совместного подключения и групповых меток",
                "Проверены пределы составов команд (Соло/Дуэт/Трио/Отряд/Группа/Клан), жизненный цикл " +
                "приглашений, авторитетный снимок состава на хосте и отдельные метки соратников на карте и " +
                "в статусе. Фактические приглашения, совместное подключение и метки между двумя и более " +
                "устройствами подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
