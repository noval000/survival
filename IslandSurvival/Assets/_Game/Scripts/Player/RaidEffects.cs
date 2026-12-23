using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // One scene-local emitter serves the existing raid events and successful harvests.
    // No colliders, gameplay callbacks or changes to network state.
    public sealed class RaidEffects : MonoBehaviour
    {
        internal const int MaximumParticlesPerSystem = 144;
        internal const int SpatialVoices = 4;
        private static RaidEffects instance;
        private readonly System.Random random = new System.Random();
        private readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        private readonly AudioSource[] voices = new AudioSource[SpatialVoices];
        private Material material;
        private ParticleSystem dust, debris;
        private Light flash;
        private float flashBorn = float.NegativeInfinity, flashStrength;
        private int nextVoice;

        public static void Play(Vector3 position, bool heavy)
        {
            if (GamePause.Paused || !Application.isFocused) return;
            Get().Explosion(position, heavy);
        }

        internal static void Harvest(Vector3 position, Vector3 normal, ResourceKind kind)
        {
            if (GamePause.Paused || !Application.isFocused) return;
            Get().HarvestContact(position + normal * .045f, normal, kind);
        }

        internal static void Prepare() => Get();

        private static RaidEffects Get()
        {
            if (!instance) instance = new GameObject("Звуки и частицы мира").AddComponent<RaidEffects>();
            return instance;
        }

        private void Awake()
        {
            var shader = Resources.Load<Shader>("WorldFeedback");
            if (shader && shader.isSupported)
            {
                material = new Material(shader);
                dust = CreateEmitter("Пыль и дым", true);
                debris = CreateEmitter("Щепки и осколки", false);
            }
            var lightObject = new GameObject("Вспышка взрыва");
            lightObject.transform.SetParent(transform, false);
            flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, .62f, .25f);
            flash.shadows = LightShadows.None;
            flash.enabled = false;
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = new GameObject("Пространственный звук").AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.dopplerLevel = 0f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 1.5f;
                voices[i] = voice;
            }
            foreach (string name in new[] { "Wood", "Rock", "Berries", "Water", "Explosion", "HeavyExplosion" })
                sounds[name] = IslandAudio.Load(name);
        }

        private ParticleSystem CreateEmitter(string label, bool cloud)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var ps = child.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startSpeed = 0f;
            main.maxParticles = MaximumParticlesPerSystem;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = cloud ? -.04f : .85f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(cloud ? .35f : 1f, 0f), new GradientAlphaKey(1f, .14f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, cloud ? .35f : 1f, 1f, cloud ? 1f : .55f));
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
            });
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            return ps;
        }

        internal static int Budget(int quality, bool explosion)
        {
            quality = GamePause.NormalizeGraphicsLevel(quality);
            return explosion ? 18 + quality * 12 : 5 + quality * 3;
        }

        private int Quality => GamePause.NormalizeGraphicsLevel(PlayerPrefs.GetInt("game.graphics", 1));
        private float Between(float minimum, float maximum) => Mathf.Lerp(minimum, maximum, (float)random.NextDouble());

        private void Emit(ParticleSystem system, Vector3 point, Vector3 normal, int count,
            Color color, float lifetime, float diameter, float speed)
        {
            if (!system) return;
            if (!system.isPlaying) system.Play();
            for (int i = 0; i < count; i++)
            {
                var spread = new Vector3(Between(-1f, 1f), Between(-.2f, 1f), Between(-1f, 1f));
                var direction = (normal + spread * .85f).normalized;
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + spread * .075f,
                    velocity = direction * Between(speed * .35f, speed),
                    startLifetime = Between(lifetime * .65f, lifetime),
                    startSize = Between(diameter * .4f, diameter),
                    startColor = color,
                    rotation = Between(0f, 360f)
                };
                system.Emit(particle, 1);
            }
        }

        private void HarvestContact(Vector3 point, Vector3 normal, ResourceKind kind)
        {
            int count = Budget(Quality, false);
            switch (kind)
            {
                case ResourceKind.Wood:
                    SpatialSound("Wood", point, 16f, .63f);
                    Emit(dust, point, normal, count, new Color(.63f, .45f, .26f, .6f), .55f, .25f, .9f);
                    Emit(debris, point, normal, count, new Color(.64f, .46f, .25f), .65f, .065f, 2.8f);
                    break;
                case ResourceKind.Stone:
                case ResourceKind.IronOre:
                    SpatialSound("Rock", point, 19f, .65f);
                    Emit(dust, point, normal, count, new Color(.58f, .55f, .5f, .6f), .7f, .32f, 1.1f);
                    Emit(debris, point, normal, count, new Color(.61f, .59f, .56f), .5f, .055f, 3f);
                    break;
                case ResourceKind.Berries:
                    SpatialSound("Berries", point, 9f, .48f);
                    Emit(debris, point, normal, count, new Color(.40f, .51f, .20f), .45f, .055f, 1.35f);
                    break;
                case ResourceKind.DrinkingWater:
                    SpatialSound("Water", point, 11f, .55f);
                    Emit(debris, point, Vector3.up, count * 2, new Color(.72f, .86f, .91f, .85f), .4f, .055f, 2.2f);
                    break;
            }
        }

        private void Explosion(Vector3 point, bool heavy)
        {
            int quality = Quality;
            int count = Budget(quality, true);
            if (!heavy) count = count * 2 / 3;
            Emit(dust, point, Vector3.up * .5f, count, new Color(.43f, .37f, .31f, .78f), 1.45f, .85f, 3.2f);
            Emit(dust, point, Vector3.up, count / 2, new Color(.23f, .24f, .25f, .64f), 2.7f, 1.05f, 1.3f);
            Emit(debris, point, Vector3.up * .4f, count / 2, new Color(1f, .58f, .19f), .5f, .085f, heavy ? 6f : 4.5f);
            SpatialSound(heavy ? "HeavyExplosion" : "Explosion", point, heavy ? 70f : 50f, .88f);
            if (quality == 0 || !flash) return;
            flash.transform.position = point + Vector3.up * .4f;
            flash.range = heavy ? 8f : 5f;
            flashStrength = heavy ? 5f : 3.5f;
            flashBorn = Time.unscaledTime;
            flash.intensity = flashStrength;
            flash.enabled = true;
        }

        private void SpatialSound(string name, Vector3 point, float range, float volume)
        {
            if (!sounds.TryGetValue(name, out var clip) || !clip) return;
            int index = nextVoice;
            for (int offset = 0; offset < voices.Length; offset++)
            {
                int candidate = (nextVoice + offset) % voices.Length;
                if (!voices[candidate].isPlaying) { index = candidate; break; }
            }
            nextVoice = (index + 1) % voices.Length;
            var voice = voices[index];
            voice.Stop();
            voice.transform.position = point;
            voice.maxDistance = range;
            voice.volume = volume;
            voice.pitch = Between(.94f, 1.06f);
            voice.clip = clip;
            voice.Play();
        }

        private void Update()
        {
            if (GamePause.Paused || !Application.isFocused)
            {
                ClearPlayback();
                return;
            }
            if (flash && flash.enabled)
            {
                flash.intensity = flashStrength * Mathf.Clamp01(1f - (Time.unscaledTime - flashBorn) / .16f);
                if (flash.intensity <= 0f) flash.enabled = false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ClearPlayback();
        }

        private void ClearPlayback()
        {
            if (dust) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (debris) debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var voice in voices) if (voice) voice.Stop();
            if (flash) flash.enabled = false;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (material) Destroy(material);
        }
    }
}
