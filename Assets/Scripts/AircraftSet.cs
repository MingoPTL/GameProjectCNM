using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Original procedural transport set. The flight cabin and salvage shelter share its visual language.</summary>
    public sealed partial class AircraftSet : MonoBehaviour
    {
        internal const float CargoDeckTop = .10f;
        readonly List<Object> owned = new List<Object>();
        readonly List<Transform> troops = new List<Transform>();
        readonly List<Quaternion> troopRest = new List<Quaternion>();
        public readonly List<Light> CabinLights = new List<Light>();
        Material alloy, ribs, dark, canvas, warning, red, bark, vine;
        public bool IsWreck { get; private set; }
        public int WindowCount {get;private set;}

        Material Mat(string name, Color color, float metal = 0, float emission = 0)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = color };
            m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", .28f);
            if(metal>0)
            {
                var texture=new Texture2D(128,128,TextureFormat.RGB24,true){name="Procedural worn metal",wrapMode=TextureWrapMode.Repeat};
                var pixels=new Color[128*128];var random=new System.Random(614);
                for(int y=0;y<128;y++)for(int x=0;x<128;x++)
                {float wear=.78f+(float)random.NextDouble()*.22f;if(x%31==0&&y%19<9)wear*=.55f;pixels[y*128+x]=new Color(wear,wear,wear);}
                texture.SetPixels(pixels);texture.Apply();owned.Add(texture);m.mainTexture=texture;
            }
            if (emission > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * emission); }
            owned.Add(m); return m;
        }
        void Materials()
        {
            alloy=Mat("Scuffed olive aircraft skin",new Color(.21f,.25f,.23f),.65f);
            ribs=Mat("Exposed aluminium ribs",new Color(.37f,.40f,.39f),.8f);
            dark=Mat("Rubber and scorched metal",new Color(.035f,.045f,.043f),.2f);
            canvas=Mat("Olive troop webbing",new Color(.20f,.25f,.13f));
            warning=Mat("Rescue yellow",new Color(.8f,.56f,.11f),.2f);
            red=Mat("Emergency lamp lens",new Color(.8f,.035f,.012f),0,2);
            bark=Mat("Broken timber",new Color(.14f,.10f,.065f));
            vine=Mat("Hanging forest vines",new Color(.13f,.18f,.09f));
        }
        public GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 p, Vector3 scale, Material mat, bool solid=false)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!solid){go.GetComponent<Collider>().enabled=false;Destroy(go.GetComponent<Collider>());}
            return go;
        }
        GameObject Box(string name,Transform p,Vector3 at,Vector3 size,Material mat,bool solid=false)
            =>Shape(name,PrimitiveType.Cube,p,at,size,mat,solid);
        void Beam(Transform parent,string name,Vector3 a,Vector3 b,float radius,Material mat,bool solid=false)
        {
            var go=Shape(name,PrimitiveType.Cylinder,parent,(a+b)*.5f,new Vector3(radius,(b-a).magnitude*.5f,radius),mat,solid);
            go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        void Label(Transform parent,string text,Vector3 p,Vector3 angles,float size,Color color)
        {
            var go=new GameObject(text);go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localEulerAngles=angles;
            var t=go.AddComponent<TextMesh>();t.text=text;t.fontSize=60;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.color=color;
        }
        // Closed, double-sided panel mesh: visible from inside and outside, without relying on a special shader.
        void Panel(Transform parent,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Material mat,bool solid)
        {
            var mesh=new Mesh {name="Aircraft curved skin panel"};
            mesh.vertices=new[]{a,b,c,d,a,b,c,d};mesh.triangles=new[]{0,1,2,0,2,3,4,6,5,4,7,6};
            mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right,Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject("Riveted skin panel");go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(solid)go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        Vector3 Ring(float a,float z,float width,float height,float center)
        {
            float x=Mathf.Sin(a*Mathf.Deg2Rad)*width,y=center+Mathf.Cos(a*Mathf.Deg2Rad)*height;
            // Cargo decks have broad vertical lower walls. A full ellipse intersected
            // the benches and hid kitbags/legs behind its inward-curving lower skin.
            if(y<center&&Mathf.Abs(x)>.001f)x=Mathf.Sign(x)*Mathf.Max(Mathf.Abs(x),width*.94f);
            return new Vector3(x,y,z);
        }

        void Shell(Transform parent,float width,float height,float center,float length,bool wreck)
        {
            int sections=wreck?10:12;
            for(int j=0;j<sections;j++)
            {
                float z0=-length*.5f+j*length/sections,z1=z0+length/sections;
                for(int i=0;i<24;i++)
                {
                    float a=i*15,b=(i+1)*15;
                    var p=Ring(a,z0,width,height,center);var q=Ring(b,z0,width,height,center);
                    if(p.y<.05f && q.y<.05f)continue;
                    bool window=(i==5||i==6||i==17||i==18)&&j%3==1;
                    bool torn=wreck&&((j==0&&(i<3||i>21))||(j==sections-1&&i>4&&i<10));
                    if(!window&&!torn)Panel(parent,p,q,Ring(b,z1,width,height,center),Ring(a,z1,width,height,center),alloy,wreck);
                    if(j%2==0)Beam(parent,"Fuselage frame",p,q,.055f,ribs);
                    if(i%3==0 && !window)Beam(parent,"Longeron",p,Ring(a,z1,width,height,center),.035f,ribs);
                }
            }
            Box("Cargo deck",parent,new Vector3(0,CargoDeckTop-.06f,0),new Vector3(width*1.94f,.12f,length),dark,wreck);
            for(float z=-length*.5f;z<length*.5f;z+=.75f)
            {
                Box("Deck seam",parent,new Vector3(0,.108f,z),new Vector3(width*1.94f,.008f,.025f),ribs);
                foreach(float x in new[]{-width*.5f,width*.5f})
                    Box("Cargo restraint rail",parent,new Vector3(x,.115f,z),new Vector3(.055f,.018f,.6f),ribs);
            }
        }
        Light Lamp(Transform parent,Vector3 p,Color color,float intensity,float range)
        {
            var go=new GameObject("Cabin practical light");go.transform.SetParent(parent,false);go.transform.localPosition=p;
            var light=go.AddComponent<Light>();light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
            return light;
        }
        public void BuildFlight()
        {
            Materials();Shell(transform,3.4f,2.6f,2.45f,19,false);BuildWindows(false);
            Box("Forward pressure bulkhead",transform,new Vector3(0,2.3f,9.5f),new Vector3(6.3f,4.6f,.16f),alloy);
            Box("Cockpit door",transform,new Vector3(0,1.3f,9.38f),new Vector3(1.3f,2.5f,.08f),dark);
            Label(transform,"RAVEN 06\nFLIGHT DECK",new Vector3(0,3.3f,9.25f),Vector3.zero,.08f,new Color(.7f,.8f,.7f));
            Label(transform,"BLACKTHORN EXTRACTION\n17TH BIOHAZARD RESPONSE",new Vector3(0,2.5f,-9.2f),new Vector3(0,180,0),.07f,new Color(.8f,.8f,.65f));
            Box("Rear ramp",transform,new Vector3(0,2.2f,-9.5f),new Vector3(6.2f,4.4f,.2f),alloy);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Troop bench",transform,new Vector3(side*2.55f,.45f,0),new Vector3(.82f,.16f,14),canvas);
                for(float z=-7;z<=7;z+=1.75f)
                {
                    Beam(transform,"Seat brace",new Vector3(side*2.55f,.1f,z),new Vector3(side*2.55f,.43f,z),.035f,ribs);
                    Box("Webbing backrest",transform,new Vector3(side*2.95f,1.15f,z),new Vector3(.055f,.9f,1.25f),canvas);
                    for(int n=0;n<4;n++)Box("Seat webbing",transform,new Vector3(side*2.9f,1.15f,z-.5f+n*.32f),new Vector3(.02f,.86f,.028f),dark);
                    Beam(transform,"Overhead grab rail",new Vector3(side*2.5f,3.6f,z-.8f),new Vector3(side*2.5f,3.6f,z+.8f),.035f,ribs);
                }
                // Leave the starboard observation station at z=-1.5 unobstructed.
                foreach(float z in new[]{-6f,-3.7f,.1f,2.5f,5.2f,7f})SeatedTrooper(side,z);
                for(float z=-7;z<8;z+=4)
                {
                    Box("Red dome light",transform,new Vector3(side*2.5f,3.9f,z),new Vector3(.3f,.08f,.18f),red);
                    CabinLights.Add(Lamp(transform,new Vector3(side*2,3.2f,z),new Color(1,.14f,.075f),1.5f,6));
                }
            }
            CabinLights.Add(Lamp(transform,new Vector3(0,3.8f,1),new Color(.4f,.57f,.7f),1.4f,14));
            for(int side=-1;side<=1;side+=2)
            {
                Panel(transform,new Vector3(side*3,.1f,0),new Vector3(side*13,.35f,2),new Vector3(side*12,.35f,4),new Vector3(side*3,.1f,4.5f),alloy,false);
                var engine=Shape("Turboprop nacelle",PrimitiveType.Cylinder,transform,new Vector3(side*7,-.5f,.3f),new Vector3(1.5f,1.8f,1.5f),alloy);
                engine.transform.localEulerAngles=new Vector3(90,0,0);
                Shape("Engine inlet",PrimitiveType.Sphere,transform,new Vector3(side*7,-.5f,-1.55f),new Vector3(1.25f,1.25f,.2f),dark);
            }
            for(int i=0;i<3;i++)
            {
                Box("Secured equipment case",transform,new Vector3(-.65f+i*.65f,.4f,7.5f),new Vector3(.55f,.6f,.85f),dark);
                Box("Case identification",transform,new Vector3(-.65f+i*.65f,.62f,7.06f),new Vector3(.3f,.15f,.01f),warning);
            }
            BuildInteriorDetails(false);
        }
        void SeatedTrooper(int side,float z)
        {
            var prefab=Resources.Load<GameObject>("Characters/Survivor");if(prefab==null)return;
            var person=Instantiate(prefab,transform,false);person.name="Seated extraction trooper";
            foreach(var behaviour in person.GetComponentsInChildren<MonoBehaviour>())behaviour.enabled=false;
            foreach(var anim in person.GetComponentsInChildren<Animator>()){anim.Rebind();anim.Update(0);anim.enabled=false;}
            foreach(var c in person.GetComponentsInChildren<Collider>())c.enabled=false;
            person.transform.localPosition=new Vector3(side*2.5f,-.30f,z);person.transform.localRotation=Quaternion.Euler(0,-side*90,0);
            var bones=person.GetComponentsInChildren<Transform>(true);
            foreach(string suffix in new[]{"L","R"})
            {
                Aim(bones,"thigh_"+suffix,"leg_"+suffix,person.transform,new Vector3(0,-.12f,1));
                Aim(bones,"leg_"+suffix,"foot_"+suffix,person.transform,new Vector3(0,-1,.18f));
                Aim(bones,"up_arm_"+suffix,"low_arm_"+suffix,person.transform,new Vector3(suffix=="L"?-.15f:.15f,-1,.3f));
                Aim(bones,"low_arm_"+suffix,"hand_"+suffix,person.transform,new Vector3(0,-.12f,1));
                // Cover separable armour segments with fatigues; bones retain their original lengths.
                var thigh=bones.FirstOrDefault(t=>t.name=="thigh_"+suffix);
                var knee=bones.FirstOrDefault(t=>t.name=="leg_"+suffix);
                var ankle=bones.FirstOrDefault(t=>t.name=="foot_"+suffix);
                if(thigh!=null&&knee!=null&&ankle!=null)
                {
                    Beam(person.transform,"Fatigue trouser thigh",person.transform.InverseTransformPoint(thigh.position),person.transform.InverseTransformPoint(knee.position),.23f,canvas);
                    Beam(person.transform,"Fatigue trouser shin",person.transform.InverseTransformPoint(knee.position),person.transform.InverseTransformPoint(ankle.position),.17f,canvas);
                    Shape("Knee guard",PrimitiveType.Sphere,person.transform,person.transform.InverseTransformPoint(knee.position),new Vector3(.23f,.22f,.25f),dark);
                }
            }
            var head=bones.FirstOrDefault(t=>t.name=="head");
            if(head!=null)
            {
                // Existing soldier mesh; equipment provides a readable silhouette in red cabin lighting.
                Shape("Ballistic helmet",PrimitiveType.Sphere,person.transform,person.transform.InverseTransformPoint(head.position)+Vector3.up*.19f,new Vector3(.27f,.15f,.31f),canvas);
            }
            var gun=Resources.Load<GameObject>("Equipment/AK74UWorld");
            if(gun!=null)
            {
                var weapon=Instantiate(gun,person.transform,false);weapon.transform.localPosition=new Vector3(0,1.08f,.3f);weapon.transform.localEulerAngles=new Vector3(0,90,0);
                foreach(var c in weapon.GetComponentsInChildren<Collider>())c.enabled=false;
            }
            troops.Add(person.transform);troopRest.Add(person.transform.localRotation);
        }
        static void Aim(Transform[] bones,string from,string to,Transform space,Vector3 direction)
        {
            var a=bones.FirstOrDefault(t=>t.name==from);var b=bones.FirstOrDefault(t=>t.name==to);
            if(a!=null&&b!=null)a.rotation=Quaternion.FromToRotation(b.position-a.position,space.TransformDirection(direction))*a.rotation;
        }
        public void AnimateFlight(float time,bool damaged)
        {
            for(int i=0;i<troops.Count;i++)troops[i].localRotation=troopRest[i]*Quaternion.Euler(Mathf.Sin(time*1.6f+i)*1.3f,0,Mathf.Sin(time*.9f+i)*.7f);
            for(int i=0;i<CabinLights.Count;i++)CabinLights[i].intensity=(i==CabinLights.Count-1?1.4f:1.5f)*(damaged?(Mathf.Sin(time*17+i)>-.2f?1:.08f):1);
        }
        public void BuildWreck()
        {
            IsWreck=true;Materials();Shell(transform,4.4f,2.8f,1.8f,22,true);BuildWindows(true);
            // Open aft ramp is the walkable salvage entrance; elevated wreckage is scenery, never a required jump.
            Box("Broken cargo ramp",transform,new Vector3(0,.035f,-12),new Vector3(7,.07f,2),alloy,true);
            var wing=Box("Port wing caught in trees",transform,new Vector3(-12,5,3),new Vector3(12,.5f,4),alloy,true);
            wing.transform.localEulerAngles=new Vector3(8,12,-18);
            var other=Box("Sheared starboard wing",transform,new Vector3(11,3,-2),new Vector3(9,.4f,3.7f),alloy,true);
            other.transform.localEulerAngles=new Vector3(-12,-24,22);
            for(int i=0;i<2;i++)
            {
                var engine=Shape("Torn engine nacelle",PrimitiveType.Cylinder,transform,new Vector3(-10-i*4,4.4f,1),new Vector3(1.6f,2,1.6f),dark,true);
                engine.transform.localEulerAngles=new Vector3(90,0,-15);
            }
            var tail=new GameObject("Aft section suspended on branches");tail.transform.SetParent(transform,false);
            tail.transform.localPosition=new Vector3(1,7,15);tail.transform.localEulerAngles=new Vector3(-20,12,-12);
            Shell(tail.transform,3.5f,2.8f,0,7,false);
            var fin=Box("Vertical tail fin",tail.transform,new Vector3(0,4.6f,2),new Vector3(.35f,6,4),alloy);fin.transform.localEulerAngles=new Vector3(-18,0,0);
            Box("Tailplane",tail.transform,new Vector3(0,1.4f,2),new Vector3(12,.25f,3),alloy);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<3;i++)
                {
                    var a=new Vector3(side*(8+i*1.5f),-.3f,6+i*5);var b=a+new Vector3(-side*2,15+i*2,2);
                    var treePrefab=Resources.Load<GameObject>(i%2==0?"Nature/Trees/Pine":"Nature/Trees/Fir");
                    if(treePrefab!=null)
                    {
                        var tree=Instantiate(treePrefab,transform,false);tree.name="Tree supporting broken aircraft";tree.transform.localPosition=a;
                        var renders=tree.GetComponentsInChildren<Renderer>();
                        if(renders.Length>0){var bounds=renders[0].bounds;foreach(var r in renders)bounds.Encapsulate(r.bounds);tree.transform.localScale*=((20+i*2)/Mathf.Max(1,bounds.size.y));}
                        tree.transform.localEulerAngles=new Vector3(0,i*61,-side*8);
                    }
                    else Beam(transform,"Impact-splintered trunk",a,b,1.0f-i*.15f,bark,true);
                    Beam(transform,"Branch supporting airframe",Vector3.Lerp(a,b,.52f),new Vector3(side*2,7+i,14+i),.48f,bark,true);
                    for(int j=0;j<3;j++)
                    {
                        Vector3 top=Vector3.Lerp(a,b,.7f)+new Vector3(-side*j,1,j*.7f),last=top;
                        for(int k=1;k<=9;k++)
                        {Vector3 next=top+new Vector3(Mathf.Sin(k*.6f+i)*.4f,-k*.75f,Mathf.Sin(k*.4f)*.5f);Beam(transform,"Draped vine",last,next,.045f,vine);last=next;}
                    }
                }
            }
            for(int i=0;i<14;i++)
            {
                float x=Mathf.Sin(i*4.31f)*6,z=-10+i*.9f;
                var scrap=Box("Torn skin debris",transform,new Vector3(x,.2f,z),new Vector3(.8f,.045f,.7f),i%3==0?dark:alloy);
                scrap.transform.localEulerAngles=new Vector3(i%4*7,i*71,12);
            }
            Lamp(transform,new Vector3(-4,2.8f,-8),new Color(1,.19f,.04f),2,14);
            BuildInteriorDetails(true);
            var casualtyPrefab=Resources.Load<GameObject>("Characters/Survivor");
            if(casualtyPrefab!=null)for(int i=0;i<2;i++)
            {
                var casualty=Instantiate(casualtyPrefab,transform,false);casualty.name="Fallen Raven Six crew";
                foreach(var b in casualty.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
                foreach(var a in casualty.GetComponentsInChildren<Animator>()){a.Rebind();a.Update(0);a.enabled=false;}
                foreach(var c in casualty.GetComponentsInChildren<Collider>())c.enabled=false;
                casualty.transform.localPosition=i==0?new Vector3(-1.7f,.28f,-7.5f):new Vector3(1.7f,.28f,8);
                casualty.transform.localRotation=Quaternion.Euler(85,i==0?35:-35,0);
            }
        }
        void OnDestroy(){foreach(var o in owned)if(o!=null)Destroy(o);}
    }
}
