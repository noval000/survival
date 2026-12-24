using IslandSurvival.UI;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    public static class GameAudioChecks
    {
        [MenuItem("Island Survival/Проверить звуки шагов, окружения, интерфейса и действий")]
        public static void Check()
        {
            // Footsteps, environment loops and world/action sounds (plus the
            // particle budget and feedback shader) are covered by the existing
            // audio asset audit.
            GameplayFeedbackChecks.CheckAudioAssets();
            // The interface layer (tap, confirm, back, error) is the missing
            // R32 piece; it validates its own catalog and asset imports.
            IslandUiAudio.CheckInterfaceContract();
            Debug.Log("Звуки шагов, окружения, интерфейса и действий проверены. Воспроизведение и мобильная приёмка требуют запуска игры.");
        }
    }
}
