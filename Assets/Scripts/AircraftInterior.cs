using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    public sealed partial class AircraftSet
    {
        public int InteriorDetailCount {get;private set;}
        public int InteriorBatchCount {get;private set;}
        void BuildWindows(bool wreck)
        {
            var glass=Mat("Aircraft laminated window glass",new Color(.45f,.65f,.67f,.065f));
            glass.SetFloat("_Mode",2);glass.SetOverrideTag("RenderType","Transparent");
            glass.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);glass.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite",0);glass.EnableKeyword("_ALPHABLEND_ON");glass.renderQueue=3000;glass.SetFloat("_Glossiness",.85f);
            int sections=wreck?10:12;float length=wreck?22:19,span=length/sections;
            float x=wreck?4.28f:3.30f,y=wreck?1.8f:2.45f,h=wreck?1.45f:1.35f;
            for(int j=1;j<sections;j+=3)for(int side=-1;side<=1;side+=2)
            {
                float z=-length*.5f+(j+.5f)*span;
                var root=new GameObject("Laminated observation window");root.transform.SetParent(transform,false);
                root.transform.localPosition=new Vector3(side*x,y,z);WindowCount++;
                foreach(int edge in new[]{-1,1})
                {
                    Box("Metal window surround",root.transform,new Vector3(0,0,edge*span*.5f),new Vector3(.12f,h+.16f,.09f),ribs);
                    Box("Window seal",root.transform,new Vector3(-side*.05f,0,edge*(span*.5f-.065f)),new Vector3(.045f,h,.045f),dark);
                    Box("Metal window sill",root.transform,new Vector3(0,edge*h*.5f,0),new Vector3(.14f,.08f,span),ribs);
                    Box("Rubber window gasket",root.transform,new Vector3(-side*.05f,edge*(h*.5f-.06f),0),new Vector3(.045f,.035f,span-.12f),dark);
                }
                if(!wreck||j==4)
                {
                    var pane=Box("Laminated glass pane",root.transform,Vector3.zero,new Vector3(.018f,h-.13f,span-.14f),glass);
                    pane.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
                if(wreck)
                    Beam(root.transform,"Fractured window seal",new Vector3(-side*.06f,h*.4f,-span*.35f),new Vector3(-side*.06f,h*.15f,-span*.25f),.015f,ribs);
            }
        }

        void BuildInteriorDetails(bool wreck)
        {
            var group=new GameObject(wreck?"Damaged military interior":"Military cabin fittings");
            group.transform.SetParent(transform,false);var p=group.transform;
            var panel=Mat("Ivory equipment enamel",new Color(.46f,.49f,.43f),.25f);
            var insulation=Mat("Quilted grey green insulation",new Color(.27f,.31f,.27f));
            var straps=Mat("Woven nylon restraint straps",new Color(.41f,.40f,.25f));
            var green=Mat("Instrument phosphor",new Color(.12f,.66f,.42f),0,.7f);
            var white=Mat("Warm service light lens",new Color(.7f,.82f,.71f),0,1.4f);
            var hazard=Mat("Extinguisher red",new Color(.49f,.045f,.025f),.35f);
            float ceiling=wreck?4.3f:4.7f,wall=wreck?4.1f:3.12f;
            if(wreck)
            {
                // These fittings used to retain their flight positions after the
                // pressure bulkhead was removed. Give them surviving structure.
                Box("Surviving port equipment bulkhead",transform,new Vector3(-2.5f,1.68f,9.18f),new Vector3(2.9f,3.16f,.18f),alloy,true);
                Box("Surviving starboard equipment bulkhead",transform,new Vector3(2.9f,1.68f,9.18f),new Vector3(2.1f,3.16f,.18f),alloy,true);
                foreach(float x in new[]{-3.95f,-1.05f,1.85f,3.95f})
                {
                    Box("Bulkhead upright fixed to deck",transform,new Vector3(x,1.68f,9.18f),new Vector3(.12f,3.16f,.26f),ribs,true);
                    Box("Bulkhead deck mounting shoe",p,new Vector3(x,.16f,9.05f),new Vector3(.35f,.12f,.55f),ribs);
                }
                foreach(float x in new[]{-2.35f,2.35f})
                    Box("Extinguisher wall cradle",p,new Vector3(x,1.03f,9.045f),new Vector3(.34f,.48f,.16f),ribs);
                foreach(float x in new[]{-.55f,.55f})
                    Beam(p,"Overhead console suspension bracket",new Vector3(x,4.12f,7.4f),new Vector3(x,ceiling,7.4f),.045f,ribs);
            }

            // Padded insulation between exposed frames; real geometry catches grazing light.
            for(float z=-8.7f;z<=8.8f;z+=1.58f)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var cushion=Box("Quilted overhead blanket",p,new Vector3(s*1.55f,ceiling-.32f,z),new Vector3(1.22f,.16f,1.43f),insulation);
                    cushion.transform.localEulerAngles=new Vector3(0,0,-s*21);
                    for(int k=-1;k<=1;k++)
                    {
                        var stitch=Box("Insulation stitched seam",p,new Vector3(s*1.55f,ceiling-.43f,z+k*.39f),new Vector3(1.2f,.025f,.022f),straps);
                        stitch.transform.localEulerAngles=new Vector3(0,0,-s*21);
                    }
                    Box("Blanket tie",p,new Vector3(s*1.55f,ceiling-.45f,z),new Vector3(.035f,.03f,1.42f),dark);
                }
                Box("Overhead cable tray rung",p,new Vector3(0,ceiling-.12f,z),new Vector3(1.65f,.065f,.065f),ribs);
            }
            for(int s=-1;s<=1;s+=2)
            {
                // Longitudinal HVAC, hydraulic conduits and bundled wires, with yellow clamps.
                Beam(p,"Ventilation duct",new Vector3(s*.65f,ceiling-.27f,-9),new Vector3(s*.65f,ceiling-.27f,9),.22f,ribs);
                for(int wire=0;wire<3;wire++)
                    Beam(p,"Cable bundle",new Vector3(s*(2.12f+wire*.075f),ceiling-.76f,-9),new Vector3(s*(2.12f+wire*.075f),ceiling-.76f,9),.032f,wire==1?warning:dark);
                for(float z=-8;z<9;z+=2)
                {
                    Box("Duct retaining clamp",p,new Vector3(s*.65f,ceiling-.39f,z),new Vector3(.26f,.045f,.08f),warning);
                    Box("Cable retaining bracket",p,new Vector3(s*2.20f,ceiling-.8f,z),new Vector3(.32f,.045f,.08f),ribs);
                    // A service light above each bank; emissive geometry, a few shared actual lights below.
                    Box("Service light housing",p,new Vector3(s*2.15f,3.65f,z),new Vector3(.22f,.14f,.65f),dark);
                    Box("Service light diffuser",p,new Vector3(s*2.15f,3.57f,z),new Vector3(.18f,.025f,.51f),white);
                }
                // Service panels stay between the open observation windows.
                foreach(float z in new[]{-8.7f,-4.7f,0,4.75f,8.65f})
                {
                    Box("Electrical distribution panel",p,new Vector3(s*wall,2.7f,z),new Vector3(.16f,1.05f,1.24f),panel);
                    float face=s*(wall-.1f);
                    Box("Recessed breaker strip",p,new Vector3(face,2.65f,z+.2f),new Vector3(.018f,.62f,.42f),dark);
                    for(int n=0;n<4;n++)
                    {
                        Box("Circuit breaker",p,new Vector3(face-s*.025f,2.43f+n*.14f,z+.2f),new Vector3(.05f,.055f,.16f),ribs);
                        Box("Breaker indicator",p,new Vector3(face-s*.055f,2.43f+n*.14f,z+.36f),new Vector3(.018f,.035f,.045f),n==0?green:warning);
                    }
                    Box("Access panel handle",p,new Vector3(face-s*.04f,2.65f,z-.43f),new Vector3(.06f,.3f,.045f),dark);
                    foreach(float y in new[]{2.24f,3.16f})foreach(float dz in new[]{-.53f,.53f})
                        Shape("Panel fastener",PrimitiveType.Sphere,p,new Vector3(face-s*.015f,y,z+dz),Vector3.one*.055f,ribs);
                    // Gauge face and needle: no overlay-font labels showing through the fuselage.
                    var gauge=Shape("Pressure gauge",PrimitiveType.Cylinder,p,new Vector3(face-s*.025f,2.98f,z-.25f),new Vector3(.21f,.022f,.21f),dark);
                    gauge.transform.localEulerAngles=new Vector3(0,0,90);
                    Beam(p,"Gauge needle",new Vector3(face-s*.055f,2.98f,z-.25f),new Vector3(face-s*.055f,3.04f,z-.21f),.012f,white);
                }
                // Floor rails have alternating attachment plates and dark recessed anchor sockets.
                for(float z=-9;z<=9;z+=.8f)
                {
                    Box("Cargo tie down plate",p,new Vector3(s*1.25f,.125f,z),new Vector3(.28f,.02f,.38f),panel);
                    Shape("Recessed cargo socket",PrimitiveType.Cylinder,p,new Vector3(s*1.25f,.14f,z),new Vector3(.13f,.006f,.13f),dark);
                }
                for(float z=-7.6f;z<=7.7f;z+=2.55f)
                {
                    float x=s*(wreck?3.75f:2.63f);
                    if(wreck)
                    {
                        var bench=Box("Surviving troop seat",p,new Vector3(x,.5f,z),new Vector3(.62f,.13f,1.15f),canvas);
                        if(z<0)bench.transform.localEulerAngles=new Vector3(0,0,s*8);
                        Box("Bent seat frame",p,new Vector3(x,.28f,z),new Vector3(.06f,.45f,.83f),ribs);
                    }
                    // Equipment remains at the sides, never blocks the center aisle or salvage targets.
                    var bag=Shape("Trooper kitbag",PrimitiveType.Capsule,p,new Vector3(x,.30f,z+.35f),new Vector3(.48f,.25f,.63f),canvas);
                    bag.transform.localEulerAngles=new Vector3(0,z*9,90);
                    Box("Kitbag pouch",p,new Vector3(x-s*.23f,.3f,z+.35f),new Vector3(.08f,.25f,.35f),straps);
                    Beam(p,"Kitbag carry handle",new Vector3(x-.13f,.52f,z+.35f),new Vector3(x+.13f,.52f,z+.35f),.025f,dark);
                    if(!wreck)
                    {
                        for(int n=-1;n<=1;n+=2)
                            Box("Seat harness shoulder webbing",p,new Vector3(s*2.87f,1.12f,z+n*.28f),new Vector3(.022f,.88f,.045f),straps);
                        Box("Seat restraint buckle",p,new Vector3(s*2.84f,.72f,z),new Vector3(.04f,.12f,.16f),ribs);
                        Beam(p,"Loose restraint belt",new Vector3(s*2.86f,1.3f,z-.28f),new Vector3(s*2.78f,.65f,z),.025f,straps);
                    }
                }
                // Emergency stations and secured oxygen cylinders toward the front bulkhead.
                float stationX=s*2.35f;
                Box("Emergency equipment cabinet",p,new Vector3(stationX,2.15f,8.95f),new Vector3(.72f,.85f,.28f),panel);
                Box("First aid marking horizontal",p,new Vector3(stationX,2.15f,8.79f),new Vector3(.34f,.09f,.016f),white);
                Box("First aid marking vertical",p,new Vector3(stationX,2.15f,8.78f),new Vector3(.09f,.34f,.016f),white);
                Shape("Fire extinguisher",PrimitiveType.Capsule,p,new Vector3(stationX,.93f,8.85f),new Vector3(.27f,.4f,.27f),hazard);
                Box("Extinguisher grip",p,new Vector3(stationX,1.35f,8.85f),new Vector3(.25f,.06f,.08f),dark);
                Beam(p,"Extinguisher hose",new Vector3(stationX+.14f,1.31f,8.85f),new Vector3(stationX+.17f,.85f,8.85f),.035f,dark);
                Box("Cylinder retaining strap",p,new Vector3(stationX,1.03f,8.70f),new Vector3(.32f,.06f,.04f),straps);
            }
            // Central ceiling oxygen/control unit and rugged radio rack, beyond the camera's aisle path.
            Box("Overhead systems console",p,new Vector3(0,4.02f,7.4f),new Vector3(1.45f,.25f,.7f),panel);
            for(int i=0;i<6;i++)Box("Overhead system switch",p,new Vector3(-.5f+i*.2f,3.88f,7.4f),new Vector3(.08f,.045f,.16f),i%2==0?warning:dark);
            for(int i=0;i<3;i++)
            {
                Box("Flight radio unit",p,new Vector3(-1.5f,1.8f+i*.3f,9.1f),new Vector3(.8f,.26f,.22f),dark);
                Box("Radio frequency display",p,new Vector3(-1.62f,1.8f+i*.3f,8.97f),new Vector3(.36f,.11f,.015f),green);
                Shape("Radio tuning knob",PrimitiveType.Sphere,p,new Vector3(-1.19f,1.8f+i*.3f,8.95f),Vector3.one*.12f,ribs);
            }
            if(wreck)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<3;i++)
                    {
                        Vector3 last=new Vector3(s*(2.2f+i*.18f),4.05f,-8+i*.3f);
                        for(int n=1;n<7;n++)
                        {Vector3 next=last+new Vector3(.09f*Mathf.Sin(n),-.16f,.08f);Beam(p,"Severed hanging wire",last,next,.018f,i==0?warning:dark);last=next;}
                    }
                }
            }
            else
            {
                for(int i=0;i<3;i++)
                    CabinLights.Add(Lamp(transform,new Vector3(0,3.3f,-6+i*6),new Color(.68f,.79f,.67f),1.1f,6));
            }
            MergeDecorations(p);
        }

        // Only static, collider-free detail geometry is merged. Seats, soldiers, lights,
        // interactables and the collidable fuselage remain independent.
        void MergeDecorations(Transform group)
        {
            var batches=new Dictionary<Material,List<CombineInstance>>();
            var sources=group.GetComponentsInChildren<MeshFilter>();InteriorDetailCount=sources.Length;
            foreach(var source in sources)
            {
                var material=source.GetComponent<MeshRenderer>().sharedMaterial;
                if(!batches.TryGetValue(material,out var list)){list=new List<CombineInstance>();batches.Add(material,list);}
                list.Add(new CombineInstance{mesh=source.sharedMesh,transform=group.worldToLocalMatrix*source.transform.localToWorldMatrix});
            }
            foreach(var pair in batches)
            {
                var mesh=new Mesh{name="Batched cabin fittings",indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);owned.Add(mesh);
                var batch=new GameObject(pair.Key.name);batch.transform.SetParent(group,false);
                batch.AddComponent<MeshFilter>().sharedMesh=mesh;batch.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
            InteriorBatchCount=batches.Count;
            foreach(var source in sources){source.gameObject.SetActive(false);Destroy(source.gameObject);}
        }
    }
}
