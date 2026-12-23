using UnityEngine;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class IslandAudio : MonoBehaviour
    {
        private static readonly string[] SurfaceNames = { "Grass", "Sand", "Stone", "Wet", "Snow" };
        private readonly AudioClip[,] footfalls = new AudioClip[5, 2];
        private readonly RaycastHit[] groundHits = new RaycastHit[16];
        private CharacterController motor;
        private PlayerInventory inventory;
        private SandboxNetwork network;
        private HouseBuilder builder;
        private SurvivalVitals vitals;
        private IslandAtmosphere atmosphere;
        private Camera view;
        private AudioSource steps, action, wind, sea, rain;
        private AudioClip landing, swing, hurt;
        private Transform ocean;
        private Texture2D damageVignette;
        private float distance, previousHealth, damageAt = float.NegativeInfinity, damageStrength;
        private bool grounded, observedMovement, observedHealth;
        private int stepVariant;

        internal static AudioClip Load(string name) => Resources.Load<AudioClip>("IslandAudio/" + name);

        private AudioSource Source(bool loop, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        private AudioSource Loop(string name)
        {
            var source = Source(true, 0f);
            source.clip = Load(name);
            return source;
        }

        private void Start()
        {
            motor = GetComponent<CharacterController>();
            inventory = GetComponent<PlayerInventory>();
            network = GetComponent<SandboxNetwork>();
            builder = GetComponent<HouseBuilder>();
            vitals = GetComponent<SurvivalVitals>();
            atmosphere = GetComponent<IslandAtmosphere>();
            view = GetComponentInChildren<Camera>();
            var water = GameObject.Find("Ocean");
            if (water) ocean = water.transform;
            steps = Source(false, .50f);
            action = Source(false, .38f);
            wind = Loop("Wind");
            sea = Loop("Sea");
            rain = Loop("Rain");
            for (int surface = 0; surface < SurfaceNames.Length; surface++)
                for (int variant = 0; variant < 2; variant++)
                    footfalls[surface, variant] = Load(SurfaceNames[surface] + variant);
            landing = Load("Landing");
            swing = Load("Swing");
            hurt = Load("Hurt");

            // The listener owns master volume, including spatial effects.
            AudioListener.volume = GamePause.NormalizeVolume(PlayerPrefs.GetFloat("menu.volume", 1f));
            damageVignette = CreateVignette();
            RaidEffects.Prepare();
        }

        private bool WorldVisible => inventory && inventory.LocalWorldReady &&
            !GamePause.Paused && Application.isFocused;

        private bool GameplayVisible => WorldVisible && !inventory.IsOpen &&
            !inventory.GameplayMapOpen && (!network || !network.GameplayMapOpen) &&
            (!builder || !builder.IsPickerOpen) && (!vitals || vitals.Health > 0f);

        private static void Ambient(AudioSource source, float target)
        {
            if (!source || !source.clip) return;
            if (!source.isPlaying) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * .7f);
        }

        private void LateUpdate()
        {
            if (!steps || !motor) return;
            if (!WorldVisible)
            {
                ResetPlayback();
                return;
            }
            float windStrength = atmosphere ? atmosphere.WindIntensity : .3f;
            float rainStrength = atmosphere && atmosphere.WeatherLabel != "Снег" ? atmosphere.RainIntensity : 0f;
            float exposure = vitals ? vitals.ShelterExposure : 1f;
            float heightAboveSea = transform.position.y - (ocean ? ocean.position.y : 23f);
            Ambient(wind, (.035f + windStrength * .20f) * exposure);
            Ambient(sea, .26f * (1f - Mathf.InverseLerp(2f, 42f, heightAboveSea)));
            Ambient(rain, .24f * rainStrength * Mathf.Lerp(.28f, 1f, exposure));
            ObserveHealth();
            if (!GameplayVisible || !motor.enabled)
            {
                ResetMovement();
                action.Stop();
                return;
            }
            UpdateSteps();
        }

        private void UpdateSteps()
        {
            var velocity = motor.velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            bool onGround = motor.isGrounded;
            // Do not play a landing on initial spawn, when resuming or reopening the HUD.
            if (observedMovement && onGround && !grounded)
            {
                PlayStep(landing, .85f, .9f);
                distance = 0f;
            }
            else if (onGround && speed > .3f)
            {
                distance += speed * Time.deltaTime;
                float stride = speed > 5f ? 1.8f : 1.55f;
                if (distance >= stride)
                {
                    distance %= stride;
                    int surface = GroundSurface();
                    stepVariant = 1 - stepVariant;
                    PlayStep(footfalls[surface, stepVariant], speed > 5f ? 1f : .76f,
                        stepVariant == 0 ? .96f : 1.04f);
                }
            }
            else distance = 0f;
            grounded = onGround;
            observedMovement = true;
        }

        private void PlayStep(AudioClip clip, float gain, float pitch)
        {
            if (!clip) return;
            steps.pitch = pitch;
            steps.PlayOneShot(clip, gain);
        }

        private int GroundSurface()
        {
            Bounds bounds = motor.bounds;
            int count = Physics.RaycastNonAlloc(bounds.center, Vector3.down, groundHits,
                bounds.extents.y + .45f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            RaycastHit ground = default;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
                ground = hit;
                nearest = hit.distance;
            }
            if (!ground.collider) return 0;
            if (!(ground.collider is TerrainCollider)) return 2;
            var terrain = ground.collider.GetComponent<Terrain>();
            if (!terrain || !terrain.terrainData) return 0;
            var data = terrain.terrainData;
            Vector3 local = ground.point - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            var layers = data.terrainLayers;
            if (layers.Length == 0) return 0;
            var weights = data.GetAlphamaps(x, z, 1, 1);
            int dominant = 0;
            for (int i = 1; i < layers.Length && i < weights.GetLength(2); i++)
                if (weights[0, 0, i] > weights[0, 0, dominant]) dominant = i;
            return SurfaceIndex(layers[dominant] ? layers[dominant].name : "");
        }

        internal static int SurfaceIndex(string layer)
        {
            switch (layer)
            {
                case "Sand": return 1;
                case "Rock": return 2;
                case "Marsh": return 3;
                case "Snow": return 4;
                default: return 0;
            }
        }

        internal void PlaySwing()
        {
            if (action && swing && GameplayVisible) action.PlayOneShot(swing);
        }

        private void ObserveHealth()
        {
            if (!vitals) return;
            float health = vitals.Health;
            float loss = previousHealth - health;
            if (observedHealth && health > 0f && loss >= 1.5f && GameplayVisible)
            {
                damageStrength = Mathf.Lerp(.24f, .68f, Mathf.InverseLerp(1.5f, 35f, loss));
                damageAt = Time.unscaledTime;
                if (hurt) action.PlayOneShot(hurt);
            }
            if (!GameplayVisible) damageAt = float.NegativeInfinity;
            previousHealth = health;
            observedHealth = true;
        }

        internal static float DamagePulse(float elapsed) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .65f));

        private static Texture2D CreateVignette()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Края экрана при ранении", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x / (size - 1f) * 2f - 1f);
                float dy = Mathf.Abs(y / (size - 1f) * 2f - 1f);
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, 1f, Mathf.Max(dx, dy)));
                pixels[y * size + x] = new Color32(106, 20, 15, (byte)Mathf.RoundToInt(edge * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !view || !damageVignette || !GameplayVisible || !vitals) return;
            float alpha = damageStrength * DamagePulse(Time.unscaledTime - damageAt);
            if (vitals.Health <= 25f || vitals.Bleeding > 0f) alpha = Mathf.Max(alpha, .16f);
            if (alpha <= 0f) return;
            var rect = view.pixelRect;
            rect.y = Screen.height - rect.yMax;
            int depth = GUI.depth;
            Color color = GUI.color;
            GUI.depth = 100;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, damageVignette);
            GUI.color = color;
            GUI.depth = depth;
        }

        private void ResetMovement()
        {
            distance = 0f;
            observedMovement = false;
            if (steps) steps.Stop();
        }

        private void Silence()
        {
            ResetMovement();
            if (action) action.Stop();
            SilenceLoop(wind);
            SilenceLoop(sea);
            SilenceLoop(rain);
        }

        private static void SilenceLoop(AudioSource source)
        {
            if (!source) return;
            source.volume = 0f;
            if (source.isPlaying) source.Stop();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetPlayback();
        }

        private void OnDisable() => ResetPlayback();

        private void ResetPlayback()
        {
            Silence();
            observedHealth = false;
            damageAt = float.NegativeInfinity;
        }

        private void OnDestroy()
        {
            if (steps) Destroy(steps);
            if (action) Destroy(action);
            if (wind) Destroy(wind);
            if (sea) Destroy(sea);
            if (rain) Destroy(rain);
            if (damageVignette) Destroy(damageVignette);
        }
    }
}
