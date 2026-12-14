using UnityEngine;
namespace IslandSurvival.Player
{
    public sealed class RaidEffects : MonoBehaviour
    {
        private Material material;
        private AudioClip clip;
        private Light flash;
        private float born;
        public static void Play(Vector3 position,bool heavy)
        {
            var root=new GameObject("Эффект взрыва");
            root.transform.position=position;
            var fx=root.AddComponent<RaidEffects>();
            fx.born=Time.time;
            fx.flash=root.AddComponent<Light>();
            fx.flash.type=LightType.Point;fx.flash.color=new Color(1,.55f,.15f);
            fx.flash.intensity=8;fx.flash.range=7;
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(shader)
            {
                fx.material=new Material(shader);
                fx.Burst("Пыль",heavy?65:35,new Color(.48f,.42f,.35f,.85f),1.6f,.5f,2.4f);
                fx.Burst("Дым",heavy?35:20,new Color(.25f,.26f,.27f,.75f),2.5f,.8f,1.1f);
                fx.Burst("Искры",heavy?30:16,new Color(1,.55f,.12f),.45f,.07f,5f);
            }
            fx.PlaySound();
            Destroy(root,4f);
        }
        private void Burst(string label,int count,Color color,float life,float size,float speed)
        {
            var child=new GameObject(label);child.transform.SetParent(transform,false);
            var ps=child.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.duration=.1f;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.4f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.5f,size);
            main.startColor=color;main.maxParticles=count;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=ps.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.15f;
            var renderer=child.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;
            ps.Play();
        }
        private void PlaySound()
        {
            const int rate=22050;var samples=new float[rate];
            var random=new System.Random(812);float low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;float noise=(float)(random.NextDouble()*2-1);
                low=low*.91f+noise*.09f;
                samples[i]=Mathf.Clamp((low*2f+noise*.22f)*Mathf.Exp(-t*6f),-1,1);
            }
            clip=AudioClip.Create("Игровой взрыв",samples.Length,1,rate,false);clip.SetData(samples,0);
            var audio=gameObject.AddComponent<AudioSource>();audio.clip=clip;audio.spatialBlend=1;audio.minDistance=2;audio.maxDistance=60;audio.volume=.65f;audio.Play();
        }
        private void Update(){if(flash)flash.intensity=8*Mathf.Clamp01(1-(Time.time-born)/.18f);}
        private void OnDestroy(){if(material)Destroy(material);if(clip)Destroy(clip);}
    }
}
