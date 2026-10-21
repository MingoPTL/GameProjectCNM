using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Art-directed surface-tension model, not a fluid solver.</summary>
    public sealed class ToxicLiquidVisual : MonoBehaviour
    {
        public MeshFilter water;
        public Transform innerCore, cage;
        public ParticleSystem[] flightParticles=new ParticleSystem[0];
        public ToxicSmokeWisps wisps;
        [Min(1)] public float deformationSpeed=9;
        [Range(1,12)] public float springFrequency=4.5f;
        [Range(.5f,1.5f)] public float damping=.8f;
        public float Stretch { get; private set; }
        public float VolumeScale { get; private set; }=1;
        Mesh mesh;
        MaterialPropertyBlock waterBlock;
        Vector3[] rest,vertices;
        float springVelocity,phase;
        bool flightEmission,emissionInitialized;
        float[] rates;
        void Awake()
        {
            waterBlock=new MaterialPropertyBlock();
            if(water!=null){mesh=Instantiate(water.sharedMesh);mesh.name="Dynamic acid surface";mesh.MarkDynamic();water.sharedMesh=mesh;rest=mesh.vertices;vertices=new Vector3[rest.Length];}
            rates=new float[flightParticles.Length];for(int i=0;i<rates.Length;i++)if(flightParticles[i]!=null)rates[i]=flightParticles[i].emission.rateOverTime.constant;
        }
        public void ResetCharge()
        {
            Stretch=0;springVelocity=0;SetFlightEmission(false);ApplySurface();
        }
        public void Simulate(float dt,Vector3 velocity,bool charging,float charge)
        {
            if(dt<=0)return;phase+=dt;
            float target=charging?0:Mathf.Clamp01(velocity.sqrMagnitude/(deformationSpeed*deformationSpeed));
            float remaining=Mathf.Min(dt,.25f),omega=2*Mathf.PI*springFrequency;
            while(remaining>0){float h=Mathf.Min(remaining,1f/120);springVelocity+=(omega*omega*(target-Stretch)-2*damping*omega*springVelocity)*h;Stretch=Mathf.Clamp(Stretch+springVelocity*h,0,1.05f);remaining-=h;}
            SetFlightEmission(!charging);
            float grow=charging?Mathf.Lerp(.28f,1,Mathf.SmoothStep(0,1,charge)):1;
            if(water!=null)water.transform.localScale=Vector3.one*grow;
            if(cage!=null)cage.localScale=Vector3.one*grow;
            if(innerCore!=null)innerCore.localScale=Vector3.one*(.308f*grow*(1+.025f*Mathf.Sin(phase*6)));
            if(water!=null){waterBlock.SetFloat("_CoreLight",innerCore!=null&&innerCore.gameObject.activeInHierarchy?1:0);water.GetComponent<Renderer>().SetPropertyBlock(waterBlock);}
            if(wisps!=null){wisps.stretch=Stretch;wisps.chargeScale=grow;}
            ApplySurface();
        }
        void SetFlightEmission(bool on)
        {
            if(rates==null||(emissionInitialized&&flightEmission==on))return;
            flightEmission=on;emissionInitialized=true;
            for(int i=0;i<flightParticles.Length;i++)if(flightParticles[i]!=null){var e=flightParticles[i].emission;e.rateOverTime=rates[i]*(on?1:0);}
        }
        // Integrate the surface of revolution so the elongated tail does not create extra liquid.
        public static float VolumeCorrection(float stretch)
        {
            float integral=0,lastZ=0,lastR=0;const float radius=.46f;
            for(int i=0;i<=96;i++)
            {
                float theta=i/96f*Mathf.PI,c=Mathf.Cos(theta),back=Mathf.Max(0,-c);
                float z=radius*c-1.25f*Mathf.Pow(back,1.6f)*stretch;
                float r=radius*Mathf.Sin(theta)*(1-.5f*back*stretch);
                if(i>0)integral+=Mathf.PI*(lastR*lastR+r*r)*.5f*(lastZ-z);
                lastZ=z;lastR=r;
            }
            return Mathf.Pow((4f/3*Mathf.PI*radius*radius*radius)/Mathf.Max(.0001f,integral),1f/3);
        }
        void ApplySurface()
        {
            if(mesh==null)return;VolumeScale=VolumeCorrection(Stretch);
            for(int i=0;i<rest.Length;i++)
            {
                Vector3 p=rest[i];float back=Mathf.Clamp01(-p.z/.46f);
                p.z-=1.25f*Mathf.Pow(back,1.6f)*Stretch;p.x*=1-.5f*back*Stretch;p.y*=1-.5f*back*Stretch;
                p*=VolumeScale;
                // Small elastic tip motion; the charge silhouette remains spherical.
                float ripple=Stretch*back*back*.024f;p.x+=Mathf.Sin(phase*7+back*8)*ripple;p.y+=Mathf.Cos(phase*6+back*7)*ripple;
                vertices[i]=p;
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        public void Retire(){if(wisps!=null)wisps.DetachAndFade();}
        void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
