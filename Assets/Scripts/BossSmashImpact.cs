using UnityEngine;

namespace ForestSurvival
{
    // A post-contact shock front, never a pre-attack telegraph.
    public sealed class BossSmashImpact : MonoBehaviour
    {
        public ParticleSystem dust, debris, embers;
        public Material ringMaterial;
        public Light flash;
        public float radius = 3.8f;
        public float Age { get; private set; }
        Mesh ring;
        MeshRenderer ringRenderer;
        AudioSource sound;
        AudioClip rumble;
        bool paused;
        const int Segments = 96;
        readonly Vector3[] vertices = new Vector3[(Segments+1)*3];
        readonly Color[] colors = new Color[(Segments+1)*3];
        public static BossSmashImpact Spawn(Vector3 position, float radius, Transform parent)
        {
            var prefab = Resources.Load<BossSmashImpact>("BossSmash/GroundImpact");
            if (prefab == null) { Debug.LogError("Missing Resources/BossSmash/GroundImpact prefab. Run the Wendigo asset builder."); return null; }
            var effect = Instantiate(prefab, position, Quaternion.identity, parent);
            effect.radius = radius;
            BossGroundCrack.Spawn(position,radius,effect.ringMaterial,parent);
            return effect;
        }
        void Start()
        {
            var wave = new GameObject("Expanding impact shock front");wave.transform.SetParent(transform,false);
            ring = new Mesh { name = "Terrain conforming shock front" }; ring.MarkDynamic();
            wave.AddComponent<MeshFilter>().sharedMesh = ring;
            ringRenderer = wave.AddComponent<MeshRenderer>();ringRenderer.sharedMaterial = ringMaterial;
            ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;ringRenderer.receiveShadows = false;
            var triangles = new int[Segments*12];
            for(int i=0;i<Segments;i++)for(int j=0;j<2;j++)
            { int n=(i*2+j)*6,a=i*3+j,b=a+3;triangles[n]=a;triangles[n+1]=b;triangles[n+2]=a+1;triangles[n+3]=a+1;triangles[n+4]=b;triangles[n+5]=b+1; }
            ring.vertices=vertices;ring.triangles=triangles;
            dust.Play();debris.Play();embers.Play();EmitDust();
            sound=gameObject.AddComponent<AudioSource>();sound.spatialBlend=1;sound.minDistance=5;sound.maxDistance=35;sound.volume=.8f;
            rumble=MakeRumble();sound.clip=rumble;sound.Play();
            DrawRing();
        }
        void EmitDust()
        {
            for(int i=0;i<110;i++)
            {
                float angle=i*Mathf.PI*2/110;
                Vector3 direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var particle=new ParticleSystem.EmitParams();
                particle.position=transform.position+direction*Random.Range(.15f,.5f)+Vector3.up*.08f;
                particle.velocity=direction*Random.Range(3.2f,6.8f)+Vector3.up*Random.Range(.3f,1.4f);
                dust.Emit(particle,1);
            }
            for(int i=0;i<56;i++)
            {
                Vector2 horizontal=Random.insideUnitCircle;
                var particle=new ParticleSystem.EmitParams();particle.position=transform.position+new Vector3(horizontal.x*.3f,.13f,horizontal.y*.3f);
                particle.velocity=new Vector3(horizontal.x*6,Random.Range(4,8),horizontal.y*6);debris.Emit(particle,1);
            }
            embers.Emit(64);
        }
        void Update()
        {
            bool stop=ForestRound.Active!=null && !ForestRound.Active.SimulationRunning;
            if(stop!=paused)
            {
                paused=stop;
                foreach(var p in new[]{dust,debris,embers}) { if(stop)p.Pause();else p.Play(); }
                if(sound!=null){if(stop)sound.Pause();else sound.UnPause();}
            }
            if(stop)return;
            Age+=Time.deltaTime;
            if(ringRenderer!=null)ringRenderer.enabled=Age<.68f;
            if(Age<.68f)DrawRing();
            if(flash!=null)flash.intensity=10*Mathf.Pow(Mathf.Clamp01(1-Age/.3f),2);
            if(Age>=2.8f)Destroy(gameObject);
        }
        void DrawRing()
        {
            if(ring==null)return;
            float progress=Mathf.Clamp01(Age/.68f);
            float distance=Mathf.Lerp(.22f,radius*1.18f,1-Mathf.Pow(1-progress,2));
            float alpha=Mathf.Pow(1-progress,1.5f);
            for(int i=0;i<=Segments;i++)
            {
                float angle=i*Mathf.PI*2/Segments;
                float noise=1+Mathf.Sin(angle*11+progress*9)*.025f;
                Vector3 direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                for(int j=0;j<3;j++)
                {
                    int index=i*3+j;
                    Vector3 v=direction*(distance*noise+(j-1)*.36f);
                    Vector3 world=transform.position+v;
                    v.y=ForestRound.Active!=null?ForestRound.Active.Landscape.Height(world.x,world.z)-transform.position.y+.045f:.045f;
                    vertices[index]=v;colors[index]=new Color(2.8f,1.05f,.26f,j==1?alpha:0);
                }
            }
            ring.vertices=vertices;ring.colors=colors;ring.RecalculateBounds();
        }
        static AudioClip MakeRumble()
        {
            const int rate=22050;var data=new float[rate];var random=new System.Random(842);float phase=0,low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;float noise=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,noise,.08f);
                phase+=Mathf.PI*2*Mathf.Lerp(95,28,t)/rate;
                data[i]=(Mathf.Sin(phase)*.6f+low*.7f)*Mathf.Exp(-t*6)+noise*.25f*Mathf.Exp(-t*55);
            }
            var clip=AudioClip.Create("Wendigo ground thunder",data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        void OnDestroy(){if(ring!=null)Destroy(ring);if(rumble!=null)Destroy(rumble);}
    }
}
