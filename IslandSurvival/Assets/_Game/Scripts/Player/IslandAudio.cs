using UnityEngine;
namespace IslandSurvival.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class IslandAudio : MonoBehaviour
    {
        private CharacterController motor;
        private AudioSource steps,wind,sea;
        private AudioClip[] clips;
        private IslandAtmosphere atmosphere;
        private float distance;
        private bool grounded;
        private void Start()
        {
            motor=GetComponent<CharacterController>();
            atmosphere=GetComponent<IslandAtmosphere>();
            steps=Source(false);wind=Source(true);sea=Source(true);
            clips=new AudioClip[6];
            for(int i=0;i<4;i++)clips[i]=Noise("Шаг",.19f,100+i,.72f,true);
            clips[4]=Noise("Ветер",6,210,.985f,false);
            clips[5]=Noise("Океан",8,310,.96f,false);
            wind.clip=clips[4];sea.clip=clips[5];wind.Play();sea.Play();
        }
        private AudioSource Source(bool loop)
        {
            var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;a.volume=0;return a;
        }
        private static AudioClip Noise(string name,float seconds,int seed,float smooth,bool impact)
        {
            const int rate=22050;int n=Mathf.RoundToInt(seconds*rate);
            var data=new float[n];var random=new System.Random(seed);float low=0;
            for(int i=0;i<n;i++)
            {
                float t=(float)i/rate;float noise=(float)(random.NextDouble()*2-1);
                low=low*smooth+noise*(1-smooth);
                float envelope=impact?Mathf.Exp(-t*24)*Mathf.Min(1,t*250):(.65f+.35f*Mathf.Sin(t*Mathf.PI*2/seconds));
                float edge=Mathf.Min(1,Mathf.Min(i,n-1-i)/220f);
                data[i]=Mathf.Clamp(low*2*envelope*edge,-1,1);
            }
            var clip=AudioClip.Create(name,n,1,rate,false);clip.SetData(data,0);return clip;
        }
        private void Update()
        {
            if(!motor||!steps)return;
            bool paused=GamePause.Paused;
            float volume=paused?0:GamePause.NormalizeVolume(PlayerPrefs.GetFloat("menu.volume",1));
            wind.volume=volume*.18f*(atmosphere?Mathf.Lerp(.35f,1.8f,atmosphere.WindIntensity):1f);
            sea.volume=volume*.32f*(1-Mathf.InverseLerp(23,65,transform.position.y));
            steps.volume=volume*.45f;
            if(paused||!motor.enabled){distance=0;grounded=false;return;}
            var velocity=motor.velocity;float speed=new Vector2(velocity.x,velocity.z).magnitude;
            if(motor.isGrounded&&speed>.3f)
            {
                distance+=speed*Time.deltaTime;
                if(distance> (speed>5?1.8f:1.55f))
                {
                    distance=0;steps.pitch=Random.Range(.9f,1.1f);steps.PlayOneShot(clips[Random.Range(0,4)]);
                }
            }
            else distance=0;
            if(motor.isGrounded&&!grounded&&speed>.3f){steps.pitch=.8f;steps.PlayOneShot(clips[0],.7f);}
            grounded=motor.isGrounded;
        }
        private void OnDestroy()
        {
            if(steps)Destroy(steps);if(wind)Destroy(wind);if(sea)Destroy(sea);
            if(clips!=null)foreach(var clip in clips)if(clip)Destroy(clip);
        }
    }
}
