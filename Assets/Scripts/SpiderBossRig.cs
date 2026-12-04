using System;
using UnityEngine;

namespace ForestSurvival
{
    // Separate from Night 1's biped rig. All poses are sampled from a captured bind pose.
    public sealed class SpiderBossRig : MonoBehaviour
    {
        public enum Motion { Idle, Walk, Run, Turn, Attack, Hurt, Charge, Spit, Dead }
        public Transform[] bones;
        public Vector3[] restPositions;
        public Quaternion[] restRotations;
        public Vector3[] restWorld;
        public bool autoAnimate=true;
        public Motion motion;
        public bool rightAttack;
        public float clock;
        public const float AttackDuration=1.9f;
        public const float ContactStart=.43f, ContactEnd=.58f;
        public Transform StrikeTip => bones[12+(rightAttack?4:0)+3];
        public static bool SupportsGround(int leg) => leg>=0&&leg<6;
        public Vector3 PlantedFoot(int leg){var p=restWorld[15+leg*4];p.y=.025f;return p;}
        public static float Duration(Motion state) => state==Motion.Attack?AttackDuration:state==Motion.Charge?2:state==Motion.Spit?.65f:state==Motion.Dead?1.6f:state==Motion.Hurt?.8f:state==Motion.Run?.92f:state==Motion.Idle?3.8f:1.5f;
        public void CaptureRest()
        {
            restPositions=new Vector3[bones.Length];restRotations=new Quaternion[bones.Length];restWorld=new Vector3[bones.Length];
            for(int i=0;i<bones.Length;i++){restPositions[i]=bones[i].localPosition;restRotations[i]=bones[i].localRotation;restWorld[i]=transform.InverseTransformPoint(bones[i].position);}
        }
        void Update(){if(autoAnimate){clock+=Time.deltaTime;Sample(motion,clock,rightAttack);}}
        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        public void Sample(Motion state,float seconds,bool right=false)
        {
            if(bones==null || restPositions==null || bones.Length!=restPositions.Length)return;
            rightAttack=right;
            for(int i=0;i<bones.Length;i++){bones[i].localPosition=restPositions[i];bones[i].localRotation=restRotations[i];}
            float duration=Duration(state),phase=Mathf.Repeat(seconds/duration,1),wave=phase*Mathf.PI*2;
            float breath=Mathf.Sin(seconds*1.65f),bodyLift=.025f*breath;
            bool locomotion=state==Motion.Walk||state==Motion.Run||state==Motion.Turn;
            float stride=state==Motion.Run?.95f:.65f,lift=state==Motion.Run?.34f:.22f;
            float attack=0,wind=0,recover=0;
            if(state==Motion.Attack)
            {
                wind=Ease(0,.32f,phase);attack=Ease(.32f,.49f,phase);recover=Ease(.60f,1,phase);
                bodyLift-=.11f*wind*(1-attack);bodyLift+=.09f*attack*(1-recover);
            }
            if(locomotion)bodyLift+=.035f*Mathf.Cos(wave*2);
            if(state==Motion.Hurt)bodyLift-=.12f*Mathf.Sin(phase*Mathf.PI)*Mathf.Exp(-phase*2);
            bones[1].localPosition+=Vector3.up*bodyLift;
            float sign=right?-1:1;
            bones[1].localRotation*=Quaternion.Euler(locomotion?Mathf.Sin(wave)*.7f:0,(wind*7-attack*12)*(1-recover)*sign,locomotion?Mathf.Sin(wave)*1.1f:0);
            bones[2].localRotation*=Quaternion.Euler(breath*1.1f+(wind*3-attack*5)*(1-recover),0,0);
            bones[3].localRotation*=Quaternion.Euler(breath*1.5f+attack*8*(1-recover),Mathf.Sin(seconds*.7f)*1.8f,0);
            bones[4].localRotation*=Quaternion.Euler(0,-3-3*breath-attack*6*(1-recover),0);
            bones[5].localRotation*=Quaternion.Euler(0,3+3*breath+attack*6*(1-recover),0);
            bones[6].localRotation*=Quaternion.Euler(-breath*1.3f-attack*4*(1-recover),0,Mathf.Sin(seconds*1.3f)*1.1f);
            bones[7].localRotation*=Quaternion.Euler(Mathf.Sin(seconds*1.1f)*1.4f,0,0);
            bones[9].localRotation*=Quaternion.Euler(Mathf.Sin(seconds*1.5f)*2+attack*5*(1-recover),0,0);
            bones[10].localRotation*=Quaternion.Euler(Mathf.Sin(seconds*1.5f-.6f)*2,0,0);
            if(state==Motion.Charge||state==Motion.Spit)
            {
                float tension=state==Motion.Charge?Ease(0,.8f,phase):1-Ease(0,1,phase);
                bones[1].localPosition+=Vector3.down*(.16f*tension);
                bones[2].localRotation*=Quaternion.Euler(-7*tension,0,0);
                bones[3].localRotation*=Quaternion.Euler((state==Motion.Charge?-10:18)*tension,0,0);
                bones[4].localRotation*=Quaternion.Euler(0,-20*tension,0);bones[5].localRotation*=Quaternion.Euler(0,20*tension,0);
            }
            if(state==Motion.Dead){bones[1].localPosition+=Vector3.down*(1.25f*Ease(0,.9f,phase));bones[1].localRotation*=Quaternion.Euler(12*phase,0,8*phase);}
            for(int leg=0;leg<6;leg++)
            {
                int start=12+leg*4;
                if(!SupportsGround(leg))
                {bones[start].localRotation*=Quaternion.Euler(Mathf.Sin(seconds*2-.8f)*3,0,Mathf.Sin(seconds*1.4f)*2);continue;}
                Vector3 target=PlantedFoot(leg);
                if(locomotion)
                {
                    float p=Mathf.Repeat(phase+((leg==0||leg==3||leg==4)?0:.5f),1);
                    const float stance=.65f;
                    float z=p<stance?Mathf.Lerp(stride*.5f,-stride*.5f,p/stance):Mathf.Lerp(-stride*.5f,stride*.5f,Ease(stance,1,p));
                    float y=p<stance?0:Mathf.Sin((p-stance)/(1-stance)*Mathf.PI)*lift;
                    if(state==Motion.Turn)target+=Vector3.Cross(Vector3.up,target.normalized)*z*.7f+Vector3.up*y;
                    else target+=new Vector3(0,y,z);
                }
                if(state==Motion.Attack && leg==(right?1:0))
                {
                    Vector3 pulled=new Vector3(right?1.45f:-1.45f,1.35f,1.65f);
                    Vector3 strike=new Vector3(right?.25f:-.25f,.42f,2.68f);
                    target=Vector3.Lerp(target,pulled,wind);
                    target=Vector3.Lerp(target,strike,attack);
                    target=Vector3.Lerp(target,PlantedFoot(leg),recover);
                }
                SolveLeg(start,transform.TransformPoint(target));
            }
        }
        public void SampleRain(float seconds,float windup,float dischargeDuration,float launchPulse)
        {
            Sample(Motion.Idle,seconds);
            float charge=Mathf.SmoothStep(0,1,Mathf.Clamp01(seconds/Mathf.Max(.1f,windup)));
            float release=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-windup-dischargeDuration+.45f)/.45f));
            float tension=charge*release;
            bones[1].localPosition+=Vector3.down*(.12f*tension);
            bones[2].localRotation*=Quaternion.Euler(-14*tension+4*launchPulse,0,0);
            bones[2].localPosition+=Vector3.up*(.06f*tension-.045f*launchPulse);
            bones[3].localRotation*=Quaternion.Euler(-4*tension,0,0);
            bones[4].localRotation*=Quaternion.Euler(0,-8*tension,0);bones[5].localRotation*=Quaternion.Euler(0,8*tension,0);
            for(int leg=0;leg<6;leg++)SolveLeg(12+leg*4,transform.TransformPoint(PlantedFoot(leg)));
        }
        void SolveLeg(int first,Vector3 target)
        {
            // The coxa and short femur form the proximal lever; the long distal segment
            // bends at the visible knee. Solving from the femur alone locks a raised claw.
            Transform upper=bones[first],lower=bones[first+2],tip=bones[first+3];
            Vector3 a=upper.position,b=lower.position,c=tip.position;
            float ab=Vector3.Distance(a,b),bc=Vector3.Distance(b,c);
            // Keep the IK margin relative to the rig when it is shown as a tabletop model.
            float reachMargin=.001f*transform.lossyScale.y;
            Vector3 ray=target-a;float d=Mathf.Clamp(ray.magnitude,Mathf.Abs(ab-bc)+reachMargin,ab+bc-reachMargin);Vector3 forward=ray.normalized;
            Vector3 pole=Vector3.ProjectOnPlane(b-a,forward).normalized;
            if(pole.sqrMagnitude<.1f)pole=transform.up;
            float along=(ab*ab+d*d-bc*bc)/(2*d),side=Mathf.Sqrt(Mathf.Max(0,ab*ab-along*along));
            Vector3 knee=a+forward*along+pole*side;
            upper.rotation=Quaternion.FromToRotation(b-a,knee-a)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(tip.position-lower.position,target-lower.position)*lower.rotation;
        }
        void OnDrawGizmosSelected()
        {
            if(bones==null)return;Gizmos.color=new Color(.25f,1,.55f);
            foreach(var b in bones)if(b!=null){Gizmos.DrawSphere(b.position,.035f);if(b.parent!=transform)Gizmos.DrawLine(b.position,b.parent.position);}
        }
    }
}
