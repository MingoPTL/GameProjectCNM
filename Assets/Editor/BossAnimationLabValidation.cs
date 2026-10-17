using System;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class BossAnimationLabValidation
    {
        [MenuItem("Forest Survival/Wendigo/Validate Animation Lab (Play Mode)")]
        public static void Run()
        {
            var lab=UnityEngine.Object.FindFirstObjectByType<BossAnimationLab>();
            if(!Application.isPlaying || lab==null)throw new Exception("Enter BossAnimationLab Play Mode first.");
            float previous=lab.time;bool playing=lab.playing;var rig=lab.rig;
            float lowestKnee=float.MaxValue,worstWrist=0,leastAirExtension=180;
            try
            {
                for(int i=0;i<=240;i++)
                {
                    lab.Seek(lab.Duration*i/240f);
                    foreach(var bone in rig.bones)
                        if(!float.IsFinite(bone.position.sqrMagnitude))throw new Exception("Non-finite bone at "+lab.time);
                    if(lab.Stage!=ForestEnemy.State.Dash)
                        foreach(int knee in new[]{13,16})lowestKnee=Mathf.Min(lowestKnee,rig.bones[knee].position.y);
                    else
                        foreach(int knee in new[]{13,16})leastAirExtension=Mathf.Min(leastAirExtension,Vector3.Angle(rig.bones[knee-1].position-rig.bones[knee].position,rig.bones[knee+1].position-rig.bones[knee].position));
                    if(lab.Stage==ForestEnemy.State.GroundSmash)
                        foreach(int wrist in new[]{8,11})worstWrist=Mathf.Max(worstWrist,Vector3.Angle(rig.bones[wrist].TransformDirection(new Vector3(0,-.065f,.023f)),rig.bones[wrist].position-rig.bones[wrist-1].position));
                }
                if(lowestKnee<0)throw new Exception("Knee below floor: "+lowestKnee);
                if(worstWrist>2)throw new Exception("Bent contact wrist: "+worstWrist);
                if(leastAirExtension<165)throw new Exception("Airborne legs tuck: "+leastAirExtension);
                lab.Seek(lab.Wind+lab.Leap-.0001f);
                Vector3 left=rig.bones[14].position,right=rig.bones[17].position;
                lab.Seek(lab.Wind+lab.Leap+.0001f);
                float footJump=Mathf.Max(Vector3.Distance(left,rig.bones[14].position),Vector3.Distance(right,rig.bones[17].position));
                if(footJump>.03f)throw new Exception("Foot discontinuity at landing: "+footJump);
                Debug.Log("BOSS_ANIMATION_LAB_PASS samples=241 minKnee="+lowestKnee.ToString("0.000")+" wristAngle="+worstWrist.ToString("0.000")+" landingFootJump="+footJump.ToString("0.000")+" minAirKneeAngle="+leastAirExtension.ToString("0.0"));
            }
            finally{lab.Seek(previous);lab.playing=playing;}
        }
    }
}
