using UnityEngine;
using System.Collections.Generic;
namespace OxygenZero
{
    public sealed class Soundscape
    {
        readonly AudioSource music,fx,alerts;
        readonly Dictionary<string,AudioClip> clips=new();
        const int Rate=22050;
        public Soundscape(GameObject root,bool world)
        {
            music=root.AddComponent<AudioSource>();fx=root.AddComponent<AudioSource>();alerts=root.AddComponent<AudioSource>();
            AudioClip Make(string name,float length,System.Func<float,float> sample)
            {
                int n=(int)(length*Rate);float[] data=new float[n];
                for(int i=0;i<n;i++)data[i]=sample(i/(float)Rate);
                var clip=AudioClip.Create(name,n,1,Rate,false);clip.SetData(data,0);clips.Add(name,clip);return clip;
            }
            float Wave(float t,float f)=>Mathf.Sin(t*2*Mathf.PI*f);
            float Bell(float t,float f)=>t<0?0:Mathf.Min(1,t*120)*Mathf.Exp(-t*8)*(.35f*Wave(t,f)+.08f*Wave(t,2*f));
            Make("shot",.16f,t=>.19f*Mathf.Exp(-t*27)*Wave(t,840-2200*t));
            Make("hit",.3f,t=>Mathf.Exp(-t*18)*(.42f*Wave(t,122-64*t)+.18f*Wave(t,83)));
            Make("blast",.5f,t=>Mathf.Exp(-t*9)*(.39f*Wave(t,72-46*t)+.48f*(Mathf.PerlinNoise(t*870,5)-.5f)));
            Make("dash",.34f,t=>.16f*Wave(t,115+520*t)*Mathf.Sin(t*9.24f));
            Make("pick",.33f,t=>Bell(t,880)*.45f+Bell(t-.065f,1320)*.5f);
            for(int i=0;i<4;i++){float pitch=new[]{294,370,440,587}[i];Make("tone"+i,.54f,t=>Bell(t*.68f,pitch/.68f));}
            Make("tap",.15f,t=>Bell(t,660)*.38f);
            Make("ok",1.3f,t=>Bell(t,440)+Bell(t-.12f,660)+Bell(t-.26f,880));
            Make("bad",.55f,t=>Bell(t,195)+Bell(t-.14f,146));
            Make("low",1.25f,t=>Bell(t,690)+Bell(t-.44f,690));
            Make("critical",1.4f,t=>Bell(t,950)+Bell(t-.18f,950)+Bell(t-.36f,950)+Bell(t-.76f,610));
            Make("air",1.5f,t=>Mathf.PerlinNoise(t*9000,1)*.16f*Mathf.Sin(3.14159f*t/1.5f)+Bell(t-.78f,1318));
            Make("step",.17f,t=>Mathf.Exp(-t*33)*(.18f*Wave(t,86)+.21f*(Mathf.PerlinNoise(t*4600,8)-.5f)));
            Make("launch",4,t=>Mathf.Sin(.7854f*t)*(.32f*Wave(t,45+5*t)+.7f*(Mathf.PerlinNoise(t*380,1)-.5f)));
            float[] notes={220,329.63f,440,493.88f,392,329.63f,246.94f,293.66f};
            music.clip=Make("Baliza",16,t=>{
                float hum=.055f*Wave(t,55)+.029f*Wave(t,82.5f)+.02f*Wave(t,110);
                float chime=Bell((t%2)*.24f,notes[(int)(t/2)]/.24f)*.16f;
                return (hum+chime)*Mathf.Clamp01(Mathf.Min(t,16-t)*1.6f);
            });
            music.loop=true;music.volume=world?.44f:.87f;music.Play();
        }
        public void Volumes(int master,int warning) { AudioListener.volume=master/10f;alerts.volume=warning/10f; }
        public void Play(string key,bool alarm=false) => (alarm?alerts:fx).PlayOneShot(clips[key]);
        public void Dispose(){foreach(var clip in clips.Values) Object.Destroy(clip);}
    }
}
