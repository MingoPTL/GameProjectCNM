using UnityEngine;
namespace ForestSurvival
{
    [RequireComponent(typeof(Camera))]
    public sealed class B17CameraLook:MonoBehaviour
    {
        Material material;
        void Awake(){var source=Resources.Load<Material>("BiologicalLab/LabBloom");if(source!=null)material=new Material(source);GetComponent<Camera>().allowHDR=true;}
        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(material==null){Graphics.Blit(source,destination);return;}
            var a=RenderTexture.GetTemporary(Mathf.Max(1,source.width/4),Mathf.Max(1,source.height/4),0,source.format);
            var b=RenderTexture.GetTemporary(a.width,a.height,0,source.format);a.filterMode=b.filterMode=FilterMode.Bilinear;
            try
            {
                material.SetFloat("_Threshold",.85f);material.SetFloat("_Intensity",.3f);Graphics.Blit(source,a,material,0);
                for(int i=0;i<3;i++){material.SetVector("_Direction",new Vector4((i+1f)/a.width,0,0,0));Graphics.Blit(a,b,material,1);material.SetVector("_Direction",new Vector4(0,(i+1f)/a.height,0,0));Graphics.Blit(b,a,material,1);}
                material.SetTexture("_Bloom",a);Graphics.Blit(source,destination,material,2);
            }
            finally{material.SetTexture("_Bloom",null);RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);}
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
