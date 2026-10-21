using UnityEngine;
namespace ForestSurvival
{
    public sealed class ToxicEffectLifetime : MonoBehaviour
    {
        public float lifetime=2.3f,flashDuration=.24f;
        public Light flash;
        public Transform liquidCrown;
        public Renderer crownRenderer;
        float age,intensity;
        MaterialPropertyBlock block;
        public static event System.Action<Vector3> Impact;
        void Awake(){intensity=flash!=null?flash.intensity:0;block=new MaterialPropertyBlock();}
        void Start(){Impact?.Invoke(transform.position);}
        void Update()
        {
            age+=Time.deltaTime;
            if(flash!=null)flash.intensity=intensity*Mathf.Pow(Mathf.Clamp01(1-age/flashDuration),2);
            if(liquidCrown!=null)
            {
                float t=Mathf.Clamp01(age/.48f);float spread=Mathf.Lerp(.25f,2.6f,1-Mathf.Pow(1-t,3));
                liquidCrown.localScale=new Vector3(spread,Mathf.Sin(t*Mathf.PI)*.95f+.03f,spread);
                block.SetFloat("_Fade",1-Mathf.SmoothStep(.25f,1,t));crownRenderer.SetPropertyBlock(block);
            }
            if(age>=lifetime)Destroy(gameObject);
        }
    }
}
