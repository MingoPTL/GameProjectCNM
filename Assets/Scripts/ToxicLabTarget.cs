using UnityEngine;
namespace ForestSurvival
{
    public sealed class ToxicLabTarget : MonoBehaviour,IDamageable
    {
        public float health=100;
        public int damageEvents;
        public float totalDamage;
        Renderer display;
        float flash;
        MaterialPropertyBlock block;
        public void TakeDamage(float amount,Vector3 point){health=Mathf.Max(0,health-amount);totalDamage+=amount;damageEvents++;flash=.16f;}
        public void ResetHealth(){health=100;damageEvents=0;totalDamage=0;}
        void Awake(){display=GetComponent<Renderer>();block=new MaterialPropertyBlock();}
        void Update(){flash=Mathf.Max(0,flash-Time.deltaTime);block.SetColor("_Color",flash>0?new Color(.6f,1,.12f):new Color(.22f,.27f,.3f));if(display!=null)display.SetPropertyBlock(block);}
    }
}
