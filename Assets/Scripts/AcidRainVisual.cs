using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>Needle-shaped liquid, sparse thorn strands and a non-additive smoke wake.</summary>
    public sealed class AcidRainVisual : MonoBehaviour
    {
        public Transform roots;
        readonly List<Mesh> ownedMeshes=new List<Mesh>();
        readonly List<ParticleSystem> particles=new List<ParticleSystem>();
        bool built,paused;
        public void Build()
        {
            if(built)return;built=true;
            var template=Resources.Load<GameObject>("ToxicBall/ToxicBall")?.GetComponent<ToxicBallController>();
            if(template==null)throw new System.InvalidOperationException("Build the existing ToxicBall assets first.");
            Mesh drop=DropMesh();ownedMeshes.Add(drop);
            var core=Surface("Needle / glowing liquid core",drop,FindMaterial(template,"Core"));
            core.localScale=new Vector3(.76f,.76f,.95f);
            Surface("Needle / wet acid membrane",drop,FindMaterial(template,"Transparent acid shell"));
            Mesh vines=RootMesh();ownedMeshes.Add(vines);
            roots=Surface("Needle / five sparse thorn vines",vines,FindMaterial(template,"Rotting Vine Cage"));
            var smoke=Particles("Grey green vapor",FindMaterial(template,"Noxious Smoke"),80,.5f,.58f,1.1f);
            smoke.transform.localPosition=Vector3.back*1.45f;
            var soot=Particles("Black green vapor strands",FindMaterial(template,"Grey vapor wake"),48,.65f,.72f,1.5f);
            soot.transform.localPosition=Vector3.back*1.9f;
            var droplets=Particles("Acid droplets / trailing upwards",FindMaterial(template,"Acid Droplets"),36,.55f,.055f,4);
            droplets.transform.localPosition=Vector3.back*.6f;
            var dm=droplets.main;dm.gravityModifier=.35f;dm.startSize3D=true;
            dm.startSizeX=new ParticleSystem.MinMaxCurve(.018f,.043f);dm.startSizeY=dm.startSizeX;dm.startSizeZ=new ParticleSystem.MinMaxCurve(.09f,.22f);
            var dr=droplets.GetComponent<ParticleSystemRenderer>();dr.renderMode=ParticleSystemRenderMode.Mesh;
            dr.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");dr.alignment=ParticleSystemRenderSpace.Velocity;
            var light=new GameObject("Acid flight glow").AddComponent<Light>();light.transform.SetParent(transform,false);
            light.color=new Color(.4f,1,.12f);light.intensity=1.5f;light.range=3.5f;light.shadows=LightShadows.None;
            foreach(var system in particles)system.Play(false);
        }
        static Material FindMaterial(ToxicBallController template,string child)
        {
            var node=template.transform.Find(child);
            if(node==null)throw new System.InvalidOperationException("ToxicBall visual is missing: "+child);
            return node.GetComponent<Renderer>().sharedMaterial;
        }
        Transform Surface(string label,Mesh mesh,Material material)
        {
            var child=new GameObject(label);child.transform.SetParent(transform,false);
            child.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=child.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return child.transform;
        }
        ParticleSystem Particles(string label,Material material,float rate,float life,float size,float speed)
        {
            var child=new GameObject(label);child.transform.SetParent(transform,false);
            var p=child.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=p.main;m.loop=true;m.duration=2;m.playOnAwake=false;m.maxParticles=100;
            m.simulationSpace=ParticleSystemSimulationSpace.World;m.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);
            m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.6f,speed);m.startSize=new ParticleSystem.MinMaxCurve(size*.7f,size);
            m.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            var emission=p.emission;emission.rateOverTime=rate;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=18;shape.radius=.13f;shape.rotation=new Vector3(0,180,0);
            var color=p.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.65f,.72f,.63f),1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.12f),new GradientAlphaKey(.55f,.5f),new GradientAlphaKey(0,1)});color.color=gradient;
            var scale=p.sizeOverLifetime;scale.enabled=true;scale.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.45f),new Keyframe(.25f,1),new Keyframe(1,1.35f)));
            var noise=p.noise;noise.enabled=true;noise.strength=.23f;noise.frequency=.65f;noise.scrollSpeed=.4f;noise.octaveCount=1;
            var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.sortMode=ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            particles.Add(p);return p;
        }
        public void Tick(float dt){if(roots!=null)roots.Rotate(0,0,100*dt,Space.Self);}
        public void SetPaused(bool value)
        {
            if(paused==value)return;paused=value;
            foreach(var p in particles)if(p!=null){if(value)p.Pause(false);else p.Play(false);}
        }
        public void StopTrail()
        {
            foreach(var p in particles)if(p!=null)
            {
                p.transform.SetParent(null,true);p.Stop(false,ParticleSystemStopBehavior.StopEmitting);
                p.gameObject.AddComponent<AcidRainTrailLifetime>();
            }
            particles.Clear();
        }
        static float RadiusAt(float t)=>.58f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.56f)*Mathf.Pow(1-t,1.5f);
        static Vector3 Spine(float t)=>new Vector3(0,0,.12f-3.1f*t);
        public static Mesh DropMesh()
        {
            const int rings=40,sides=24;
            var vertices=new Vector3[(rings+1)*(sides+1)];var uv=new Vector2[vertices.Length];var tri=new List<int>();
            for(int r=0;r<=rings;r++)for(int s=0;s<=sides;s++)
            {
                float t=r/(float)rings,a=s/(float)sides*Mathf.PI*2;int i=r*(sides+1)+s;
                vertices[i]=Spine(t)+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*RadiusAt(t);uv[i]=new Vector2(s/(float)sides,t);
                if(r<rings&&s<sides){int b=i+sides+1;tri.Add(i);tri.Add(b);tri.Add(i+1);tri.Add(i+1);tri.Add(b);tri.Add(b+1);}
            }
            return MeshOf("Acid rain / 3m liquid needle",vertices,uv,tri);
        }
        public static Mesh RootMesh()
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            const int strands=5,steps=30,sides=5;
            for(int strand=0;strand<strands;strand++)
            {
                int start=vertices.Count;
                for(int j=0;j<=steps;j++)
                {
                    float t=Mathf.Lerp(.055f,.9f,j/(float)steps);
                    float a=strand*Mathf.PI*2/strands+t*(strand%2==0?4:-3.1f)+Mathf.Sin(t*19+strand)*.13f;
                    Vector3 radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),side=new Vector3(-radial.y,radial.x,0);
                    Vector3 center=Spine(t)+radial*(RadiusAt(t)+.014f);
                    float width=Mathf.Lerp(.019f,.005f,t);
                    for(int s=0;s<sides;s++)
                    {
                        float b=s/(float)sides*Mathf.PI*2;vertices.Add(center+(radial*Mathf.Cos(b)+side*Mathf.Sin(b))*width);uv.Add(new Vector2(s/(float)sides,t*6));
                        if(j<steps){int i=start+j*sides+s,k=start+j*sides+(s+1)%sides;tri.Add(i);tri.Add(i+sides);tri.Add(k);tri.Add(k);tri.Add(i+sides);tri.Add(k+sides);}
                    }
                }
                for(int thorn=1;thorn<=4;thorn++)
                {
                    float t=thorn*.17f;float a=strand*Mathf.PI*2/strands+t*(strand%2==0?4:-3.1f)+Mathf.Sin(t*19+strand)*.13f;
                    Vector3 radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),side=new Vector3(-radial.y,radial.x,0);
                    Vector3 center=Spine(t)+radial*(RadiusAt(t)+.014f);int index=vertices.Count;
                    vertices.Add(center+radial*.095f+Vector3.back*.055f);uv.Add(Vector2.up);
                    for(int k=0;k<5;k++){float b=k/5f*Mathf.PI*2;vertices.Add(center+(side*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b))*.023f);uv.Add(new Vector2(k/5f,0));}
                    for(int k=0;k<5;k++){tri.Add(index);tri.Add(index+1+k);tri.Add(index+1+(k+1)%5);}
                }
            }
            return MeshOf("Acid rain / sparse thorn wraps",vertices.ToArray(),uv.ToArray(),tri);
        }
        static Mesh MeshOf(string label,Vector3[] vertices,Vector2[] uv,List<int> tri)
        {
            var mesh=new Mesh{name=label};mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(tri,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        void OnDestroy(){foreach(var mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);}
    }

    // Runtime-only companion for detached smoke; the scene owns no serialized references to it.
    public sealed class AcidRainTrailLifetime : MonoBehaviour
    {
        ParticleSystem system;float age;bool paused;
        void Awake()=>system=GetComponent<ParticleSystem>();
        void Update()
        {
            bool next=Time.timeScale<=0||(ForestRound.Active!=null&&!ForestRound.Active.SimulationRunning);
            if(next!=paused){paused=next;if(paused)system.Pause(false);else {system.Play(false);system.Stop(false,ParticleSystemStopBehavior.StopEmitting);}}
            if(paused)return;age+=Time.deltaTime;if(age>1)Destroy(gameObject);
        }
    }
}
