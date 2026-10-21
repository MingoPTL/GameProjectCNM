using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>Terrain-conforming decal mesh for the project's Built-in pipeline.</summary>
    public sealed class AcidRainWarning : MonoBehaviour
    {
        public float Progress { get; private set; }
        public float Radius { get; private set; }
        Mesh mesh;
        Material material;
        Renderer surface;
        MaterialPropertyBlock block;
        public static AcidRainWarning Create(RaycastHit ground,float radius,LayerMask mask)
        {
            var go=new GameObject("Acid rain / locked warning");go.transform.position=ground.point;
            var warning=go.AddComponent<AcidRainWarning>();warning.Radius=radius;
            warning.Build(ground,mask);return warning;
        }
        void Build(RaycastHit ground,LayerMask mask)
        {
            const int rings=8,segments=64;
            var vertices=new Vector3[(rings+1)*(segments+1)];var uv=new Vector2[vertices.Length];var valid=new bool[vertices.Length];
            var triangles=new List<int>(rings*segments*6);
            for(int r=0;r<=rings;r++)for(int s=0;s<=segments;s++)
            {
                int i=r*(segments+1)+s;float a=s/(float)segments*Mathf.PI*2;
                Vector2 p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(r/(float)rings);
                Vector3 w=transform.position+new Vector3(p.x,0,p.y)*Radius;
                uv[i]=p*.5f+Vector2.one*.5f;
                if(AcidPool.TryGround(w+Vector3.up*.75f,1.5f,mask,out RaycastHit h)&&Mathf.Abs(h.point.y-ground.point.y)<.65f)
                {vertices[i]=h.point+h.normal*.035f-transform.position;valid[i]=true;}
            }
            for(int r=0;r<rings;r++)for(int s=0;s<segments;s++)
            {
                int a=r*(segments+1)+s,b=a+segments+1;
                AddTriangle(triangles,valid,a,a+1,b);AddTriangle(triangles,valid,a+1,b+1,b);
            }
            mesh=new Mesh{name="Acid warning / terrain conform"};mesh.vertices=vertices;mesh.uv=uv;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var shader=Resources.Load<Shader>("AcidRain/AcidWarning");
            if(shader==null)throw new System.InvalidOperationException("Missing Resources/AcidRain/AcidWarning.shader");
            material=new Material(shader);surface=gameObject.AddComponent<MeshRenderer>();surface.sharedMaterial=material;
            surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;
            block=new MaterialPropertyBlock();SetProgress(0);
        }
        static void AddTriangle(List<int> triangles,bool[] valid,int a,int b,int c)
        {if(valid[a]&&valid[b]&&valid[c]){triangles.Add(a);triangles.Add(b);triangles.Add(c);}}
        public void SetProgress(float value)
        {
            Progress=Mathf.Clamp01(value);if(surface==null)return;
            block.SetFloat("_Progress",Progress);surface.SetPropertyBlock(block);
        }
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
