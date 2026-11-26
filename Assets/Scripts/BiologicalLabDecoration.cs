using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    public sealed partial class BiologicalLaboratory
    {
        void BuildServiceEquipment()
        {
            var patina=Resources.Load<Texture2D>("BiologicalLab/Patina");
            var primer=Mat("Oxide red pipe paint",new Color(.42f,.105f,.047f),.44f,.38f);
            var olive=Mat("Field case olive",new Color(.27f,.29f,.16f),.36f,.32f);
            foreach(var painted in new[]{steel,dark,enamel,primer,olive})
            {
                if(!painted.HasProperty("_Patina"))continue;
                painted.SetTexture("_Patina",patina);
                painted.SetFloat("_Wear",painted==enamel?.45f:.83f);
            }
            var grate=Lattice("Central sump grating",transform,new Vector3(0,.066f,1),4.65f,4.8f,.11f,.023f,steel);
            grate.localRotation=Quaternion.Euler(90,0,0);
            Cylinder("Culture vessel supply neck",transform,new Vector3(0,5.18f,1),.56f,.82f,steel);
            Cylinder("Supply neck flange",transform,new Vector3(0,4.96f,1),.73f,.13f,dark);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var foot=Box("Tank anchor",new Vector3(1.47f*Mathf.Sin(a),.35f,1+1.47f*Mathf.Cos(a)),new Vector3(.21f,.58f,.47f),steel);
                foot.transform.localRotation=Quaternion.Euler(18,i*45,0);
            }
            Box("Culture warning plate",new Vector3(0,1.68f,-.51f),new Vector3(.74f,.67f,.045f),amber);
            Sign(transform,new Vector3(0,1.69f,-.542f),0,"!\nBIOHAZARD\nCULTURE  00",.074f,Color.black);
            foreach(int side in new[]{-1,1})
            {
                Material paint=side<0?steel:primer;
                float x=side*3.75f;
                Pipe(transform,new Vector3(x,4.58f,-23.75f),new Vector3(x,4.58f,23.75f),.195f,paint);
                for(int z=-20;z<=20;z+=5)
                {
                    Pipe(transform,new Vector3(x,4.58f,z-.068f),new Vector3(x,4.58f,z+.068f),.246f,dark);
                    Pipe(transform,new Vector3(x,4.79f,z),new Vector3(x,5.76f,z),.035f,steel);
                }
                Vector3 elbow=new Vector3(x,4.58f,1);
                Shape("Tee coupling",PrimitiveType.Sphere,transform,elbow,Vector3.one*.47f,paint);
                Pipe(transform,elbow,new Vector3(side*3.15f,5.2f,1),.15f,paint);
                Pipe(transform,new Vector3(side*3.15f,5.2f,1),new Vector3(0,5.2f,1),.15f,paint);
                for(int run=0;run<2;run++)
                    Cable(new Vector3(x+side*.34f,4.91f,-8+run*.12f),new Vector3(x+side*.25f,3.92f,-5),new Vector3(x+side*.34f,4.91f,-2+run*.12f),.032f);
                SupplyLocker(new Vector3(side*6.6f,0,20.55f),side<0?18:-18,olive);
                InstrumentShelf(new Vector3(side*13.22f,0,-10),side<0?-90:90);
                InstrumentShelf(new Vector3(side*13.22f,0,10),side<0?-90:90);
            }
            ValveWheel(new Vector3(3.75f,3.98f,1),primer);
            FieldCase(new Vector3(-5.25f,0,-19.2f),olive);
            FieldCase(new Vector3(-6.95f,0,-19.1f),olive);
            FieldCase(new Vector3(-6.95f,.60f,-19.1f),olive);
            Mist(new Vector3(10.7f,4.9f,19),new Color(.60f,.68f,.63f,.12f),false);
        }

        // Merge the bars into one mesh before the room's static material batch.
        Transform Lattice(string label,Transform parent,Vector3 at,float width,float height,float spacing,float bar,Material finish)
        {
            var panel=Part(label,parent,at,Vector3.one,finish);
            var filter=panel.GetComponent<MeshFilter>();
            var unit=filter.sharedMesh;
            var strips=new List<CombineInstance>();
            int columns=Mathf.CeilToInt(width/spacing),rows=Mathf.CeilToInt(height/spacing);
            for(int i=0;i<=columns;i++)
                strips.Add(new CombineInstance{mesh=unit,transform=Matrix4x4.TRS(new Vector3(width*((float)i/columns-.5f),0,0),Quaternion.identity,new Vector3(bar,height,bar))});
            for(int i=0;i<=rows;i++)
                strips.Add(new CombineInstance{mesh=unit,transform=Matrix4x4.TRS(new Vector3(0,height*((float)i/rows-.5f),bar*.3f),Quaternion.identity,new Vector3(width,bar,bar))});
            var mesh=new Mesh{name=label};mesh.CombineMeshes(strips.ToArray());owned.Add(mesh);filter.sharedMesh=mesh;
            return panel.transform;
        }

        void SupplyLocker(Vector3 at,float yaw,Material paint)
        {
            var root=new GameObject("Gas bottle cage").transform;root.SetParent(transform,false);
            root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            Shape("Raised steel pallet",PrimitiveType.Cube,root,new Vector3(0,.10f,0),new Vector3(2,.20f,1.06f),dark,true);
            for(int i=-1;i<=1;i++)
            {
                float x=i*.52f;
                Shape("Cylinder shoulder",PrimitiveType.Capsule,root,new Vector3(x,1.04f,0),new Vector3(.41f,.83f,.41f),paint);
                Cylinder("Gas outlet",root,new Vector3(x,1.94f,0),.067f,.20f,steel);
                Cylinder("Valve knob",root,new Vector3(x,2.06f,0),.105f,.056f,red);
                Cylinder("Bottle identification band",root,new Vector3(x,1.47f,0),.211f,.12f,paper);
            }
            foreach(int side in new[]{-1,1})
            {
                var mesh=Lattice("Locker side mesh",root,new Vector3(side*.94f,1.22f,0),1f,2.05f,.12f,.013f,steel);
                mesh.localRotation=Quaternion.Euler(0,90,0);
                foreach(float z in new[]{-.5f,.5f})
                    Part("Corner angle",root,new Vector3(side*.94f,1.24f,z),new Vector3(.065f,2.08f,.065f),dark);
            }
            Lattice("Locker door mesh",root,new Vector3(0,1.22f,-.49f),1.87f,2.05f,.12f,.013f,steel);
            Part("Locker roof",root,new Vector3(0,2.29f,0),new Vector3(2,.11f,1.08f),steel);
            Part("Gas placard",root,new Vector3(0,1.56f,-.52f),new Vector3(.94f,.23f,.033f),amber);
            Sign(root,new Vector3(0,1.56f,-.54f),0,"COMPRESSED GAS",.048f,Color.black);
        }

        void FieldCase(Vector3 at,Material paint)
        {
            var p=new GameObject("Sealed transit case").transform;p.SetParent(transform,false);p.localPosition=at;
            Shape("Case shell",PrimitiveType.Cube,p,new Vector3(0,.29f,0),new Vector3(1.44f,.58f,.84f),paint,true);
            Part("Gasketed lid",p,new Vector3(0,.55f,0),new Vector3(1.46f,.085f,.86f),dark);
            foreach(float x in new[]{-.56f,.56f})
            {
                Part("Protective rib",p,new Vector3(x,.32f,0),new Vector3(.09f,.56f,.87f),paint);
                Part("Toggle latch",p,new Vector3(x,.47f,-.448f),new Vector3(.10f,.14f,.035f),steel);
            }
            Sign(p,new Vector3(0,.30f,-.425f),0,"B-17   /   STORES",.052f,Color.white);
        }

        void ValveWheel(Vector3 at,Material paint)
        {
            var hub=at+Vector3.back*.23f;
            Pipe(transform,at+Vector3.up*.61f,at,.10f,steel);Pipe(transform,at,hub,.075f,steel);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                var rim=hub+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.28f;
                Pipe(transform,rim,hub+new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*.28f,.031f,paint);
                if(i%4==0)Pipe(transform,hub,rim,.021f,steel);
            }
        }

        void InstrumentShelf(Vector3 at,float yaw)
        {
            var p=new GameObject("Instrument shelving").transform;p.SetParent(transform,false);
            p.localPosition=at;p.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(float x in new[]{-1.36f,1.36f})Part("Shelf upright",p,new Vector3(x,2.30f,0),new Vector3(.075f,1.52f,.22f),steel);
            for(int row=0;row<2;row++)
            {
                float y=1.99f+row*.78f;
                Part("Steel tray shelf",p,new Vector3(0,y,-.16f),new Vector3(3,.064f,.64f),dark);
                for(int i=0;i<6;i++){
                    float x=-1.16f+i*.22f,h=.26f+.06f*(i%3);
                    Cylinder("Reagent jar",p,new Vector3(x,y+.032f+h*.5f,-.22f),.085f,h,enamel);
                    Cylinder("Jar lid",p,new Vector3(x,y+.053f+h,-.22f),.09f,.043f,i%2==0?dark:amber);
                }
                for(int i=0;i<4;i++)Part("Specimen folder",p,new Vector3(.37f+i*.15f,y+.25f,-.18f),new Vector3(.12f,.44f,.32f),i==2?amber:paper);
            }
            Sign(p,new Vector3(0,3.32f,-.04f),0,"AUTHORIZED PERSONNEL ONLY",.078f,Color.white);
        }
    }
}
