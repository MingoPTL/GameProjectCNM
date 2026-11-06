using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>Modular B-17 environment. Local floor is y=0; decor has no collision.
    /// The underground cell is separated from forest terrain by an airlock transition.</summary>
    public sealed class BiologicalLaboratory : MonoBehaviour
    {
        readonly List<Object> owned = new List<Object>();
        Material steel, dark, enamel, amber, cyan, red, glass, fluid, paper, rubber;
        public Vector3 Entry => transform.TransformPoint(new Vector3(0,.12f,-10));
        public Vector3 Console => transform.TransformPoint(new Vector3(0,0,8));
        public Vector3 Exit => transform.TransformPoint(new Vector3(0,0,-11));
        public int Workstations { get; private set; }
        public int Chambers { get; private set; }
        Transform isolationDoor;
        Transform emma;
        public Vector3 EmmaPosition => emma.position;
        public void ReleaseIsolation()
        {
            isolationDoor.localPosition+=Vector3.right*2.8f;
            emma.gameObject.SetActive(true);
        }
        public void Build()
        {
            steel=Mat("Worn steel",new Color(.48f,.53f,.51f),.65f,.34f);
            steel.mainTexture=Resources.Load<Texture2D>("BiologicalLab/MetalColor");
            var normal=Resources.Load<Texture2D>("BiologicalLab/MetalNormal");
            if(normal!=null){steel.SetTexture("_BumpMap",normal);steel.EnableKeyword("_NORMALMAP");}
            dark=Mat("Graphite frames",new Color(.075f,.10f,.11f),.65f,.3f);
            enamel=Mat("Aged surgical enamel",new Color(.42f,.5f,.46f),.35f,.4f);
            rubber=Mat("Black cable rubber",new Color(.025f,.035f,.033f),0,.18f);
            amber=Mat("Safety ochre",new Color(.85f,.5f,.06f),.2f,.28f);
            cyan=Mat("Cold utility lights",new Color(.3f,.85f,.8f),.1f,.55f,2.2f);
            red=Mat("Emergency lens",new Color(.85f,.055f,.018f),.2f,.5f,2);
            paper=Mat("Documents",new Color(.63f,.64f,.52f),0,.1f);
            glass=Mat("Reinforced glass",new Color(.25f,.65f,.52f,.13f),.1f,.9f);Transparent(glass);
            fluid=Mat("Culture medium",new Color(.12f,.5f,.14f,.33f),0,.65f,.8f);Transparent(fluid);
            fluid.shader=Shader.Find("Bloodwood/B17 Culture");fluid.color=new Color(.12f,.5f,.14f,.33f);
            BuildShell();BuildContainment(new Vector3(0,0,1),1.45f,4.8f);
            foreach(int side in new[]{-1,1})
            {
                for(int bay=0;bay<3;bay++)Bench(new Vector3(side*5.4f,0,-5+bay*4.4f),side<0?-90:90);
                BuildContainment(new Vector3(side*4.9f,0,8),.65f,2.8f);
                Rack(new Vector3(side*6.1f,0,5.4f),side<0?-90:90);
                Crate(new Vector3(side*5.4f,.4f,-9),new Vector3(1.4f,.8f,.9f));
                PressureTank(new Vector3(side*6.2f,0,-7.8f));
            }
            Door(new Vector3(0,0,10.8f),"B-17 / INNER CONTAINMENT",0);
            // Keep the authored door transform directly; its name contains a slash.
            isolationDoor=transform.GetChild(transform.childCount-1);
            emma=new GameObject("Dr. Emma Bale").transform;
            emma.SetParent(transform,false);emma.localPosition=new Vector3(1.35f,0,10.35f);
            var coat=Mat("Isolation gown",new Color(.7f,.79f,.74f),0,.24f);
            var skin=Mat("Skin",new Color(.66f,.43f,.31f),0,.28f);
            Shape("Lab coat",PrimitiveType.Capsule,emma,Vector3.up*1.02f,new Vector3(.44f,.39f,.3f),coat);
            Shape("Head",PrimitiveType.Sphere,emma,Vector3.up*1.6f,new Vector3(.26f,.31f,.25f),skin);
            Shape("Hair cap",PrimitiveType.Sphere,emma,new Vector3(0,1.7f,.035f),new Vector3(.275f,.2f,.27f),dark);
            foreach(int side in new[]{-1,1}){
                Shape("Boot and trouser",PrimitiveType.Capsule,emma,new Vector3(side*.11f,.39f,0),new Vector3(.16f,.39f,.16f),dark);
                Shape("Sleeve",PrimitiveType.Capsule,emma,new Vector3(side*.25f,1.05f,0),new Vector3(.14f,.24f,.15f),coat);
            }
            emma.gameObject.SetActive(false);
            Door(new Vector3(0,0,-11.8f),"AIRLOCK / SURFACE",180);
            Box("Control pedestal",new Vector3(0,.65f,8.5f),new Vector3(1.8f,1.3f,.65f),dark,true);
            Monitor(transform,new Vector3(0,1.5f,8.35f),0,"B-17   EMERGENCY\nCONTAINMENT: OFFLINE\nEMMA BALE / CHANNEL 04");
            Sign(transform,new Vector3(0,3.85f,10.53f),0,"BLACKTHORN  /  B-17",.18f,Color.white);
            Sign(transform,new Vector3(-3,2.6f,10.5f),0,"BIOHAZARD\nRESTRICTED AREA",.13f,new Color(1,.68f,.17f));
            Sign(transform,new Vector3(3,2.6f,10.5f),0,"CONTAINMENT LOSS\nDO NOT BREAK SEAL",.1f,new Color(1,.35f,.2f));
            for(int i=0;i<4;i++)Cable(new Vector3(-1.3f+i*.12f,.065f,1),new Vector3(-3+i*.1f,.065f,5),new Vector3(-5,.065f,7+i*.13f),.035f);
            Mist(new Vector3(5,4.3f,6),new Color(.65f,.75f,.68f,.12f),false);
            Mist(new Vector3(-5,4.3f,-3),new Color(.65f,.75f,.68f,.09f),false);
            BuildHum();
            BatchOpaque();
        }
        Material Mat(string n,Color c,float metal,float smooth,float emission=0)
        {
            var m=new Material(Shader.Find(c.a<.99f?"Standard":"Bloodwood/B17 Surface")){name=n,color=c,enableInstancing=true};
            m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",smooth);
            if(m.HasProperty("_LabOrigin"))m.SetVector("_LabOrigin",transform.position);
            if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emission);}
            owned.Add(m);return m;
        }
        static void Transparent(Material m)
        {
            m.SetFloat("_Mode",3);m.SetInt("_SrcBlend",(int)BlendMode.One);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite",0);m.EnableKeyword("_ALPHAPREMULTIPLY_ON");m.renderQueue=3000;
        }
        GameObject Shape(string n,PrimitiveType type,Transform p,Vector3 at,Vector3 size,Material m,bool solid=false)
        {
            var g=GameObject.CreatePrimitive(type);g.name=n;g.transform.SetParent(p,false);g.transform.localPosition=at;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=m;
            if(!solid){var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);}
            return g;
        }
        GameObject Box(string n,Vector3 at,Vector3 size,Material m,bool solid=false)=>Shape(n,PrimitiveType.Cube,transform,at,size,m,solid);
        GameObject Part(string n,Transform p,Vector3 at,Vector3 size,Material m)=>Shape(n,PrimitiveType.Cube,p,at,size,m);
        GameObject Cylinder(string n,Transform p,Vector3 at,float radius,float height,Material m,bool solid=false)=>Shape(n,PrimitiveType.Cylinder,p,at,new Vector3(radius*2,height/2,radius*2),m,solid);
        void Pipe(Transform p,Vector3 a,Vector3 b,float radius,Material m)
        {
            var g=Cylinder("Pipe / conduit",p,(a+b)*.5f,radius,Vector3.Distance(a,b),m);
            g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        void BuildShell()
        {
            Box("Foundation",new Vector3(0,-.25f,0),new Vector3(14,.5f,24),dark,true);
            for(int x=-3;x<=3;x++)for(int z=-5;z<=5;z++)
            {Box("Steel floor panel",new Vector3(x*1.96f,.008f,z*2.12f),new Vector3(1.93f,.025f,2.09f),steel);}
            foreach(int side in new[]{-1,1})
            {
                Box("Bunker side wall",new Vector3(side*7,2.9f,0),new Vector3(.4f,5.8f,24),dark,true);
                for(int z=-10;z<=10;z+=2)
                {
                    Box("Riveted modular lining",new Vector3(side*6.77f,2.6f,z),new Vector3(.08f,4.9f,1.94f),steel);
                    Box("Vertical I beam",new Vector3(side*6.63f,2.8f,z-1),new Vector3(.2f,5.6f,.12f),dark);
                    foreach(float h in new[]{.35f,2.4f,4.8f})
                        Shape("Fastener",PrimitiveType.Sphere,transform,new Vector3(side*6.68f,h,z-.8f),Vector3.one*.065f,dark);
                    if(z%4==0)
                    {
                        Box("Ventilation grille frame",new Vector3(side*6.52f,3.8f,z),new Vector3(.15f,.85f,1.25f),dark);
                        for(int slat=0;slat<9;slat++)Box("Vent louvre",new Vector3(side*6.42f,3.45f+slat*.085f,z),new Vector3(.06f,.032f,1.12f),steel);
                    }
                }
                Pipe(transform,new Vector3(side*5.6f,5.15f,-11),new Vector3(side*5.6f,5.15f,11),.23f,steel);
                Pipe(transform,new Vector3(side*4.85f,5.4f,-11),new Vector3(side*4.85f,5.4f,11),.12f,dark);
                for(int z=-8;z<=8;z+=4)
                {
                    Box("Ceiling strip housing",new Vector3(side*3.9f,4.9f,z),new Vector3(.32f,.14f,2.7f),dark);
                    Box("Fluorescent strip",new Vector3(side*3.9f,4.80f,z),new Vector3(.17f,.07f,2.5f),cyan);
                    Lamp(new Vector3(side*3.8f,4.45f,z),new Color(.48f,.83f,.8f),1.35f,8,false);
                    for(int ring=0;ring<2;ring++)
                    {var collar=Cylinder("Pipe coupling",transform,new Vector3(side*5.6f,5.15f,z+ring*.18f),.27f,.07f,dark);collar.transform.localRotation=Quaternion.Euler(90,0,0);}
                }
            }
            foreach(int side in new[]{-1,1})Box("End bulkhead",new Vector3(0,2.9f,side*12),new Vector3(14,5.8f,.4f),steel,true);
            Box("Ceiling",new Vector3(0,5.8f,0),new Vector3(14,.25f,24),dark,true);
            for(int z=-10;z<=10;z+=4)Box("Overhead structural beam",new Vector3(0,5.55f,z),new Vector3(14,.35f,.22f),steel);
            for(int x=-1;x<=1;x++)Pipe(transform,new Vector3(x*.45f,5.35f,-11),new Vector3(x*.45f,5.35f,11),.065f,rubber);
            for(int z=-10;z<=10;z+=2)
                foreach(int side in new[]{-1,1})Box("Aisle safety stripe",new Vector3(side*3.5f,.03f,z),new Vector3(.06f,.015f,1.7f),amber);
            Lamp(new Vector3(0,3.6f,9.9f),new Color(1,.11f,.035f),2.6f,9,true);
        }
        void BuildContainment(Vector3 at,float radius,float height)
        {
            Chambers++;var root=new GameObject("Biological containment chamber").transform;root.SetParent(transform,false);root.localPosition=at;
            Cylinder("Footing",root,new Vector3(0,.18f,0),radius*1.15f,.36f,dark,true);
            Cylinder("Culture fluid",root,new Vector3(0,height*.43f,0),radius*.86f,height*.66f,fluid);
            Cylinder("Glass envelope",root,new Vector3(0,height*.5f,0),radius,height*.78f,glass);
            var barrier=root.gameObject.AddComponent<CapsuleCollider>();barrier.radius=radius;barrier.height=height;barrier.center=Vector3.up*height*.5f;
            foreach(float y in new[]{.38f,.55f,height-.5f,height-.3f})Cylinder("Machined pressure ring",root,new Vector3(0,y,0),radius*1.08f,.16f,steel);
            Cylinder("Lid",root,new Vector3(0,height-.12f,0),radius*1.13f,.24f,dark);
            for(int j=0;j<6;j++)
            {
                float angle=j*Mathf.PI/3;Vector3 rim=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*radius;
                Pipe(root,rim+Vector3.up*.5f,rim+Vector3.up*(height-.5f),.07f,steel);
                Vector3 previous=new Vector3(0,.5f,0);
                for(int segment=1;segment<=16;segment++)
                {
                    float t=segment/16f;Vector3 next=new Vector3(Mathf.Sin(angle+t*4)*radius*.4f*t,.5f+t*(height-1),Mathf.Cos(angle+t*5)*radius*.4f*t);
                    Pipe(root,previous,next,Mathf.Lerp(.09f,.018f,t),dark);previous=next;
                }
            }
            Cylinder("Illuminated fluid surface",root,new Vector3(0,height*.76f,0),radius*.84f,.025f,fluid);
            Lamp(at+Vector3.up*(height*.5f),new Color(.3f,1,.23f),1.5f,radius*4,false);
            Part("Warning plaque",root,new Vector3(0,height*.35f,-radius-.055f),new Vector3(radius*.7f,.5f,.035f),amber);
            Sign(root,new Vector3(0,height*.35f,-radius-.08f),0,"BIOHAZARD\nB-17 / LIVE CULTURE",.045f,Color.black);
            Mist(at+Vector3.up*.55f,new Color(.53f,1,.35f,.65f),true,radius*.75f,height*.65f);
        }
        void Bench(Vector3 at,float yaw)
        {
            Workstations++;var p=new GameObject("Research workstation").transform;p.SetParent(transform,false);p.localPosition=at;p.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(float x in new[]{-1.15f,1.15f})Shape("Bench pedestal",PrimitiveType.Cube,p,new Vector3(x,.5f,0),new Vector3(.7f,1,1.15f),enamel,true);
            Part("Stainless worktop",p,new Vector3(0,1.04f,0),new Vector3(3.2f,.1f,1.3f),steel);
            for(int i=0;i<3;i++)
            {Part("Drawer front",p,new Vector3(-.9f,.22f+i*.26f,-.59f),new Vector3(.9f,.22f,.04f),dark);Part("Handle",p,new Vector3(-.9f,.24f+i*.26f,-.63f),new Vector3(.4f,.035f,.04f),steel);}
            Microscope(p,new Vector3(-.8f,1.1f,0));Monitor(p,new Vector3(.65f,1.55f,.25f),0,"B-17 / CULTURE ANALYSIS\nRNA  [||||||||  ]  82%\nSPECIMEN: UNSTABLE");
            Part("Keyboard",p,new Vector3(.65f,1.12f,-.3f),new Vector3(.75f,.04f,.25f),dark);
            for(int i=0;i<12;i++)Part("Key",p,new Vector3(.35f+i%6*.1f,1.15f,-.36f+i/6*.1f),new Vector3(.07f,.018f,.06f),enamel);
            for(int i=0;i<4;i++)
            {Cylinder("Reagent vial",p,new Vector3(-.1f+i*.16f,1.22f,.35f),.045f,.25f,glass);Cylinder("Reagent cap",p,new Vector3(-.1f+i*.16f,1.36f,.35f),.05f,.03f,amber);}
            var page=Part("Scattered report",p,new Vector3(-.15f,1.106f,-.32f),new Vector3(.35f,.008f,.42f),paper);page.transform.localRotation=Quaternion.Euler(0,17,0);
            for(int i=0;i<5;i++)Part("Printed report lines",p,new Vector3(-.16f,1.115f,-.45f+i*.05f),new Vector3(.23f,.005f,.009f),dark);
            Cylinder("Stool column",p,new Vector3(.2f,.37f,-1.25f),.06f,.6f,steel);
            Cylinder("Stool cushion",p,new Vector3(.2f,.7f,-1.25f),.36f,.12f,rubber);
            for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;Pipe(p,new Vector3(.2f,.12f,-1.25f),new Vector3(.2f+Mathf.Sin(a)*.4f,.08f,-1.25f+Mathf.Cos(a)*.4f),.025f,steel);}
        }
        void Microscope(Transform p,Vector3 at)
        {
            var r=new GameObject("Compound microscope").transform;r.SetParent(p,false);r.localPosition=at;
            Part("Weighted foot",r,new Vector3(0,.04f,0),new Vector3(.42f,.08f,.42f),dark);
            Pipe(r,new Vector3(0,.1f,.12f),new Vector3(0,.6f,.05f),.065f,enamel);
            Part("Specimen stage",r,new Vector3(0,.3f,-.05f),new Vector3(.35f,.035f,.3f),dark);
            Pipe(r,new Vector3(0,.5f,-.05f),new Vector3(0,.78f,-.18f),.06f,steel);
            Pipe(r,new Vector3(0,.75f,-.16f),new Vector3(0,.82f,-.23f),.045f,rubber);
            Shape("Focus knob",PrimitiveType.Sphere,r,new Vector3(.11f,.4f,.06f),Vector3.one*.12f,dark);
        }
        void Monitor(Transform p,Vector3 at,float yaw,string text)
        {
            var r=new GameObject("Rugged terminal").transform;r.SetParent(p,false);r.localPosition=at;r.localRotation=Quaternion.Euler(0,yaw,0);
            Part("CRT enclosure",r,Vector3.zero,new Vector3(1,.7f,.32f),dark);
            Part("Display",r,new Vector3(0,0,-.17f),new Vector3(.85f,.54f,.02f),cyan);
            Sign(r,new Vector3(0,0,-.19f),0,text,.033f,new Color(.015f,.12f,.09f));
        }
        void Rack(Vector3 at,float yaw)
        {
            var p=new GameObject("Archive rack").transform;p.SetParent(transform,false);p.localPosition=at;p.localRotation=Quaternion.Euler(0,yaw,0);
            for(int s=-1;s<=1;s+=2)Part("Rack upright",p,new Vector3(s*.8f,1.4f,0),new Vector3(.07f,2.8f,.65f),dark);
            for(int j=0;j<4;j++){Part("Shelf",p,new Vector3(0,.3f+j*.65f,0),new Vector3(1.7f,.05f,.7f),steel);for(int i=0;i<6;i++)Part("Archive binder",p,new Vector3(-.65f+i*.23f,.55f+j*.65f,0),new Vector3(.16f,.45f,.35f),i%2==0?enamel:dark);}
        }
        void Crate(Vector3 p,Vector3 size)
        {
            Box("Military cargo",p,size,enamel,true);
            foreach(float x in new[]{-.35f,.35f})Box("Cargo strap",p+new Vector3(x*size.x,0,0),new Vector3(.06f,size.y+.025f,size.z+.025f),dark);
        }
        void PressureTank(Vector3 p)
        {
            Cylinder("Pressure cylinder",transform,p+Vector3.up*.85f,.23f,1.7f,red,true);
            Cylinder("Valve stem",transform,p+Vector3.up*1.8f,.055f,.18f,steel);
            Pipe(transform,p+new Vector3(-.16f,1.9f,0),p+new Vector3(.16f,1.9f,0),.035f,dark);
        }
        void Door(Vector3 p,string text,float yaw)
        {
            var r=new GameObject(text).transform;r.SetParent(transform,false);r.localPosition=p;r.localRotation=Quaternion.Euler(0,yaw,0);
            Part("Pressure door frame",r,new Vector3(0,1.7f,0),new Vector3(3.1f,3.5f,.24f),dark);
            Part("Armoured door",r,new Vector3(0,1.65f,-.15f),new Vector3(2.6f,3.15f,.12f),enamel);
            var port=Cylinder("Circular inspection port",r,new Vector3(0,2,-.25f),.37f,.1f,dark);port.transform.localRotation=Quaternion.Euler(90,0,0);
            for(int s=-1;s<=1;s+=2)Part("Hazard jamb",r,new Vector3(s*1.37f,1.6f,-.15f),new Vector3(.08f,3,.04f),amber);
            Part("Emergency beacon",r,new Vector3(0,3.65f,0),new Vector3(.65f,.16f,.15f),red);
            Sign(r,new Vector3(0,2.8f,-.25f),0,text,.065f,Color.white);
        }
        public static void Sign(Transform p,Vector3 at,float yaw,string text,float size,Color color)
        {
            var g=new GameObject(text);g.transform.SetParent(p,false);g.transform.localPosition=at;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var t=g.AddComponent<TextMesh>();t.text=text;t.fontSize=64;t.characterSize=size*.3f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;
            var renderer=g.GetComponent<MeshRenderer>();
            var lab=p.GetComponentInParent<BiologicalLaboratory>();
            var material=new Material(Shader.Find("Bloodwood/B17 World Label"));material.mainTexture=t.font.material.mainTexture;
            renderer.sharedMaterial=material;if(lab!=null)lab.owned.Add(material);else g.AddComponent<B17LabelMaterial>().material=material;
        }
        void Lamp(Vector3 p,Color c,float intensity,float range,bool shadow)
        {
            var l=new GameObject("Utility light").AddComponent<Light>();l.transform.SetParent(transform,false);l.transform.localPosition=p;l.color=c;l.intensity=intensity;l.range=range;l.type=LightType.Point;l.renderMode=LightRenderMode.ForcePixel;l.shadows=shadow?LightShadows.Soft:LightShadows.None;
        }
        void Cable(Vector3 a,Vector3 b,Vector3 c,float width)
        {
            var line=new GameObject("Floor cable").AddComponent<LineRenderer>();line.transform.SetParent(transform,false);line.useWorldSpace=false;line.sharedMaterial=rubber;line.widthMultiplier=width;line.positionCount=25;line.numCapVertices=3;
            for(int i=0;i<25;i++){float t=i/24f;line.SetPosition(i,(1-t)*(1-t)*a+2*(1-t)*t*b+t*t*c);}
        }
        void Mist(Vector3 p,Color color,bool bubbles,float radius=.3f,float height=2)
        {
            var go=new GameObject(bubbles?"Suspended culture bubbles":"Vent condensation");go.transform.SetParent(transform,false);go.transform.localPosition=p;
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.startLifetime=bubbles?height/.45f:3;main.startSpeed=0;main.startSize=bubbles?.025f:.5f;main.startColor=color;main.maxParticles=180;main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=ps.emission;emission.rateOverTime=bubbles?22:5;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius;
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.y=bubbles?.45f:-.18f;velocity.x=bubbles?0:.16f;
            var fade=ps.colorOverLifetime;fade.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});fade.color=grad;
            var m=new Material(Shader.Find("Bloodwood/B17 World Label"));m.renderQueue=3000;
            var tex=new Texture2D(32,32);var pixels=new Color[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/16;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2));}tex.SetPixels(pixels);tex.Apply();m.mainTexture=tex;owned.Add(tex);owned.Add(m);ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;ps.Play();
        }
        void BuildHum()
        {
            const int rate=22050;var data=new float[rate*4];for(int i=0;i<data.Length;i++){float t=i/(float)rate;data[i]=.035f*(Mathf.Sin(t*50*2*Mathf.PI)+.25f*Mathf.Sin(t*100*2*Mathf.PI));}
            var clip=AudioClip.Create("B17 transformer hum",data.Length,1,rate,false);clip.SetData(data,0);owned.Add(clip);
            var source=gameObject.AddComponent<AudioSource>();source.clip=clip;source.loop=true;source.spatialBlend=1;source.minDistance=4;source.maxDistance=22;source.volume=.3f;source.Play();
        }
        void BatchOpaque()
        {
            // Keep colliders/transforms for gameplay; batch only immutable opaque renderers.
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var f in GetComponentsInChildren<MeshFilter>())
            {
                if(f.transform.IsChildOf(isolationDoor))continue;
                var r=f.GetComponent<MeshRenderer>();if(r==null||r.sharedMaterial==null||r.sharedMaterial.renderQueue>=3000)continue;
                var m=r.sharedMaterial;if(!groups.TryGetValue(m,out var list)){list=new List<CombineInstance>();groups.Add(m,list);}
                list.Add(new CombineInstance{mesh=f.sharedMesh,transform=transform.worldToLocalMatrix*f.transform.localToWorldMatrix});r.enabled=false;
            }
            foreach(var pair in groups)
            {
                var mesh=new Mesh{name="B17 batched "+pair.Key.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);owned.Add(mesh);
                var g=new GameObject(mesh.name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
        void OnDestroy(){foreach(var o in owned)if(o!=null)Destroy(o);}
    }
    public sealed class B17LabelMaterial:MonoBehaviour
    {
        public Material material;
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
