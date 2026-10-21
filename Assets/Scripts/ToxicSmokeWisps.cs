using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class ToxicSmokeWisps : MonoBehaviour
    {
        [Range(0,1.1f)] public float stretch;
        public float chargeScale=1;
        const int strands=8,segments=40;
        Mesh mesh;Vector3[] vertices;MaterialPropertyBlock block;
        float phase,fade=1;
        bool detached;
        void Awake()
        {
            mesh=new Mesh{name="Flowing toxic smoke filaments"};mesh.MarkDynamic();GetComponent<MeshFilter>().sharedMesh=mesh;
            vertices=new Vector3[strands*(segments+1)*2];var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];var triangles=new int[strands*segments*6];
            for(int s=0;s<strands;s++)for(int j=0;j<=segments;j++)
            {
                int k=(s*(segments+1)+j)*2;float t=j/(float)segments;uv[k]=new Vector2(0,t);uv[k+1]=new Vector2(1,t);
                colors[k]=colors[k+1]=new Color(s*.13f,s*.27f,0,.75f);
                if(j<segments){int a=(s*segments+j)*6;triangles[a]=k;triangles[a+1]=k+2;triangles[a+2]=k+1;triangles[a+3]=k+1;triangles[a+4]=k+2;triangles[a+5]=k+3;}
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;block=new MaterialPropertyBlock();
        }
        public void DetachAndFade(){transform.SetParent(null,true);detached=true;}
        void Update()
        {
            phase+=Time.deltaTime;if(detached){fade-=Time.deltaTime/.75f;if(fade<=0){Destroy(gameObject);return;}}
            var cam=Camera.main;Vector3 eye=cam!=null?transform.InverseTransformPoint(cam.transform.position):new Vector3(3,1,2);
            float flight=Mathf.Clamp01(stretch);
            for(int s=0;s<strands;s++)for(int j=0;j<=segments;j++)
            {
                float t=j/(float)segments,angle=s*Mathf.PI*2/strands+phase*(.45f+s*.07f)+Mathf.Sin(t*3+s)*.4f+t*Mathf.Lerp(7,1,flight);
                float r=Mathf.Lerp(.57f*Mathf.Sin(t*Mathf.PI)+.12f,.32f+Mathf.Sin(Mathf.Min(1,t*3)*Mathf.PI*.65f)*.26f+t*.25f,flight);
                r+=Mathf.Sin(t*22-phase*2+s)*.045f;
                Vector3 p=new Vector3(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r,Mathf.Lerp(.55f-t*1.1f,.5f-t*(3.6f+s*.1f),flight))*chargeScale;
                Vector3 tangent=new Vector3(-Mathf.Sin(angle)*.3f,Mathf.Cos(angle)*.3f,-1);
                Vector3 side=Vector3.Cross(tangent,eye-p).normalized;
                float width=(.14f+Mathf.Sin(t*Mathf.PI)*.20f)*(1+flight*.3f)*(1+Mathf.Sin(t*13-phase+s)*.15f)*chargeScale;
                int k=(s*(segments+1)+j)*2;vertices[k]=p-side*width;vertices[k+1]=p+side*width;
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();block.SetFloat("_Fade",fade);GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
        void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
