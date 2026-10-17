using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    // A terrain-conforming mesh decal for the built-in renderer. Spawned only on
    // impact; it outlives the dust burst and never has a gameplay collider.
    public sealed class BossGroundCrack : MonoBehaviour
    {
        public const float Lifetime = 12;
        public float Age { get; private set; }
        static readonly List<BossGroundCrack> Active = new List<BossGroundCrack>();
        Mesh mesh;
        Color[] baseColors, colors;
        public static BossGroundCrack Spawn(Vector3 point,float radius,Material material,Transform parent)
        {
            Active.RemoveAll(item=>item==null);
            if(Active.Count>=6){Destroy(Active[0].gameObject);Active.RemoveAt(0);}
            var go=new GameObject("Wendigo impact ground cracks");
            go.transform.SetParent(parent,false);go.transform.position=point;
            var crack=go.AddComponent<BossGroundCrack>();Active.Add(crack);
            crack.Build(radius,material);return crack;
        }
        void Build(float radius,Material material)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var tint=new List<Color>();
            var random=new System.Random(Mathf.RoundToInt(transform.position.x*31+transform.position.z*97));
            for(int spoke=0;spoke<13;spoke++)
            {
                float angle=(spoke+(float)random.NextDouble()*.6f)*Mathf.PI*2/13;
                Vector3 direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 previous=direction*.13f;
                float length=radius*Mathf.Lerp(.55f,.94f,(float)random.NextDouble());
                for(int step=1;step<=6;step++)
                {
                    float t=step/6f;
                    Vector3 next=direction*(length*t)+Vector3.Cross(direction,Vector3.up)*((float)random.NextDouble()-.5f)*.32f;
                    float width=Mathf.Lerp(.10f,.012f,t);
                    Segment(previous,next,width,new Color(.045f,.022f,.012f,.95f),0,vertices,triangles,tint);
                    Segment(previous,next,width*.22f,new Color(2.6f,.30f,.025f,.9f),.004f,vertices,triangles,tint);
                    if(step==2 || step==4)
                    {
                        Vector3 branch=Quaternion.Euler(0,(step==2?1:-1)*40,0)*direction;
                        Vector3 end=next+branch*length*.23f;
                        Segment(next,end,width*.6f,new Color(.045f,.022f,.012f,.85f),0,vertices,triangles,tint);
                    }
                    previous=next;
                }
            }
            mesh=new Mesh{name="Branching ground fracture decal"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
            baseColors=tint.ToArray();colors=new Color[baseColors.Length];mesh.colors=baseColors;mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        void Segment(Vector3 from,Vector3 to,float width,Color color,float lift,List<Vector3> vertices,List<int> triangles,List<Color> tint)
        {
            Vector3 side=Vector3.Cross((to-from).normalized,Vector3.up)*width;
            int first=vertices.Count;
            Vector3[] corners={from-side,from+side,to-side*.35f,to+side*.35f};
            foreach(var corner in corners)
            {
                Vector3 v=corner,world=transform.position+v;
                v.y=ForestRound.Active.Landscape.Height(world.x,world.z)-transform.position.y+.032f+lift;
                vertices.Add(v);tint.Add(color);
            }
            triangles.AddRange(new[]{first,first+1,first+2,first+2,first+1,first+3});
        }
        void Update()
        {
            if(ForestRound.Active!=null && !ForestRound.Active.SimulationRunning)return;
            Age+=Time.deltaTime;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,Lifetime,Age));
            for(int i=0;i<colors.Length;i++)
            {
                Color c=baseColors[i];
                if(c.r>1)c=Color.Lerp(new Color(.075f,.027f,.008f,c.a),c,Mathf.Exp(-Age*1.4f));
                c.a*=fade;colors[i]=c;
            }
            mesh.colors=colors;
            if(Age>=Lifetime)Destroy(gameObject);
        }
        void OnDestroy(){Active.Remove(this);if(mesh!=null)Destroy(mesh);}
    }
}
