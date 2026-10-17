using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(Camera))]
    public sealed class FireballBloom : MonoBehaviour
    {
        public Material material;
        [Range(0, 2)] public float intensity = .65f;
        [Range(0, 4)] public float threshold = 1.1f;
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) { Graphics.Blit(source, destination); return; }
            var a = RenderTexture.GetTemporary(Mathf.Max(1,source.width/4), Mathf.Max(1,source.height/4),0,source.format);
            var b = RenderTexture.GetTemporary(a.width,a.height,0,source.format);
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            try
            {
                material.SetFloat("_Threshold",threshold); material.SetFloat("_Intensity",intensity);
                Graphics.Blit(source,a,material,0);
                for (int i=0;i<3;i++)
                {
                    material.SetVector("_Direction",new Vector4((i+1f)/a.width,0,0,0)); Graphics.Blit(a,b,material,1);
                    material.SetVector("_Direction",new Vector4(0,(i+1f)/a.height,0,0)); Graphics.Blit(b,a,material,1);
                }
                material.SetTexture("_Bloom",a); Graphics.Blit(source,destination,material,2);
            }
            finally { material.SetTexture("_Bloom",null); RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); }
        }
    }
}
