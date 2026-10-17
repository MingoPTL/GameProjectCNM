using UnityEngine;
namespace ForestSurvival
{
    public sealed class BossFistAura : MonoBehaviour
    {
        public ParticleSystem wisps,sparks;
        public Light glow;
        float power;
        bool emitting,paused;
        AudioSource hum;
        AudioClip tone;
        void Awake()
        {
            const int rate=22050;var data=new float[rate];var noise=new System.Random(943);float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;low=Mathf.Lerp(low,(float)noise.NextDouble()*2-1,.035f);
                data[i]=(Mathf.Sin(t*Mathf.PI*2*65)*.45f+Mathf.Sin(t*Mathf.PI*2*130)*.12f+low*.6f)*(.75f+.25f*Mathf.Cos(t*Mathf.PI*4));
            }
            tone=AudioClip.Create("Wendigo fist pressure",data.Length,1,rate,false);tone.SetData(data,0);
            hum=gameObject.AddComponent<AudioSource>();hum.clip=tone;hum.loop=true;hum.playOnAwake=false;hum.spatialBlend=1;hum.minDistance=3;hum.maxDistance=20;
        }
        public void SetPower(float value,float size=1)
        {
            power=Mathf.Clamp01(value);
            bool next=power>.025f;
            if(next!=emitting)
            {
                emitting=next;
                foreach(var ps in new[]{wisps,sparks})
                    if(next)ps.Play();else ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                if(hum!=null){if(next)hum.Play();else hum.Stop();}
            }
            transform.localScale=Vector3.one*Mathf.Lerp(.25f,1,power)*size;
            if(glow!=null){glow.intensity=power*1.6f*size;glow.range=2*size;}
            var flameMain=wisps.main;flameMain.startColor=size>1?new Color(2.0f,.75f,.12f,.42f):new Color(1,.55f,.18f,.22f);
            var emission=wisps.emission;emission.rateOverTime=30*size;
            var sparksEmission=sparks.emission;sparksEmission.rateOverTime=22*size;
            if(hum!=null){hum.volume=.10f*power;hum.pitch=.65f+power*.5f;}
        }
        void Update()
        {
            bool stop=ForestRound.Active!=null && !ForestRound.Active.SimulationRunning;
            if(stop==paused)return;paused=stop;
            foreach(var ps in new[]{wisps,sparks}){if(stop)ps.Pause();else if(emitting)ps.Play();}
            if(hum!=null){if(stop)hum.Pause();else if(emitting)hum.UnPause();}
        }
        void OnDestroy(){if(tone!=null)Destroy(tone);}
    }
}
