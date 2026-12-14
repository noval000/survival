using UnityEngine;
using UnityEngine.Rendering;

namespace IslandSurvival.Player
{
    // Runtime decoration only: never changes terrain, resource nodes or save identifiers.
    public sealed class IslandAtmosphere : MonoBehaviour
    {
        private Material sky, previousSky;
        private Camera view;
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
        }
        private void OnDestroy()
        {
            if(!sky)return;
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            if(view)view.clearFlags=previousClear;
            Destroy(sky);
        }
    }
}
