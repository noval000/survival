using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    // Read-only audit of the deterministic part of "base and team owner rights"
    // (R36): a base has exactly one owner, an optional authorized team, and every
    // other player is a stranger. The owner builds in the claim territory, opens
    // and manages the lock and sees the base as "my home"; a team member uses the
    // base without managing the lock or counting as owner; a stranger must pick a
    // locked lock. Like the world-consistency and equipment checks, a live
    // transport and a second device cannot run on the VPS, so this command
    // validates the contracts on the Mac and keeps the runtime-only parts
    // explicit: actual owner/team/stranger behavior across devices still needs
    // Play Mode.
    public static class OwnerRightsChecks
    {
        [MenuItem("Island Survival/Проверить права владельцев баз и команд")]
        public static void Check()
        {
            var root = new GameObject("Проверка прав владельцев баз и команд");
            try
            {
                root.AddComponent<PlayerInventory>().CheckOwnerRights();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            EditorUtility.DisplayDialog("Проверка прав владельцев баз и команд",
                "Проверен единый договор прав: владелец строит, открывает и управляет замком; " +
                "участник команды пользуется базой, но не управляет замком и не считается владельцем; " +
                "чужой игрок не строит, не открывает замок и должен его взламывать. " +
                "Фактические права между двумя и более устройствами подтверждаются только в Play Mode на Mac и устройствах.",
                "ОК");
        }
    }
}
