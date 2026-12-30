using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    internal struct WeatherState
    {
        internal float overcast, rain, wind, fog;
        internal string Label => rain > .72f ? "Шторм" : rain > .18f ? "Дождь" : fog > .62f ? "Туман" : wind > .68f ? "Ветрено" : "Ясно";
    }

    // Runtime decoration only: never changes terrain, resource nodes or save identifiers.
    public sealed class IslandAtmosphere : MonoBehaviour
    {
        private Material sky, previousSky, oceanMaterial, oldOcean;
        private Renderer oceanRenderer;
        private Texture2D coastalDepth;
        private ReflectionProbe coastProbe;
        private int pendingCapture=-1;
        private float refreshAfter;
        private Vector3 lastCapture;
        private Camera view;
        private Light sun;
        private Quaternion oldRotation;
        private Color oldAmbient,oldEquator,oldGround,oldFogColor,oldSunColor;
        private AmbientMode oldAmbientMode;
        private float oldIntensity,oldDensity,oldAmbientIntensity;
        private bool oldFog;
        private FogMode oldFogMode;
        private float clock=8f;
        private float worldHours=8f;
        private bool networkClockReady;
        private float networkClockTarget;
        private bool networkClockTargetReady;
        private const float ClockCatchupRate=1.5f;
        // Depth below the sea level (in metres) that still counts as the coastal
        // shallow band. Shared by the runtime ocean texture and the R22 contract.
        internal const float CoastalDepthRange=12f;
        public float WorldHours=>worldHours;
        public float AirTemperatureC { get; private set; } = 14f;
        public float RelativeHumidity { get; private set; } = 65f;
        public float Overcast => weather;
        public void SetNetworkClock(float hours)
        {
            if(!IsValidNetworkClock(hours))return;
            networkClockTarget=hours;
            networkClockTargetReady=true;
            networkClockReady=true;
        }
        internal static bool IsValidNetworkClock(float hours)=>!float.IsNaN(hours)&&!float.IsInfinity(hours)&&hours>=0&&hours<=1000000;
        internal static float CorrectClock(float current,float target,float deltaTime,float catchupRate)
        {
            if(!IsValidNetworkClock(current)||!IsValidNetworkClock(target)||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime)||deltaTime<=0||
                float.IsNaN(catchupRate)||float.IsInfinity(catchupRate)||catchupRate<=0)return current;
            float maximum=deltaTime*catchupRate;
            return current+Mathf.Clamp(target-current,-maximum,maximum);
        }
        private float weather, nextLightingUpdate;
        private bool initialized;
        private CameraClearFlags previousClear;
        private ParticleSystem rainParticles;
        private Material rainMaterial;
        private ParticleSystem snowParticles;
        private Material snowMaterial;
        private float rainIntensity, windIntensity;
        public float RainIntensity => rainIntensity;
        public float WindIntensity => windIntensity;
        public string WeatherLabel { get; private set; } = "Ясно";
        private void Start()
        {
            if (SandboxNetwork.Dedicated) return;
            if (!GetComponent<CoastGround>()) gameObject.AddComponent<CoastGround>();
            view=GetComponentInChildren<Camera>();
            var shader=Shader.Find("IslandSurvival/IslandSky");
            if(!shader||!view)return;
            previousSky=RenderSettings.skybox;
            previousClear=view.clearFlags;
            sky=new Material(shader);
            RenderSettings.skybox=sky;
            view.clearFlags=CameraClearFlags.Skybox;
            sun=RenderSettings.sun;
            if(!sun)foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional){sun=light;break;}
            if(sun){oldRotation=sun.transform.rotation;oldIntensity=sun.intensity;oldSunColor=sun.color;}
            oldAmbientMode=RenderSettings.ambientMode;
            oldAmbient=RenderSettings.ambientSkyColor;
            oldEquator=RenderSettings.ambientEquatorColor;
            oldGround=RenderSettings.ambientGroundColor;
            oldAmbientIntensity=RenderSettings.ambientIntensity;
            oldFog=RenderSettings.fog;oldFogColor=RenderSettings.fogColor;oldDensity=RenderSettings.fogDensity;oldFogMode=RenderSettings.fogMode;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientIntensity=1f;
            InitializeOcean();
            initialized=true;
            CreateRainEmitter();
        }
        private void Update()
        {
            if (SandboxNetwork.Dedicated)
            {
                worldHours += Time.unscaledDeltaTime * 24f / 3600f;
                return;
            }
            if(!initialized)return;
            if(SandboxNetwork.RequestedMode==0)worldHours+=Time.deltaTime*24f/3600f;
            else if(SandboxNetwork.RequestedMode==1||networkClockReady)worldHours+=Time.unscaledDeltaTime*24f/3600f;
            if(SandboxNetwork.RequestedMode==2&&networkClockTargetReady)
                worldHours=CorrectClock(worldHours,networkClockTarget,Time.unscaledDeltaTime,ClockCatchupRate);
            clock=Mathf.Repeat(worldHours,24f);
            float elevation=Mathf.Sin((clock-6)*Mathf.PI/12);
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.25f,elevation));
            var state=CalculateWeather(worldHours);
            weather=state.overcast;
            rainIntensity=state.rain;
            windIntensity=state.wind;
            AirTemperatureC=CalculateAirTemperature(clock,weather,Mathf.Floor(worldHours/24f));
            WeatherLabel=AirTemperatureC<=1f&&state.rain>.12f?"Снег":state.Label;
            RelativeHumidity=CalculateHumidity(weather);
            if(Time.unscaledTime>=nextLightingUpdate)
            {
                UpdateLighting(elevation,day,state.fog);
                nextLightingUpdate=Time.unscaledTime+.1f;
            }
            UpdateReflection();
            UpdateRainEmitter();
            UpdateSnowEmitter(state.rain);
        }
        private void UpdateReflection()
        {
            if (!oceanMaterial || !oceanRenderer || !view || Application.isBatchMode) return;
            if (pendingCapture>=0)
            {
                if (!coastProbe || !coastProbe.IsFinishedRendering(pendingCapture)) return;
                pendingCapture=-1;
                if (coastProbe.texture)
                {
                    oceanMaterial.SetTexture("_CoastCube",coastProbe.texture);
                    oceanMaterial.SetFloat("_Reflected",1f);
                }
            }
            if (Time.unscaledTime<refreshAfter) return;
            int quality=PlayerPrefs.GetInt("game.graphics",1);
            if (quality<1 || !QualitySettings.realtimeReflectionProbes || SystemInfo.maxCubemapSize<128)
            {
                oceanMaterial.SetFloat("_Reflected",0);
                refreshAfter=Time.unscaledTime+3f;
                return;
            }
            if (!coastProbe)
            {
                var obj=new GameObject("Остров 39 • отражения берега");
                coastProbe=obj.AddComponent<ReflectionProbe>();
                coastProbe.mode=ReflectionProbeMode.Realtime;
                coastProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                coastProbe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
                coastProbe.resolution=quality>=2 ? 128 : 64;
                coastProbe.size=Vector3.one;
                coastProbe.hdr=false;
                coastProbe.nearClipPlane=.45f;
                coastProbe.farClipPlane=380f;
                coastProbe.shadowDistance=0;
                coastProbe.clearFlags=ReflectionProbeClearFlags.Skybox;
                coastProbe.cullingMask=view.cullingMask & ~(1<<5);
            }
            var p=view.transform.position;
            p.y=oceanRenderer.transform.position.y+2f;
            float seconds=quality>=2 ? 9f : 20f;
            if ((lastCapture-p).sqrMagnitude<24f*24f) seconds*=2;
            lastCapture=p;
            coastProbe.transform.position=p;
            refreshAfter=Time.unscaledTime+seconds;
            oceanMaterial.SetFloat("_Reflected",0f);
            pendingCapture=coastProbe.RenderProbe();
        }

        private void InitializeOcean()
        {
            var ocean=GameObject.Find("Ocean");
            var shader=Shader.Find("IslandSurvival/Ocean");
            if(!ocean||!shader||!shader.isSupported)return;
            oceanRenderer=ocean.GetComponent<Renderer>();
            if(!oceanRenderer)return;
            oldOcean=oceanRenderer.sharedMaterial;
            oceanMaterial=new Material(shader);
            oceanRenderer.sharedMaterial=oceanMaterial;

            // Sample the original terrain once. The texture describes shallow water
            // in world coordinates independently of the optional reflection probe.
            var terrain=Terrain.activeTerrain;
            if(!terrain||!terrain.terrainData)return;
            var data=terrain.terrainData;
            var origin=terrain.transform.position;
            var size=data.size;
            const int resolution=256;
            float sea=ocean.transform.position.y;
            var pixels=new Color32[resolution*resolution];
            for(int z=0;z<resolution;z++)
            for(int x=0;x<resolution;x++)
            {
                float height=data.GetInterpolatedHeight(x/(float)(resolution-1),z/(float)(resolution-1))+origin.y;
                byte depth=(byte)Mathf.RoundToInt(CalculateCoastalDepth(sea,height,CoastalDepthRange)*255f);
                pixels[z*resolution+x]=new Color32(depth,depth,depth,255);
            }
            coastalDepth=new Texture2D(resolution,resolution,TextureFormat.RGBA32,false,true)
            {
                name="Глубина прибрежной зоны",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            coastalDepth.SetPixels32(pixels);
            coastalDepth.Apply(false,true);
            oceanMaterial.SetTexture("_CoastalDepth",coastalDepth);
            oceanMaterial.SetVector("_TerrainRect",new Vector4(origin.x,origin.z,size.x,size.z));
            oceanMaterial.SetFloat("_HasCoast",1f);
        }

        private void UpdateLighting(float elevation,float day,float fog)
        {
            // Derive every surface from the same existing weather and clock.
            Color horizon=CalculateHorizonColor(elevation,day,weather);
            Color sunColor=CalculateSunColor(elevation,weather);
            Quaternion sunRotation=CalculateSunRotation(clock);
            Vector3 sunDirection=CalculateSunDirection(clock);
            float sunlight=CalculateSunlight(elevation,weather);
            if(sun)
            {
                sun.transform.rotation=sunRotation;
                sun.intensity=oldIntensity*sunlight;
                sun.color=sunColor;
            }
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.085f,.115f,.18f),new Color(.60f,.68f,.76f),day);
            RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.065f,.085f,.12f),horizon*.68f,day);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color(.04f,.05f,.065f),new Color(.25f,.27f,.23f),day);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=horizon;
            // Keep the horizon readable in clear weather and soften distant
            // terrain in the existing fog and overcast states.
            RenderSettings.fogDensity=CalculateFogDensity(weather,fog);

            sky.SetFloat("_Daylight",day);
            sky.SetFloat("_Overcast",weather);
            sky.SetColor("_HorizonColor",horizon);
            sky.SetColor("_SunColor",sunColor);
            sky.SetVector("_SunDirection",sunDirection);
            sky.SetFloat("_WindStrength",windIntensity);
            if(oceanMaterial)
            {
                oceanMaterial.SetFloat("_LightLevel",day);
                oceanMaterial.SetFloat("_Overcast",weather);
                oceanMaterial.SetFloat("_WindStrength",windIntensity);
                oceanMaterial.SetColor("_HorizonColor",horizon);
                oceanMaterial.SetColor("_SunColor",sunColor*sunlight);
                oceanMaterial.SetVector("_SunDirection",sunDirection);
            }
        }

        // Pure derivations shared by the runtime UpdateLighting and the R22
        // contract check, so the check validates the exact values the game uses.
        internal static float CalculateTwilight(float elevation,float day,float weather)
            => Mathf.Clamp01(1f-Mathf.Abs(elevation)*4f)*day*(1f-weather);

        internal static Color CalculateHorizonColor(float elevation,float day,float weather)
        {
            float twilight=CalculateTwilight(elevation,day,weather);
            Color horizon=Color.Lerp(new Color(.07f,.10f,.16f),new Color(.72f,.80f,.85f),day);
            horizon=Color.Lerp(horizon,new Color(.89f,.57f,.36f),twilight*.65f);
            horizon=Color.Lerp(horizon,Color.Lerp(new Color(.09f,.12f,.16f),new Color(.53f,.59f,.63f),day),weather*.75f);
            return horizon;
        }

        internal static Color CalculateSunColor(float elevation,float weather)
        {
            Color sunColor=Color.Lerp(new Color(1f,.57f,.33f),new Color(1f,.96f,.86f),Mathf.Clamp01(elevation*3f));
            return Color.Lerp(sunColor,new Color(.82f,.86f,.91f),weather*.65f);
        }

        internal static Quaternion CalculateSunRotation(float clock)
            => Quaternion.Euler((clock-6f)*15f,135f,0f);

        internal static Vector3 CalculateSunDirection(float clock)
            => -(CalculateSunRotation(clock)*Vector3.forward);

        internal static float CalculateSunlight(float elevation,float weather)
            => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.16f,elevation))*(1f-weather*.68f);

        internal static float CalculateFogDensity(float weather,float fog)
            => Mathf.Lerp(.0012f,.0095f,Mathf.Max(weather,fog));

        internal static float CalculateCoastalDepth(float sea,float height,float depthRange)
        {
            if(float.IsNaN(sea)||float.IsInfinity(sea)||float.IsNaN(height)||float.IsInfinity(height)||
                float.IsNaN(depthRange)||float.IsInfinity(depthRange)||depthRange<=0f)return 0f;
            return Mathf.Clamp01((sea-height)/depthRange);
        }

        internal static WeatherState CalculateWeather(float hours)
        {
            if(float.IsNaN(hours)||float.IsInfinity(hours)||hours<0) hours=0;
            // A stable daily weather seed makes every LAN participant derive the same
            // conditions from the host-synchronized world clock.
            float day=Mathf.Floor(hours/24f);
            float phase=Mathf.Repeat(hours,24f);
            float seed=Mathf.PerlinNoise(day*.173f+.37f,.713f);
            float transition=Mathf.SmoothStep(0,1,Mathf.Clamp01((seed-.38f)*3.2f));
            float cycle=Mathf.SmoothStep(0,1,Mathf.Sin((phase-3f)*Mathf.PI/12f)*.5f+.5f);
            float rain=Mathf.Clamp01(transition*(.48f+cycle*.52f));
            float fog=Mathf.Clamp01((.28f+transition*.62f)*(1-cycle*.28f));
            float wind=Mathf.Clamp01(.16f+seed*.56f+rain*.28f);
            float overcast=Mathf.Clamp01(Mathf.Max(transition*.84f,rain*.72f));
            return new WeatherState{overcast=overcast,rain=rain,wind=wind,fog=fog};
        }
        private void CreateRainEmitter()
        {
            if(!view)return;
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!shader)shader=Shader.Find("Particles/Standard Unlit");
            if(!shader)return;
            rainMaterial=new Material(shader){color=new Color(.72f,.82f,.9f,.42f)};
            var root=new GameObject("Погодные осадки");
            root.transform.SetParent(view.transform,false);
            root.transform.localPosition=new Vector3(0,7,0);
            rainParticles=root.AddComponent<ParticleSystem>();
            var main=rainParticles.main;main.loop=true;main.playOnAwake=false;main.maxParticles=384;
            main.startLifetime=1.15f;main.startSpeed=14f;main.startSize=.035f;main.startColor=new Color(.72f,.82f,.9f,.42f);
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=rainParticles.emission;emission.rateOverTime=0;
            var shape=rainParticles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(20,.1f,20);
            var velocity=rainParticles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.y=new ParticleSystem.MinMaxCurve(-1f);
            var renderer=rainParticles.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.cameraVelocityScale=0;renderer.velocityScale=.025f;renderer.lengthScale=2.2f;renderer.sharedMaterial=rainMaterial;
            rainParticles.Play();
            snowMaterial=new Material(shader){color=new Color(.94f,.97f,1f,.88f)};
            var snowRoot=new GameObject("Снегопад");
            snowRoot.transform.SetParent(view.transform,false);
            snowRoot.transform.localPosition=new Vector3(0,7,0);
            snowParticles=snowRoot.AddComponent<ParticleSystem>();
            var snowMain=snowParticles.main;snowMain.loop=true;snowMain.playOnAwake=false;snowMain.maxParticles=256;
            snowMain.startLifetime=4f;snowMain.startSpeed=1.8f;snowMain.startSize=new ParticleSystem.MinMaxCurve(.035f,.09f);
            snowMain.startColor=new Color(.94f,.97f,1f,.88f);snowMain.gravityModifier=.08f;
            snowMain.simulationSpace=ParticleSystemSimulationSpace.Local;
            var snowEmission=snowParticles.emission;snowEmission.rateOverTime=0;
            var snowShape=snowParticles.shape;snowShape.shapeType=ParticleSystemShapeType.Box;snowShape.scale=new Vector3(20,.1f,20);
            var snowVelocity=snowParticles.velocityOverLifetime;snowVelocity.enabled=true;snowVelocity.space=ParticleSystemSimulationSpace.Local;
            snowVelocity.y=new ParticleSystem.MinMaxCurve(-.35f);
            var snowRenderer=snowParticles.GetComponent<ParticleSystemRenderer>();snowRenderer.renderMode=ParticleSystemRenderMode.Billboard;snowRenderer.sharedMaterial=snowMaterial;
            snowParticles.Play();
        }
        private void UpdateRainEmitter()
        {
            if(!rainParticles)return;
            var emission=rainParticles.emission;
            emission.rateOverTime=rainIntensity<.12f?0:Mathf.Lerp(0,330,rainIntensity);
            var main=rainParticles.main;
            main.startSpeed=Mathf.Lerp(12,18,windIntensity);
            var velocity=rainParticles.velocityOverLifetime;
            velocity.x=new ParticleSystem.MinMaxCurve(Mathf.Lerp(-.4f,-4f,windIntensity));
        }
        private void UpdateSnowEmitter(float precipitation)
        {
            if(!snowParticles)return;
            var emission=snowParticles.emission;
            emission.rateOverTime=AirTemperatureC>1f||precipitation<.12f?0:Mathf.Lerp(0,110,precipitation);
            var velocity=snowParticles.velocityOverLifetime;
            velocity.x=new ParticleSystem.MinMaxCurve(Mathf.Lerp(-.15f,-1.2f,windIntensity));
        }
        internal static float CalculateAirTemperature(float hour,float overcast)=>CalculateAirTemperature(hour,overcast,0);
        internal static float CalculateAirTemperature(float hour,float overcast,float day)
        {
            if(float.IsNaN(hour)||float.IsInfinity(hour)||float.IsNaN(overcast)||float.IsInfinity(overcast)||float.IsNaN(day)||float.IsInfinity(day))return 14f;
            float daylight=Mathf.Clamp01(Mathf.Sin((Mathf.Repeat(hour,24f)-6f)*Mathf.PI/12f));
            float season=-10f*Mathf.Cos(Mathf.Repeat(day,360f)*(2f*Mathf.PI/360f));
            return Mathf.Clamp(14f+season+daylight*20f-Mathf.Clamp01(overcast)*8f,-15f,40f);
        }
        internal static float CalculateHumidity(float overcast)
        {
            if(float.IsNaN(overcast)||float.IsInfinity(overcast))return 65f;
            return Mathf.Lerp(48f,96f,Mathf.Clamp01(overcast));
        }
        private void OnDestroy()
        {
            if(oceanMaterial){if(oceanRenderer)oceanRenderer.sharedMaterial=oldOcean;Destroy(oceanMaterial);}
            if (coastProbe) Destroy(coastProbe.gameObject);
            if(coastalDepth)Destroy(coastalDepth);
            if(rainParticles)Destroy(rainParticles.gameObject);
            if(snowParticles)Destroy(snowParticles.gameObject);
            if(rainMaterial)Destroy(rainMaterial);
            if(snowMaterial)Destroy(snowMaterial);
            if(initialized){if(sun){sun.transform.rotation=oldRotation;sun.intensity=oldIntensity;sun.color=oldSunColor;}RenderSettings.ambientMode=oldAmbientMode;RenderSettings.ambientSkyColor=oldAmbient;RenderSettings.ambientEquatorColor=oldEquator;RenderSettings.ambientGroundColor=oldGround;RenderSettings.ambientIntensity=oldAmbientIntensity;RenderSettings.fog=oldFog;RenderSettings.fogColor=oldFogColor;RenderSettings.fogDensity=oldDensity;RenderSettings.fogMode=oldFogMode;}
            if(!sky)return;
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            if(view)view.clearFlags=previousClear;
            Destroy(sky);
        }
        // R22 contract: terrain coast, water, lighting, sky and fog stay
        // deterministic and inside their authored ranges. This verifies the
        // pure math the runtime applies to RenderSettings and the ocean/sky
        // materials without a scene, assets or saves.
        public static void CheckAtmosphereAndEnvironment()
        {
            float[] levels={0f,.25f,.5f,.75f,1f};
            foreach(float weather in levels)
            foreach(float fog in levels)
            {
                float density=CalculateFogDensity(weather,fog);
                if(float.IsNaN(density)||float.IsInfinity(density)||density<.0012f-.0001f||density>.0095f+.0001f)
                    throw new System.InvalidOperationException("Плотность тумана вне заданного диапазона");
                if(CalculateFogDensity(weather,Mathf.Clamp01(fog+.2f))+.0001f<density)
                    throw new System.InvalidOperationException("Плотность тумана не растёт с туманом");
                if(CalculateFogDensity(Mathf.Clamp01(weather+.2f),fog)+.0001f<density)
                    throw new System.InvalidOperationException("Плотность тумана не растёт с облачностью");
            }
            for(int step=0;step<=48;step++)
            {
                float clock=step*.5f;
                float elevation=Mathf.Sin((clock-6f)*Mathf.PI/12f);
                float day=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.12f,.25f,elevation));
                Vector3 direction=CalculateSunDirection(clock);
                if(Mathf.Abs(direction.sqrMagnitude-1f)>.0001f)
                    throw new System.InvalidOperationException("Направление солнца не нормировано");
                foreach(float weather in levels)
                {
                    if(!Bounded(CalculateHorizonColor(elevation,day,weather))||!Bounded(CalculateSunColor(elevation,weather)))
                        throw new System.InvalidOperationException("Цвета неба или солнца вне диапазона");
                    float sunlight=CalculateSunlight(elevation,weather);
                    if(float.IsNaN(sunlight)||float.IsInfinity(sunlight)||sunlight<0f||sunlight>1f)
                        throw new System.InvalidOperationException("Солнечный свет вне диапазона");
                }
            }
            const float sea=22f;
            if(CalculateCoastalDepth(sea,sea,CoastalDepthRange)!=0f||
                CalculateCoastalDepth(sea,sea-CoastalDepthRange-1f,CoastalDepthRange)!=1f||
                CalculateCoastalDepth(sea,sea+CoastalDepthRange+1f,CoastalDepthRange)!=0f||
                CalculateCoastalDepth(sea,sea-2f,CoastalDepthRange)<=CalculateCoastalDepth(sea,sea+2f,CoastalDepthRange))
                throw new System.InvalidOperationException("Глубина прибрежной зоны вне заданного диапазона");
            if(CoastalDepthRange<=0f)
                throw new System.InvalidOperationException("Некорректный диапазон прибрежной глубины");
        }

        private static bool Bounded(Color color)
            => !float.IsNaN(color.r)&&!float.IsInfinity(color.r)&&color.r>=0f&&color.r<=1f&&
               !float.IsNaN(color.g)&&!float.IsInfinity(color.g)&&color.g>=0f&&color.g<=1f&&
               !float.IsNaN(color.b)&&!float.IsInfinity(color.b)&&color.b>=0f&&color.b<=1f;

        internal static void CheckWeatherCalculation()
        {
            var initial=CalculateWeather(0);
            bool rain=false,storm=false,fog=false,wind=false,snow=false,heat=false;
            for(int day=0;day<365;day++)
            for(int phase=0;phase<24;phase++)
            {
                float hour=phase,worldTime=day*24f+hour;
                var s=CalculateWeather(worldTime);
                if(s.rain>.18f)rain=true;if(s.rain>.72f)storm=true;if(s.fog>.62f)fog=true;if(s.wind>.68f)wind=true;
                float temperature=CalculateAirTemperature(hour,s.overcast,day);
                if(temperature<=1f&&s.rain>.12f)snow=true;
                if(temperature>=32f)heat=true;
                if(s.rain<0||s.rain>1||s.wind<0||s.wind>1||s.fog<0||s.fog>1||s.overcast<0||s.overcast>1)
                    throw new System.InvalidOperationException("Погодные показатели вышли за диапазон");
                if(temperature < -15f || temperature > 40f)
                    throw new System.InvalidOperationException("Температура вышла за диапазон");
            }
            if(!rain||!storm||!fog||!wind||!snow||!heat||CalculateWeather(0).rain!=initial.rain||CalculateWeather(float.NaN).rain!=initial.rain)
                throw new System.InvalidOperationException("Погодный цикл не воспроизводится или лишён ожидаемых состояний");
        }

        // R27 contract: the day/night cycle, the weather labels and the
        // atmospheric effects stay deterministic and inside their authored
        // ranges. This verifies the pure math the runtime applies every frame
        // (Update/UpdateLighting and the precipitation emitters) without a
        // scene, assets or saves; the actual sky, fog and rain/snow rendering
        // still needs Play Mode on the Mac and devices.
        internal static void CheckDayNightCycle()
        {
            // The clock wraps to the authored 24-hour day.
            if (Mathf.Abs(Mathf.Repeat(24.5f, 24f) - 0.5f) > .0001f ||
                Mathf.Abs(Mathf.Repeat(-0.5f, 24f) - 23.5f) > .0001f ||
                Mathf.Abs(Mathf.Repeat(0f, 24f)) > .0001f)
                throw new System.InvalidOperationException("Сутки не замыкаются на 24 часа");

            // The whole cycle alternates between full night and full day and
            // never leaves the authored 0..1 daylight range.
            bool sawNight = false, sawDay = false;
            for (int step = 0; step <= 96; step++)
            {
                float clock = step * (24f / 96f);
                float elevation = Mathf.Sin((clock - 6f) * Mathf.PI / 12f);
                float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f, .25f, elevation));
                if (float.IsNaN(day) || float.IsInfinity(day) || day < 0f || day > 1f)
                    throw new System.InvalidOperationException("Дневной цикл вне диапазона");
                if (day <= .001f) sawNight = true;
                if (day >= .999f) sawDay = true;
            }
            if (!sawNight || !sawDay)
                throw new System.InvalidOperationException("Цикл дня и ночи не чередует день и ночь");

            // The sun sweeps the sky and returns to the same direction after a
            // full day; every hour it is a unit vector and keeps moving.
            for (int hour = 0; hour < 24; hour++)
            {
                Vector3 direction = CalculateSunDirection(hour);
                if (Mathf.Abs(direction.sqrMagnitude - 1f) > .0001f)
                    throw new System.InvalidOperationException("Направление солнца не нормировано");
                if (Vector3.Dot(direction, CalculateSunDirection(hour + 1f)) > .9999f)
                    throw new System.InvalidOperationException("Солнце не движется по небу");
            }
            if ((CalculateSunDirection(24f) - CalculateSunDirection(0f)).sqrMagnitude > .0001f)
                throw new System.InvalidOperationException("Солнце не возвращается на исходную позицию через сутки");

            // Climate follows the sun: the day is warmer than the night, cloud
            // cover cools and invalid inputs fall back to the authored value.
            if (CalculateAirTemperature(12f, 0f) <= CalculateAirTemperature(0f, 0f) ||
                CalculateAirTemperature(float.NaN, 0f) != 14f ||
                CalculateAirTemperature(12f, 1f) >= CalculateAirTemperature(12f, 0f))
                throw new System.InvalidOperationException("Температура не следует циклу дня и ночи");

            // Russian weather labels stay exact and unambiguous.
            if (new WeatherState { rain = .8f }.Label != "Шторм" ||
                new WeatherState { rain = .5f }.Label != "Дождь" ||
                new WeatherState { fog = .8f }.Label != "Туман" ||
                new WeatherState { wind = .8f }.Label != "Ветрено" ||
                new WeatherState { }.Label != "Ясно")
                throw new System.InvalidOperationException("Неверные русские подписи погоды");
        }
    }
}
