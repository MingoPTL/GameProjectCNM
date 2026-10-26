using UnityEngine;

namespace ForestSurvival
{
    public enum CreatureKind { Wolf, Reaper, DeerBoss }
    public enum CreatureBone { Hips, Spine, Neck, Head, Jaw, Tail, LeftArm, LeftForearm, LeftHand,
        RightArm, RightForearm, RightHand, LeftThigh, LeftShin, LeftFoot, RightThigh, RightShin, RightFoot }

    // Authored for the supplied static meshes. The combat clock also samples this pose,
    // so the damaging part of an attack cannot drift away from its visible motion.
    public sealed partial class CreatureRig : MonoBehaviour
    {
        public CreatureKind kind;
        public Transform[] bones;
        public Transform mouth, leftBlade, rightBlade, castPoint;
        public Vector3[] restPositions;
        public Quaternion[] restRotations;
        public float height;
        [Header("Per-model boss anatomy (legacy defaults)")]
        public Material bossLavaMaterial;
        public Vector3 leftLandingFoot = new Vector3(.33f, 0, -.05f);
        public Vector3 rightLandingFoot = new Vector3(-.33f, 0, -.05f);
        public Vector3 palmRestDirection = new Vector3(0, -.065f, .023f);
        public bool compactBossMelee;
        public const float RangedReleasePhase = .8f;
        public const float SmashContactPhase = .46f;
        public const float SmashLandingPhase = .26f;
        public Vector3 SmashGroundTarget { get; set; }
        public void OnGroundSmashImpact() { GetComponentInParent<ForestEnemy>()?.OnGroundSmashImpact(); }
        float gait, breath, moving, recoil;
        Vector3 recoilDirection;
        public void CaptureRest()
        {
            restPositions = new Vector3[bones.Length]; restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) { restPositions[i] = bones[i].localPosition; restRotations[i] = bones[i].localRotation; }
        }
        public void Impact(Vector3 worldDirection, float strength)
        {
            recoil = Mathf.Min(1, recoil + strength);
            recoilDirection = transform.InverseTransformDirection(worldDirection);
        }
        void Rotate(CreatureBone bone, float x, float y = 0, float z = 0)
        {
            int i = (int)bone;
            bones[i].localRotation = restRotations[i] * Quaternion.Euler(x, y, z);
        }
        public void Sample(float speed, ForestEnemy.State state, float phase, int variant, float dt)
        {
            if (bones == null || bones.Length < 18) return;
            breath += dt; gait += dt * speed * (kind == CreatureKind.Wolf ? 4.9f : 4.1f);
            moving = Mathf.MoveTowards(moving, Mathf.Clamp01(speed / (kind == CreatureKind.Wolf ? 3 : 1.6f)), dt * 7);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 3.8f);
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = restPositions[i]; bones[i].localRotation = restRotations[i]; }
            float bob = Mathf.Sin(breath * 2.2f) * .004f * height;
            if (state != ForestEnemy.State.Dead)
            {
                if (kind == CreatureKind.Wolf) WolfGait(ref bob);
                else BipedGait(ref bob);
            }
            bones[0].localPosition += Vector3.up * bob;
            float p = Mathf.Clamp01(phase);
            if (state == ForestEnemy.State.Attack)
            {
                // Long anticipation, a short acceleration through contact, then follow through.
                float wind = Smooth(0, .34f, p) * (1 - Smooth(.34f, .5f, p));
                float strike = Smooth(.34f, .55f, p) * (1 - Smooth(.65f, 1, p));
                if (kind == CreatureKind.Wolf)
                {
                    Rotate(CreatureBone.Spine, -9 * wind + 12 * strike);
                    Rotate(CreatureBone.Head, -13 * wind + 16 * strike);
                    Rotate(CreatureBone.Jaw, 9 * wind - 34 * strike);
                    Rotate(CreatureBone.LeftArm, -23 * wind + 20 * strike);
                    Rotate(CreatureBone.RightArm, -23 * wind + 20 * strike);
                    bones[0].localPosition += new Vector3(0, -.08f * wind + .06f * strike, .12f * strike);
                }
                else if (kind == CreatureKind.Reaper)
                {
                    float sign = variant % 2 == 0 ? 1 : -1;
                    Rotate(CreatureBone.Spine, -7 * wind + 12 * strike, sign * (-38 * wind + 56 * strike));
                    Rotate(CreatureBone.Head, 4, -sign * (-12 * wind + 18 * strike));
                    var arm = sign > 0 ? CreatureBone.RightArm : CreatureBone.LeftArm;
                    var forearm = sign > 0 ? CreatureBone.RightForearm : CreatureBone.LeftForearm;
                    Rotate(arm, -50 * wind + 18 * strike, sign * (-15 * wind + 36 * strike), sign * 12 * wind);
                    Rotate(forearm, -32 * wind + 10 * strike);
                    bones[0].localPosition += new Vector3(0, -.04f * strike, .08f * strike);
                }
                else if (compactBossMelee)
                {
                    CompactBossMeleePose(p, variant);
                }
                else
                {
                    Rotate(CreatureBone.Spine, -22 * wind + 35 * strike);
                    Rotate(CreatureBone.Head, -12 * wind + 15 * strike);
                    Rotate(CreatureBone.LeftArm, -105 * wind - 45 * strike, 0, -12 * wind);
                    Rotate(CreatureBone.RightArm, -105 * wind - 45 * strike, 0, 12 * wind);
                    Rotate(CreatureBone.LeftForearm, -28 * wind);
                    Rotate(CreatureBone.RightForearm, -28 * wind);
                    bones[0].localPosition += new Vector3(0, .09f * wind - .40f * strike, .12f * strike);
                }
            }
            else if (state == ForestEnemy.State.Ranged)
            {
                float lift = Smooth(0, .28f, p);
                float toss = Smooth(.70f, .84f, p);
                float settle = 1 - Smooth(.88f, 1, p);
                float arm = Mathf.Lerp(-145 * lift, -66, toss) * settle;
                float elbow = Mathf.Lerp(-22 * lift, -8, toss) * settle;
                Rotate(CreatureBone.Spine, (-10 * lift + 27 * toss) * settle);
                Rotate(CreatureBone.Head, (-8 * lift + 12 * toss) * settle);
                Rotate(CreatureBone.LeftArm, arm, -10 * lift * settle, -12 * lift * settle);
                Rotate(CreatureBone.RightArm, arm, 10 * lift * settle, 12 * lift * settle);
                Rotate(CreatureBone.LeftForearm, elbow);
                Rotate(CreatureBone.RightForearm, elbow);
                Rotate(CreatureBone.LeftHand, -14 * lift * (1 - toss) * settle);
                Rotate(CreatureBone.RightHand, -14 * lift * (1 - toss) * settle);
                bones[0].localPosition += new Vector3(0, (.06f * lift - .10f * toss) * settle, .12f * toss * settle);
            }
            else if (kind == CreatureKind.DeerBoss && (state == ForestEnemy.State.DashWarning || state == ForestEnemy.State.Dash
                || state == ForestEnemy.State.GroundSmash || state == ForestEnemy.State.SmashRecovery))
            {
                SmashPose(state, p);
            }
            else if (state == ForestEnemy.State.Dead)
            {
                float fall = Smooth(0, .85f, p);
                Rotate(CreatureBone.Hips, kind == CreatureKind.Wolf ? 0 : -18 * fall, 0, 82 * fall);
                bones[0].localPosition += new Vector3(.15f * fall, -restPositions[0].y * .73f * fall, 0);
                Rotate(CreatureBone.Spine, -16 * fall);
                Rotate(CreatureBone.LeftThigh, 28 * fall); Rotate(CreatureBone.RightThigh, -23 * fall);
                Rotate(CreatureBone.LeftArm, -30 * fall); Rotate(CreatureBone.RightArm, 26 * fall);
                Rotate(CreatureBone.Head, 18 * fall); Rotate(CreatureBone.Jaw, 9 * fall);
            }
            if (kind == CreatureKind.DeerBoss) ApplyBossRig(state,p);
            if (state != ForestEnemy.State.Dead && state != ForestEnemy.State.GroundSmash && state != ForestEnemy.State.Dash && recoil > 0)
            {
                bones[(int)CreatureBone.Spine].localRotation *= Quaternion.Euler(-12 * recoil, 0, -recoilDirection.x * 9 * recoil);
                bones[(int)CreatureBone.Head].localRotation *= Quaternion.Euler(-9 * recoil, 0, 4 * recoil);
            }
            if (state != ForestEnemy.State.Dead && !(kind == CreatureKind.DeerBoss && state == ForestEnemy.State.Dash) && ForestRound.Active != null)
            {
                GroundFoot(12); GroundFoot(15);
                if (kind == CreatureKind.Wolf) { GroundFoot(6); GroundFoot(9); }
            }
            if(kind==CreatureKind.DeerBoss) { FinishBossContacts(state,p); ApplyBossCorrectives(); }
        }
        void PlantFoot(int first, Vector3 localOffset)
        {
            Vector3 target = transform.TransformPoint(localOffset);
            target.y = ForestRound.Active != null ? ForestRound.Active.Landscape.Height(target.x,target.z)+height*.035f*transform.lossyScale.y : transform.position.y+height*.035f*transform.lossyScale.y;
            SolveLimb(first,target,transform.forward);
            bones[first+2].rotation=transform.rotation;
        }
        void SolveLimb(int first, Vector3 target, Vector3 bend)
        {
            Transform upper=bones[first], lower=bones[first+1], end=bones[first+2];
            float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,end.position);
            Vector3 direction=target-upper.position;
            float length=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);direction.Normalize();
            Vector3 pole=Vector3.ProjectOnPlane(bend,direction).normalized;
            float along=(a*a+length*length-b*b)/(2*length);
            Vector3 joint=upper.position+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,joint-upper.position)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation;
        }
        void GroundFoot(int first)
        {
            Transform upper=bones[first], lower=bones[first+1], foot=bones[first+2];
            Vector3 target=foot.position;
            float ground=ForestRound.Active.Landscape.Height(target.x,target.z)+height*.035f*transform.lossyScale.y;
            if(target.y>=ground)return;
            target.y=Mathf.Min(ground,target.y+height*.16f);
            float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,foot.position);
            Vector3 direction=target-upper.position;float length=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
            direction.Normalize();
            Vector3 pole=Vector3.ProjectOnPlane(lower.position-upper.position,direction);
            if(pole.sqrMagnitude<.00001f)pole=Vector3.ProjectOnPlane(transform.forward,direction);
            float along=(a*a+length*length-b*b)/(2*length);
            Vector3 knee=upper.position+direction*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,knee-upper.position)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(foot.position-lower.position,target-lower.position)*lower.rotation;
        }
        void WolfGait(ref float bob)
        {
            float a = Mathf.Sin(gait), b = Mathf.Sin(gait + 2.3f);
            Leg(CreatureBone.LeftArm, CreatureBone.LeftForearm, a, 30);
            Leg(CreatureBone.RightArm, CreatureBone.RightForearm, -a, 30);
            Leg(CreatureBone.LeftThigh, CreatureBone.LeftShin, -b, 29);
            Leg(CreatureBone.RightThigh, CreatureBone.RightShin, b, 29);
            Rotate(CreatureBone.Spine, Mathf.Sin(gait * 2) * 3 * moving);
            Rotate(CreatureBone.Head, -Mathf.Sin(gait * 2) * 3 * moving);
            Rotate(CreatureBone.Jaw, -13 + Mathf.Sin(breath * 3) * 2);
            Rotate(CreatureBone.Tail, 0, Mathf.Sin(gait * .5f + breath) * (5 + 5 * moving));
            bob += Mathf.Cos(gait * 2) * .027f * moving;
        }
        void BipedGait(ref float bob)
        {
            float a = Mathf.Sin(gait);
            Leg(CreatureBone.LeftThigh, CreatureBone.LeftShin, a, 25);
            Leg(CreatureBone.RightThigh, CreatureBone.RightShin, -a, 25);
            Rotate(CreatureBone.LeftArm, -a * 10 * moving); Rotate(CreatureBone.RightArm, a * 10 * moving);
            Rotate(CreatureBone.Spine, 2 * moving, a * 4 * moving);
            Rotate(CreatureBone.Head, 0, -a * 3 * moving);
            bob += Mathf.Cos(gait * 2) * .018f * height * moving;
        }
        void Leg(CreatureBone upper, CreatureBone lower, float cycle, float amplitude)
        {
            Rotate(upper, cycle * amplitude * moving);
            Rotate(lower, -Mathf.Max(0, cycle) * amplitude * .85f * moving);
        }
        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    }
}
