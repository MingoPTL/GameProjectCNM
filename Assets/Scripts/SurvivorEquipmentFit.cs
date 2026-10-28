using UnityEngine;

namespace ForestSurvival
{
    // Model-specific third-person fit; authored first-person weapon rigs keep their own calibration.
    public sealed class SurvivorEquipmentFit : MonoBehaviour
    {
        public Vector3 rifleOffset;
        public Vector3 pistolOffset;
        public Vector3 toolOffset;
        public float elbowWidth = .7f;
        public float crouchDrop = .55f;
        public bool keepGripOutsideBody;
        public Vector3 thirdPersonCameraOffset;
        public float shoulderForwardAngle;
        public float upwardAimCameraShift;
        public float worldWeaponScale = 1;

        public Vector3 Offset(int equipment) => equipment == 0 ? rifleOffset : equipment == 1 ? pistolOffset : toolOffset;
    }
}
