using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    // Layer a crouch over the imported walk/idle animation before arm IK.
    public sealed class SurvivorCrouchPose
    {
        readonly Transform space, hips, spine;
        readonly Transform[] bones;
        readonly Quaternion[] rotations;
        readonly float hipDrop = .55f;
        Vector3 hipPosition;
        bool applied;
        public SurvivorCrouchPose(Transform model, Transform space)
        {
            this.space = space;
            var all = model.GetComponentsInChildren<Transform>(true);
            hips = all.FirstOrDefault(t => t.name == "hips");
            spine = all.FirstOrDefault(t => t.name == "spine");
            string[] names = { "thigh_L", "leg_L", "foot_L", "thigh_R", "leg_R", "foot_R" };
            bones = names.Select(n => all.FirstOrDefault(t => t.name == n)).ToArray();
            rotations = new Quaternion[8];
            if (bones.All(t => t != null))
            {
                float leftLength = Vector3.Distance(bones[0].position, bones[1].position) + Vector3.Distance(bones[1].position, bones[2].position);
                float rightLength = Vector3.Distance(bones[3].position, bones[4].position) + Vector3.Distance(bones[4].position, bones[5].position);
                // Short-legged skins cannot lower their hips as far as the soldier without inverting the knees.
                hipDrop = Mathf.Min(.55f, Mathf.Min(leftLength, rightLength) * .75f);
            }
        }
        public void Restore()
        {
            if (!applied) return;
            hips.localPosition = hipPosition; hips.localRotation = rotations[6]; spine.localRotation = rotations[7];
            for (int i=0;i<6;i++) bones[i].localRotation = rotations[i];
            applied = false;
        }
        public void Apply(float amount)
        {
            if (amount <= 0 || hips == null || spine == null || bones.Any(t => t == null)) return;
            hipPosition = hips.localPosition; rotations[6] = hips.localRotation; rotations[7] = spine.localRotation;
            for (int i=0;i<6;i++) rotations[i] = bones[i].localRotation;
            Vector3 left = bones[2].position, right = bones[5].position;
            Quaternion leftRotation = bones[2].rotation, rightRotation = bones[5].rotation;
            hips.position -= (Vector3.up * hipDrop + space.forward * .1f) * amount;
            spine.rotation = Quaternion.AngleAxis(15 * amount, space.right) * spine.rotation;
            Leg(0,left,leftRotation); Leg(3,right,rightRotation);
            applied = true;
        }
        void Leg(int index, Vector3 target, Quaternion footRotation)
        {
            Transform upper=bones[index], lower=bones[index+1], foot=bones[index+2];
            Vector3 start=upper.position;
            float a=Vector3.Distance(start,lower.position), b=Vector3.Distance(lower.position,foot.position);
            Vector3 delta=target-start;
            float distance=Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.001f,a+b-.001f);
            Vector3 direction=delta.normalized;
            Vector3 bend=Vector3.ProjectOnPlane(space.forward,direction).normalized;
            float along=(a*a-b*b+distance*distance)/(2*distance);
            Vector3 knee=start+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-start,knee-start)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(foot.position-lower.position,target-lower.position)*lower.rotation;
            foot.rotation=footRotation;
        }
    }
}
