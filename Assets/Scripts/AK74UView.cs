using UnityEngine;

namespace ForestSurvival
{
    // Sample the authored gun/hand rig together: never apply survivor IK to these bones.
    public sealed class AK74UView : MonoBehaviour
    {
        public AnimationClip idle, shoot, reload;
        public Transform muzzle;
        float idleTime, shotTime = -1;
        public void OnShot() { shotTime = 0; }
        public void Pose(float dt, bool reloading, float progress)
        {
            idleTime += dt;
            if (shotTime >= 0) shotTime += dt;
            AnimationClip clip = reloading ? reload : shotTime >= 0 && shotTime < shoot.length ? shoot : idle;
            float time = reloading ? Mathf.Clamp01(progress) * clip.length : clip == shoot ? shotTime : idleTime % clip.length;
            clip.SampleAnimation(gameObject, time);
        }
        public void ResetPose() { shotTime = -1; idleTime = 0; Pose(0, false, 0); }
    }
}
