using System;
using IslandSurvival.Player;
using UnityEditor;
using UnityEngine;

namespace IslandSurvival.Editor
{
    internal static class GameplayFeedbackChecks
    {
        [MenuItem("Island Survival/Проверить звуки и эффекты")]
        internal static void CheckAudioAssets()
        {
            string[] names =
            {
                "Grass0", "Grass1", "Sand0", "Sand1", "Stone0", "Stone1",
                "Wet0", "Wet1", "Snow0", "Snow1", "Landing", "Swing", "Hurt",
                "Wood", "Rock", "Berries", "Water", "Explosion", "HeavyExplosion",
                "Wind", "Sea", "Rain"
            };
            foreach (string name in names)
            {
                var clip = IslandAudio.Load(name);
                if (!clip || clip.channels != 1 || clip.frequency != 24000 || clip.samples <= 0 ||
                    clip.loadState != AudioDataLoadState.Loaded)
                    throw new InvalidOperationException("Ошибка импорта звука: " + name);
                var samples = new float[clip.samples];
                if (!clip.GetData(samples, 0))
                    throw new InvalidOperationException("Не удалось прочитать звук: " + name);
                float peak = 0f;
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                if (peak < .3f || peak >= .99f)
                    throw new InvalidOperationException("Некорректный уровень звука: " + name);
            }

            string[] surfaces = { "GrassLayer", "DryGrass", "Sand", "Rock", "Marsh", "Snow", "Неизвестный слой" };
            int[] expected = { 0, 0, 1, 2, 3, 4, 0 };
            for (int i = 0; i < surfaces.Length; i++)
                if (IslandAudio.SurfaceIndex(surfaces[i]) != expected[i])
                    throw new InvalidOperationException("Ошибка выбора звука покрытия");

            if (IslandAudio.DamagePulse(0f) != 1f || IslandAudio.DamagePulse(.65f) != 0f ||
                IslandAudio.DamagePulse(.2f) <= IslandAudio.DamagePulse(.4f))
                throw new InvalidOperationException("Ошибка затухания индикации ранения");

            for (int quality = 0; quality <= 2; quality++)
            {
                int count = RaidEffects.Budget(quality, true);
                if (count + count / 2 > RaidEffects.MaximumParticlesPerSystem ||
                    RaidEffects.Budget(quality, false) * 2 > RaidEffects.MaximumParticlesPerSystem)
                    throw new InvalidOperationException("Превышен бюджет частиц");
            }
            var shader = Resources.Load<Shader>("WorldFeedback");
            if (!shader || !shader.isSupported)
                throw new InvalidOperationException("Шейдер частиц отсутствует или не поддерживается");
            Debug.Log("Звуки, выбор покрытий, затухание, бюджеты частиц и шейдер проверены. Воспроизведение и мобильная приёмка требуют запуска игры.");
        }
    }
}
