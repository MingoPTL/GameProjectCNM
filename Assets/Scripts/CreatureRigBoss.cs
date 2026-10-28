using UnityEngine;

namespace ForestSurvival
{
    public sealed partial class CreatureRig
    {
        SkinnedMeshRenderer[] bossSkins;
        void CompactBossMeleePose(float p, int variant)
        {
            // The trial model has long, low-hanging claws. Use a shoulder-led rake,
            // preserving limb lengths instead of forcing both wrists down with IK.
            float load=Smooth(0,.32f,p);
            float swing=Smooth(.32f,.59f,p);
            float settle=1-Smooth(.68f,1,p);
            float sign=variant%2==0?-1:1;
            bool left=sign>0;
            Rotate(CreatureBone.Spine,Mathf.Lerp(-3,10,swing)*load*settle,
                sign*Mathf.Lerp(12,-13,swing)*load*settle);
            Rotate(CreatureBone.Head,-3*load*settle,-sign*4*load*settle);
            Rotate(left?CreatureBone.LeftArm:CreatureBone.RightArm,
                Mathf.Lerp(12,-62,swing)*load*settle,
                sign*Mathf.Lerp(22,-40,swing)*load*settle,
                -sign*6*load*settle);
            Rotate(left?CreatureBone.LeftForearm:CreatureBone.RightForearm,
                Mathf.Lerp(-12,18,swing)*load*settle);
            Rotate(left?CreatureBone.LeftHand:CreatureBone.RightHand,-4*load*settle);
            Rotate(left?CreatureBone.RightArm:CreatureBone.LeftArm,-10*load*settle,0,sign*3*load*settle);
            Rotate(left?CreatureBone.RightForearm:CreatureBone.LeftForearm,-8*load*settle);
            bones[0].localPosition+=new Vector3(0,-.035f,.07f)*swing*settle;
            // Keep a quiet base even if this attack interrupts a running stride.
            foreach(int leg in new[]{12,13,14,15,16,17})bones[leg].localRotation=restRotations[leg];
        }
        void SmashPose(ForestEnemy.State state,float p)
        {
            bool wind=state==ForestEnemy.State.DashWarning,air=state==ForestEnemy.State.Dash;
            bool recovery=state==ForestEnemy.State.SmashRecovery;
            float load=wind?Smooth(.08f,.50f,p):1;
            float push=wind?Smooth(.85f,1,p):0;
            float lift=wind?0:air?Smooth(0,.28f,p):1;
            float hit=air?Smooth(.60f,1,p):state==ForestEnemy.State.GroundSmash || recovery?1:0;
            float landing=state==ForestEnemy.State.GroundSmash?Smooth(SmashLandingPhase,SmashContactPhase,p):recovery?1:0;
            float bodyHit=air?hit*.25f:state==ForestEnemy.State.GroundSmash?Mathf.Lerp(.25f,1,landing):recovery?1:0;
            float weight=recovery?1-Smooth(.20f,.98f,p):1;
            float squat=wind?load*(1-.5f*push):air?.5f*(1-lift):0;
            bones[0].localPosition+=new Vector3(0,-.35f*squat-.12f*bodyHit,.08f*bodyHit)*weight;
            Rotate(CreatureBone.Hips,(wind?10*load*(1-push):20*bodyHit)*weight);
            Rotate(CreatureBone.Spine,Mathf.Lerp(wind?32*load-12*push:Mathf.Lerp(20,-10,lift),60,bodyHit)*weight);
            Rotate(CreatureBone.Head,Mathf.Lerp(wind?-14*load+6*push:-8, -30,bodyHit)*weight);
            Rotate(CreatureBone.Neck,-20*bodyHit*weight);
            // Arms stay behind the body throughout anticipation. Raise them only
            // after takeoff, using the simple twin-fireball arm pose.
            // No elbow pole, arm spline or forced world-space wrist counter-rotation.
            float arm=Mathf.Lerp(wind?35*load:Mathf.Lerp(35,-160,lift),-100,hit)*weight;
            float elbow=Mathf.Lerp(wind?-8*load:Mathf.Lerp(-8,15,lift),20,hit)*weight;
            float spread=lift*(1-hit)*weight;
            Rotate(CreatureBone.LeftArm,arm,-10*spread,-12*spread);
            Rotate(CreatureBone.RightArm,arm,10*spread,12*spread);
            Rotate(CreatureBone.LeftForearm,elbow);
            Rotate(CreatureBone.RightForearm,elbow);
            // The source mesh has a forward-hooked palm even at zero bone rotation.
            // Counter that rest-pose hook during contact, without twisting the forearm.
            Rotate(CreatureBone.LeftHand,-14*spread);
            Rotate(CreatureBone.RightHand,-14*spread);
            foreach(int hand in new[]{8,11})
            {
                var aligned=Quaternion.FromToRotation(palmRestDirection,restPositions[hand].normalized);
                bones[hand].localRotation=Quaternion.Slerp(bones[hand].localRotation,aligned,hit*weight);
            }
        }
        void ApplyBossRig(ForestEnemy.State state,float p)
        {
            if(bones.Length<38)return;
            // Preserve the desired total torso rotation but distribute it across five
            // weighted pivots. Shoulders no longer fold at one spine joint.
            Quaternion bend=bones[1].localRotation;
            if(bones.Length>=58)
            {
                bones[21].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.18f);
                bones[38].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.18f);
                bones[1].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.26f);
                bones[18].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.22f);
                bones[39].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.16f);
            }
            else
            {
                bones[21].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.26f);
                bones[1].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.44f);
                bones[18].localRotation=Quaternion.Slerp(Quaternion.identity,bend,.30f);
            }
            float charge=state==ForestEnemy.State.DashWarning?Smooth(.08f,.55f,p)
                :state==ForestEnemy.State.Dash?1:state==ForestEnemy.State.GroundSmash?1
                :state==ForestEnemy.State.SmashRecovery?1-Smooth(.1f,.85f,p):0;
            float lift=state==ForestEnemy.State.Ranged?Smooth(0,.28f,p)*(1-Smooth(.80f,1,p))
                :state==ForestEnemy.State.Dash?Smooth(0,.28f,p)*(1-Smooth(.60f,1,p)):0;
            bones[19].localRotation=Quaternion.Euler(-12*lift,0,-5*lift);
            bones[20].localRotation=Quaternion.Euler(-12*lift,0,5*lift);
            if(bones.Length>=58)
            {
                bones[40].localRotation=Quaternion.Euler(-8*lift,0,-5*lift);
                bones[41].localRotation=Quaternion.Euler(-8*lift,0,5*lift);
            }
            bones[26].localRotation=Quaternion.Euler(0,3*Mathf.Sin(gait)*moving,0);
            bones[27].localRotation=Quaternion.Euler(0,-3*Mathf.Sin(gait)*moving,0);
            float grasp=state==ForestEnemy.State.Attack?Mathf.Sin(p*Mathf.PI)*.5f:charge;
            bones[28].localRotation=Quaternion.Euler(25*grasp,0,0);bones[29].localRotation=Quaternion.Euler(35*grasp,0,0);
            bones[30].localRotation=Quaternion.Euler(25*grasp,0,0);bones[31].localRotation=Quaternion.Euler(35*grasp,0,0);
            if(bossSkins==null)bossSkins=GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var skin in bossSkins)
            {
                int shape=skin.sharedMesh.GetBlendShapeIndex("ClenchFists");
                if(shape>=0)skin.SetBlendShapeWeight(shape,grasp*100);
            }
            float push=state==ForestEnemy.State.DashWarning?Smooth(.88f,1,p):state==ForestEnemy.State.Dash?1-Smooth(0,.3f,p):0;
            bones[32].localRotation=Quaternion.Euler(10*push,0,0);bones[33].localRotation=Quaternion.Euler(28*push,0,0);
            float sway=state==ForestEnemy.State.Dash?Mathf.Sin(p*Mathf.PI)*-9
                :state==ForestEnemy.State.GroundSmash?Mathf.Sin((p-SmashContactPhase)*23)*Mathf.Exp(-Mathf.Max(0,p-SmashContactPhase)*6)*7
                :Mathf.Sin(breath*3)*(.7f+charge*1.5f);
            bones[34].localRotation=Quaternion.Euler(sway*.08f,0,-sway*.05f);
            bones[35].localRotation=Quaternion.Euler(sway*.08f,0,sway*.05f);
            bones[36].localRotation=Quaternion.Euler(sway,0,Mathf.Sin(breath*4)*charge*3);
            bones[37].localRotation=Quaternion.Euler(sway*.8f,0,-Mathf.Sin(breath*4+.4f)*charge*3);
        }
        void FinishBossContacts(ForestEnemy.State state,float p)
        {
            if(state==ForestEnemy.State.Attack)
            {
                if(compactBossMelee)
                {
                    PlantFoot(12,leftLandingFoot);
                    PlantFoot(15,rightLandingFoot);
                    return;
                }
                float meleeMix=Smooth(.34f,.5f,p)*(1-Smooth(.68f,.94f,p));
                float scale=transform.lossyScale.y;
                bones[0].position+=transform.TransformVector(new Vector3(0,-.35f,.35f))*meleeMix;
                for(int arm=6;arm<=9;arm+=3)
                {
                    Vector3 target=transform.position+transform.forward*(1.25f*scale)+transform.right*((arm==6?.32f:-.32f)*scale)+Vector3.up*.95f;
                    SolveLimb(arm,Vector3.Lerp(bones[arm+2].position,target,meleeMix),transform.right*(arm==6?1:-1));
                }
                PlantFoot(12,Vector3.Lerp(new Vector3(.33f,0,-.05f),new Vector3(.36f,0,.22f),meleeMix));
                PlantFoot(15,Vector3.Lerp(new Vector3(-.33f,0,-.05f),new Vector3(-.36f,0,-.24f),meleeMix));
                return;
            }
            bool wind=state==ForestEnemy.State.DashWarning,air=state==ForestEnemy.State.Dash;
            bool strike=state==ForestEnemy.State.GroundSmash,recovery=state==ForestEnemy.State.SmashRecovery;
            if(!wind && !air && !strike && !recovery)return;
            float hit=air?Smooth(.60f,1,p):strike?Smooth(SmashLandingPhase,SmashContactPhase,p):recovery?1:0;
            float pin=recovery?1-Smooth(.20f,.98f,p):1;
            float extension=wind?Smooth(.88f,1,p):air?1:strike?1-hit:0;
            Vector3 support=Vector3.forward*(.5f*(air?hit:wind?0:1)*pin);
            Vector3 left=leftLandingFoot+support,right=rightLandingFoot+support;
            // The feet keep a stable stance; extend the pelvis away from them.
            // Never chase a raised foot target or pin the fists to a plane in mid-air.
            if(extension>0)
            {
                float rise=0;
                for(int leg=12;leg<=15;leg+=3)
                {
                    Vector3 foot=transform.TransformPoint((leg==12?left:right)+Vector3.up*(height*.035f));
                    float reach=(Vector3.Distance(bones[leg].position,bones[leg+1].position)+Vector3.Distance(bones[leg+1].position,bones[leg+2].position))*.998f;
                    float horizontal=Vector3.ProjectOnPlane(foot-bones[leg].position,Vector3.up).sqrMagnitude;
                    float y=foot.y+Mathf.Sqrt(Mathf.Max(0,reach*reach-horizontal));
                    rise=Mathf.Max(rise,y-bones[leg].position.y);
                }
                bones[0].position+=Vector3.up*rise*extension;
            }
            if(!air && hit>0)
            {
                Vector3 center=air?transform.TransformPoint(new Vector3(0,0,1.2f)):SmashGroundTarget;
                // Wrist is above the floor; the closed knuckles are the contact.
                Vector3 contact=center+Vector3.up*(.30f*transform.lossyScale.y);
                Vector3 hands=(bones[8].position+bones[11].position)*.5f;
                bones[0].position+=Vector3.ProjectOnPlane(contact-hands,transform.right)*hit*pin;
            }
            if(air)
            {
                SolveLimb(12,transform.TransformPoint(left+Vector3.up*(height*.035f)),transform.forward);
                SolveLimb(15,transform.TransformPoint(right+Vector3.up*(height*.035f)),transform.forward);
                bones[14].rotation=bones[17].rotation=transform.rotation;
            }
            else
            {
                // Bring the feet under the loaded pelvis without spreading the legs.
                // A foot behind a deeply lowered hip forces the knee pole below ground.
                PlantFoot(12,left);
                PlantFoot(15,right);
            }
        }
        void ApplyBossCorrectives()
        {
            if(bones.Length<58)return;
            // Sample after IK: volume helpers follow the solved elbow/knee rather than stale FK angles.
            bones[50].localRotation=Quaternion.Slerp(Quaternion.identity,bones[13].localRotation,.50f);
            bones[51].localRotation=Quaternion.Slerp(Quaternion.identity,bones[16].localRotation,.50f);
            bones[52].localRotation=Quaternion.Slerp(Quaternion.identity,bones[14].localRotation,.20f);
            bones[53].localRotation=Quaternion.Slerp(Quaternion.identity,bones[17].localRotation,.20f);
            bones[54].localRotation=Quaternion.Slerp(Quaternion.identity,bones[14].localRotation,.50f);
            bones[55].localRotation=Quaternion.Slerp(Quaternion.identity,bones[17].localRotation,.50f);
            bones[56].localRotation=Quaternion.Slerp(Quaternion.identity,bones[21].localRotation,.45f);
            bones[57].localRotation=bones[56].localRotation;
        }
    }
}
