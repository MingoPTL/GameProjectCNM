using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    // Per-renderer overrides preserve shared skin materials and restore after every pulse.
    [DefaultExecutionOrder(200)]
    public sealed class SurvivorHitFeedback : MonoBehaviour
    {
        sealed class Slot
        {
            public Renderer renderer;public int index,colorId;public Color color;
            public MaterialPropertyBlock original=new MaterialPropertyBlock(),working=new MaterialPropertyBlock();
        }
        const float PulseDuration=.32f,PulseInterval=1;
        readonly List<Slot> slots=new List<Slot>();
        Survivor player;
        float remaining,cooldown;
        bool tinted;
        public float PoisonFlash=>Mathf.Clamp01(remaining/PulseDuration);
        public int PulseCount {get;private set;}
        void Awake(){player=GetComponent<Survivor>();}
        public void Bind(Renderer[] renderers)
        {
            Restore();slots.Clear();
            foreach(var renderer in renderers)
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var m=materials[i];if(m==null)continue;
                    string property=m.HasProperty("_BaseColor")?"_BaseColor":m.HasProperty("_Color")?"_Color":null;if(property==null)continue;
                    var slot=new Slot{renderer=renderer,index=i,colorId=Shader.PropertyToID(property),color=m.GetColor(property)};
                    renderer.GetPropertyBlock(slot.original,i);slots.Add(slot);
                }
            }
            if(remaining>0)Apply();
        }
        public void PoisonTick()
        {
            if(player==null||!player.CanAct||ForestRound.Active==null||!ForestRound.Active.SimulationRunning||cooldown>.0001f)return;
            remaining=PulseDuration;cooldown=PulseInterval;PulseCount++;Apply();
        }
        void LateUpdate()=>Tick(Time.deltaTime);
        public void Tick(float dt)
        {
            if(player==null||!player.CanAct){Clear();return;}
            if(dt<=0||Time.timeScale<=0||ForestRound.Active==null||!ForestRound.Active.SimulationRunning)return;
            remaining=Mathf.Max(0,remaining-dt);cooldown=Mathf.Max(0,cooldown-dt);
            if(remaining>0)Apply();else if(tinted)Restore();
        }
        void Apply()
        {
            foreach(var s in slots)if(s.renderer!=null)
            {
                s.renderer.GetPropertyBlock(s.working,s.index);
                var green=new Color(.35f,2.3f,.12f,s.color.a);
                s.working.SetColor(s.colorId,Color.Lerp(s.color,green,PoisonFlash*.85f));s.renderer.SetPropertyBlock(s.working,s.index);
            }
            tinted=true;
        }
        void Restore(){foreach(var s in slots)if(s.renderer!=null)s.renderer.SetPropertyBlock(s.original.isEmpty?null:s.original,s.index);tinted=false;}
        public void Clear(){remaining=cooldown=0;Restore();}
        void OnDisable(){Clear();}
    }
}
