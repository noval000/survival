using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // Runtime decoration only: never changes terrain, resource nodes or save identifiers.
    public sealed class IslandAtmosphere : MonoBehaviour
    {
        private Material sky, previousSky, oceanMaterial, oldOcean;
        private Renderer oceanRenderer;
        private Camera view;
        private Light sun;
        private Quaternion oldRotation;
        private Color oldAmbient,oldFogColor,oldSunColor;
        private float oldIntensity,oldDensity;
        private bool oldFog;
        private FogMode oldFogMode;
        private float clock=8f;
        private float worldHours=8f;
        private bool networkClockReady;
        private float networkClockTarget;
        private bool networkClockTargetReady;
        private const float ClockCatchupRate=1.5f;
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
        private float weather;
        private bool initialized;
        private CameraClearFlags previousClear;
        private void Start()
        {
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
            oldAmbient=RenderSettings.ambientLight;oldFog=RenderSettings.fog;oldFogColor=RenderSettings.fogColor;oldDensity=RenderSettings.fogDensity;oldFogMode=RenderSettings.fogMode;
            var ocean=GameObject.Find("Ocean");var oceanShader=Shader.Find("IslandSurvival/Ocean");
            if(ocean&&oceanShader){oceanRenderer=ocean.GetComponent<Renderer>();if(oceanRenderer){oldOcean=oceanRenderer.sharedMaterial;oceanMaterial=new Material(oceanShader);oceanRenderer.sharedMaterial=oceanMaterial;}}
            initialized=true;
        }
        private void Update()
        {
            if(!initialized)return;
            if(SandboxNetwork.RequestedMode==0)worldHours+=Time.deltaTime*24f/3600f;
            else if(SandboxNetwork.RequestedMode==1||networkClockReady)worldHours+=Time.unscaledDeltaTime*24f/3600f;
            if(SandboxNetwork.RequestedMode==2&&networkClockTargetReady)
                worldHours=CorrectClock(worldHours,networkClockTarget,Time.unscaledDeltaTime,ClockCatchupRate);
            clock=Mathf.Repeat(worldHours,24f);
            float elevation=Mathf.Sin((clock-6)*Mathf.PI/12);
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.25f,elevation));
            weather=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,.8f,Mathf.PerlinNoise(worldHours*.24f,7.2f)));
            AirTemperatureC=CalculateAirTemperature(clock,weather);
            RelativeHumidity=CalculateHumidity(weather);
            if(oceanMaterial)oceanMaterial.SetFloat("_LightLevel",day*(1-weather*.4f));
            sky.SetFloat("_Daylight",day);sky.SetFloat("_Overcast",weather);
            if(sun){sun.transform.rotation=Quaternion.Euler((clock-6)*15,135,0);sun.intensity=oldIntensity*day*(1-weather*.55f);sun.color=Color.Lerp(new Color(1,.55f,.32f),Color.white,Mathf.Clamp01(elevation*3));}
            RenderSettings.ambientLight=Color.Lerp(new Color(.07f,.09f,.16f),oldAmbient,day);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=Color.Lerp(new Color(.025f,.04f,.08f),new Color(.65f,.72f,.76f),day);
            RenderSettings.fogDensity=Mathf.Lerp(.001f,.012f,weather);
        }
        internal static float CalculateAirTemperature(float hour,float overcast)
        {
            if(float.IsNaN(hour)||float.IsInfinity(hour)||float.IsNaN(overcast)||float.IsInfinity(overcast))return 14f;
            float daylight=Mathf.Clamp01(Mathf.Sin((Mathf.Repeat(hour,24f)-6f)*Mathf.PI/12f));
            return Mathf.Clamp(14f+daylight*20f-Mathf.Clamp01(overcast)*8f,-5f,36f);
        }
        internal static float CalculateHumidity(float overcast)
        {
            if(float.IsNaN(overcast)||float.IsInfinity(overcast))return 65f;
            return Mathf.Lerp(48f,96f,Mathf.Clamp01(overcast));
        }
        private void OnDestroy()
        {
            if(oceanMaterial){if(oceanRenderer)oceanRenderer.sharedMaterial=oldOcean;Destroy(oceanMaterial);}
            if(initialized){if(sun){sun.transform.rotation=oldRotation;sun.intensity=oldIntensity;sun.color=oldSunColor;}RenderSettings.ambientLight=oldAmbient;RenderSettings.fog=oldFog;RenderSettings.fogColor=oldFogColor;RenderSettings.fogDensity=oldDensity;RenderSettings.fogMode=oldFogMode;}
            if(!sky)return;
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            if(view)view.clearFlags=previousClear;
            Destroy(sky);
        }
    }
}
