using System;
using UnityEngine;

namespace IslandSurvival.UI
{
    // Deterministic interface sound layer: one shared, non-spatial voice plays
    // the menu/HUD tap, confirmation, back and error signals. Footsteps,
    // environment ambience and world action sounds remain in IslandAudio /
    // RaidEffects; this class only covers the interface, so it also works in
    // the main menu before the world (and IslandAudio) exists.
    public static class IslandUiAudio
    {
        internal enum Sound { Click, Confirm, Back, Error }

        internal static readonly string[] Names = { "UiClick", "UiConfirm", "UiBack", "UiError" };
        private const float Volume = 0.55f;

        private static AudioSource voice;
        private static readonly AudioClip[] Clips = new AudioClip[Names.Length];

        internal static string Name(Sound sound) => Names[(int)sound];

        private static AudioSource Voice()
        {
            if (voice) return voice;
            var host = new GameObject("Звуки интерфейса");
            UnityEngine.Object.DontDestroyOnLoad(host);
            voice = host.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0f;
            return voice;
        }

        private static AudioClip Clip(Sound sound)
        {
            int index = (int)sound;
            if (Clips[index]) return Clips[index];
            Clips[index] = Resources.Load<AudioClip>("IslandUiAudio/" + Names[index]);
            return Clips[index];
        }

        internal static void Play(Sound sound)
        {
            if (!Application.isFocused) return;
            AudioClip clip = Clip(sound);
            AudioSource source = Voice();
            if (clip && source) source.PlayOneShot(clip, Volume);
        }

        internal static void Click() => Play(Sound.Click);
        internal static void Confirm() => Play(Sound.Confirm);
        internal static void Back() => Play(Sound.Back);
        internal static void Error() => Play(Sound.Error);

#if UNITY_EDITOR
        internal static void CheckInterfaceContract()
        {
            int kinds = Enum.GetValues(typeof(Sound)).Length;
            if (Names.Length != kinds)
                throw new InvalidOperationException("Каталог звуков интерфейса не совпадает с перечислением");

            for (int i = 0; i < Names.Length; i++)
            {
                if (Name((Sound)i) != Names[i] || string.IsNullOrEmpty(Names[i]))
                    throw new InvalidOperationException("Неверное имя звука интерфейса: " + i);
                for (int j = 0; j < i; j++)
                    if (Names[i] == Names[j])
                        throw new InvalidOperationException("Дублирование имён звуков интерфейса: " + Names[i]);
            }

            foreach (string name in Names)
            {
                var clip = Resources.Load<AudioClip>("IslandUiAudio/" + name);
                if (!clip || clip.channels != 1 || clip.frequency != 24000 || clip.samples <= 0 ||
                    clip.loadState != AudioDataLoadState.Loaded)
                    throw new InvalidOperationException("Ошибка импорта звука интерфейса: " + name);
            }
        }
#endif
    }
}
