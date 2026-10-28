using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Authored FPS rigs and survivor arm IK for third-person equipment.</summary>
    public sealed class SurvivorEquipment : MonoBehaviour
    {
        Survivor player;
        Transform worldLamp, viewLamp, viewArms;
        MuzzleFlashEffect muzzleFlash;
        DeflectImpactEffect deflectEffect;
        bool pendingDeflect;
        Arm worldRight, worldLeft, viewRight, viewLeft;
        BurnerEquipment burner;
        SurvivorEquipmentFit fit;
        FirstPersonArmStyle emptyHandStyle;
        BurnerModel strongmanBareHands;
        Renderer[] originalBareHands;
        bool strongmanSkin;
        float aim;
        public Vector3 MuzzlePosition => burner.MuzzlePosition;
        public Vector3 ThirdPersonCameraOffset
        {
            get
            {
                if (fit == null) return Vector3.zero;
                float up = player != null && player.GunEquipped && !player.Healing
                    ? Mathf.Clamp01((player.BodyLookRotation * Vector3.forward).y / .85f) : 0;
                return fit.thirdPersonCameraOffset + Vector3.right * (fit.upwardAimCameraShift * up);
            }
        }
        public void OnKnifeDrawSkipped() { burner.SkipKnifeDraw(); }
        sealed class Arm
        {
            readonly Transform upper, lower, hand, space;
            readonly Quaternion upperRest, lowerRest, handRest;
            readonly Vector3 handDirection;
            readonly Quaternion palmToHand;
            readonly bool leftHand;
            readonly float elbowWidth;
            readonly Transform clavicle;
            readonly Quaternion clavicleRest;
            readonly float shoulderForwardAngle;
            readonly Finger[] fingers;
            sealed class Finger
            {
                public Transform bone;
                public Quaternion rest;
                public Vector3 axis;
                public float curl;
            }
            public Arm(Transform model, string suffix, Transform space)
            {
                this.space = space;
                var fit = model.GetComponent<SurvivorEquipmentFit>();
                elbowWidth = fit != null ? fit.elbowWidth : .7f;
                shoulderForwardAngle = fit != null ? fit.shoulderForwardAngle : 0;
                Transform[] bones = model.GetComponentsInChildren<Transform>(true);
                clavicle = bones.FirstOrDefault(t => t.name == "clavicle_" + suffix);
                if (clavicle != null) clavicleRest = clavicle.localRotation;
                upper = bones.FirstOrDefault(t => t.name == "UpperArm." + suffix || t.name == "up_arm_" + suffix);
                lower = bones.FirstOrDefault(t => t.name == "LowerArm." + suffix || t.name == "low_arm_" + suffix);
                hand = bones.FirstOrDefault(t => t.name == "Hand." + suffix || t.name == "hand_" + suffix);
                if (upper == null || lower == null || hand == null) return;
                upperRest = upper.localRotation; lowerRest = lower.localRotation;
                handRest = Quaternion.Inverse(space.rotation) * hand.rotation;
                handDirection = space.InverseTransformDirection(hand.position - lower.position).normalized;
                leftHand = suffix == "L";
                Transform index = bones.FirstOrDefault(t => t.name == "index_" + suffix);
                Transform knuckles = bones.FirstOrDefault(t => t.name == "fingers_" + suffix);
                if (index != null && knuckles != null)
                {
                    Vector3 forward = ((index.position + knuckles.position) * .5f - hand.position).normalized;
                    Vector3 palm = Vector3.Cross(forward, knuckles.position - index.position).normalized * (leftHand ? -1 : 1);
                    palmToHand = Quaternion.Inverse(Quaternion.LookRotation(space.InverseTransformDirection(palm), space.InverseTransformDirection(forward))) * handRest;
                    fingers = bones.Where(t => t.name.StartsWith("fingers_" + suffix) || t.name.StartsWith("index_" + suffix) || t.name.StartsWith("thumb_" + suffix))
                        .Select(t =>
                        {
                            Vector3 longitudinal = t.childCount > 0 ? (t.GetChild(0).position - t.position).normalized : t.up;
                            int joint = t.name.EndsWith(".002") ? 2 : t.name.EndsWith(".001") ? 1 : 0;
                            return new Finger { bone = t, rest = t.localRotation,
                                axis = t.InverseTransformDirection(Vector3.Cross(longitudinal, palm).normalized),
                                curl = t.name.StartsWith("thumb") ? (joint == 0 ? 12 : 25) : joint == 0 ? 48 : joint == 1 ? 68 : 42 };
                        }).ToArray();
                }
            }
            public void Pose(Vector3 target, Quaternion orientation, float side, bool rifleGrip = false)
            {
                if (upper == null || lower == null || hand == null) return;
                if (clavicle != null && shoulderForwardAngle > 0)
                {
                    clavicle.localRotation = clavicleRest;
                    clavicle.rotation = Quaternion.AngleAxis(-side * shoulderForwardAngle, space.up) * clavicle.rotation;
                }
                upper.localRotation = upperRest; lower.localRotation = lowerRest;
                Vector3 start = upper.position;
                float a = Vector3.Distance(start, lower.position), b = Vector3.Distance(lower.position, hand.position);
                Vector3 delta = target - start;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b) + .001f, a+b-.002f);
                Vector3 direction = delta.normalized;
                Vector3 pole = space.TransformDirection(new Vector3(side * elbowWidth, -.8f, -.2f));
                Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
                float along = (a*a - b*b + distance*distance) / (2 * distance);
                Vector3 elbow = start + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, a*a-along*along));
                upper.rotation = Quaternion.FromToRotation(lower.position-start, elbow-start) * upper.rotation;
                lower.rotation = Quaternion.FromToRotation(hand.position-lower.position, target-lower.position) * lower.rotation;
                hand.rotation = rifleGrip && fingers != null
                    ? orientation * Quaternion.LookRotation(leftHand ? Vector3.up : Vector3.left, leftHand ? Vector3.right : Vector3.forward) * palmToHand
                    : orientation * Quaternion.FromToRotation(handDirection, Vector3.down) * handRest;
                if (fingers != null)
                    foreach (var finger in fingers)
                        finger.bone.localRotation = finger.rest * Quaternion.AngleAxis(rifleGrip ? finger.curl : 0, finger.axis);
            }
        }


        public void Initialize(Survivor owner, GameObject model)
        {
            player = owner;
            BindModel(model);
            worldLamp = Spawn("Flashlight", transform); viewLamp = Spawn("Flashlight", owner.view.transform);
            viewArms = Spawn("FirstPersonArms", owner.view.transform);
            viewArms.localPosition = new Vector3(0, -1.65f, -.08f);
            emptyHandStyle = new FirstPersonArmStyle(viewArms.GetComponentsInChildren<Renderer>(true));
            originalBareHands = viewArms.GetComponentsInChildren<Renderer>(true);
            viewRight = new Arm(viewArms, "R", owner.view.transform); viewLeft = new Arm(viewArms, "L", owner.view.transform);
            muzzleFlash = MuzzleFlashEffect.Create(transform);
            deflectEffect = DeflectImpactEffect.Create(transform);
            burner = new BurnerEquipment(owner);
            UpdatePose(0, false, false, 0, 0);
        }
        public void BindModel(GameObject model)
        {
            fit = model.GetComponent<SurvivorEquipmentFit>();
            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null) { animator.Rebind(); animator.Update(0); }
            worldRight = new Arm(model.transform, "R", transform); worldLeft = new Arm(model.transform, "L", transform);
        }
        public void SetFirstPersonSkin(string skinId)
        {
            bool venom = skinId == "venom";
            emptyHandStyle?.SetVenom(venom);
            burner?.SetVenomArms(venom);
            strongmanSkin = skinId == "strongman";
            burner?.SetStrongmanArms(strongmanSkin);
            if (strongmanSkin && strongmanBareHands == null)
            {
                strongmanBareHands = BurnerModel.Create("AKM", viewArms);
                strongmanBareHands.name = "Strongman bare hands";
                strongmanBareHands.transform.localPosition = new Vector3(0, 1.65f, .08f);
                strongmanBareHands.SetStrongmanArms(true); strongmanBareHands.ShowHandsOnly();
            }
            foreach (var surface in originalBareHands) surface.enabled = !strongmanSkin;
            if (strongmanBareHands != null) strongmanBareHands.gameObject.SetActive(strongmanSkin);
        }
        static Transform Spawn(string name, Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Equipment/" + name);
            if (prefab == null) throw new System.InvalidOperationException("Equipment prefab missing: " + name);
            var instance = Instantiate(prefab, parent, false).transform; instance.name = name;
            foreach (var child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            return instance;
        }
        public void OnShot()
        {
            burner.OnShot();
            muzzleFlash.Fire(burner.MuzzlePosition, burner.MuzzleForward, player.RifleSelected);
        }
        public void OnDeflect()
        {
            pendingDeflect = true;
        }
        public void Tick(float dt)
        {
            aim = Mathf.MoveTowards(aim, player.IsAiming ? 1 : 0, dt * 7);
            burner.Tick(dt);
            UpdatePose(aim, player.FirstPerson, player.Reloading, player.ReloadProgress, 0);
            if (pendingDeflect)
            {
                pendingDeflect = false;
                if (player.KnifeDeflecting) deflectEffect.Play(burner.BladeTip, player.BodyLookRotation * Vector3.forward);
            }
        }
        public void UpdatePose(float aiming, bool firstPerson, bool reloading, float reloadProgress, float moving)
        {
            burner.Pose(aiming, firstPerson, reloading, reloadProgress, fit);
            bool equipped = player.GunEquipped || player.KnifeEquipped || player.Healing;
            bool on = player.hasLight && player.flashlight.enabled;
            Quaternion look = player.BodyLookRotation;
            viewArms.gameObject.SetActive(firstPerson && !equipped);
            viewLamp.gameObject.SetActive(firstPerson && on); worldLamp.gameObject.SetActive(!firstPerson && player.hasLight);
            viewLamp.SetPositionAndRotation(player.GunEquipped && !player.Healing ? burner.MuzzlePosition + look * new Vector3(-.07f,-.04f,-.12f)
                : player.view.transform.TransformPoint(new Vector3(-.24f,-.35f,.18f)), look);
            worldLamp.SetPositionAndRotation(on ? player.transform.position + Vector3.up * (1.35f-player.CrouchAmount*.55f) + look * new Vector3(-.24f,-.1f,.25f)
                : player.transform.TransformPoint(new Vector3(-.18f,.93f-player.CrouchAmount*.55f,.035f)), on ? look : player.transform.rotation);
            if (!firstPerson && equipped)
            {
                worldRight.Pose(burner.RightHand, burner.HandRotation, 1, burner.RifleGrip);
                worldLeft.Pose(burner.LeftHand, burner.HandRotation, -1, burner.RifleGrip);
            }
            else if (firstPerson && !equipped)
            {
                if (strongmanSkin && strongmanBareHands != null)
                    strongmanBareHands.PoseBareHands(player.view.transform.TransformPoint(new Vector3(.27f, -.25f, .5f)),
                        on ? viewLamp.position : player.view.transform.TransformPoint(new Vector3(-.27f, -.25f, .5f)));
                viewRight.Pose(player.view.transform.TransformPoint(new Vector3(.32f,-.55f,.1f)), look, 1);
                viewLeft.Pose(on ? viewLamp.position : player.view.transform.TransformPoint(new Vector3(-.32f,-.55f,.1f)), look, -1);
            }
            else if (on) worldLeft.Pose(worldLamp.position, look, -1);
            Transform lens = (firstPerson ? viewLamp : worldLamp).Find("Lens");
            player.flashlight.transform.SetPositionAndRotation(lens.position, look);
            // Follow the sampled barrel, including recoil, after Pose has updated the weapon.
            muzzleFlash.Follow(burner.MuzzlePosition, burner.MuzzleForward);
            if (!player.GunEquipped || player.Healing) muzzleFlash.Hide();
        }
        void OnDestroy()
        {
            emptyHandStyle?.Dispose();
            if (burner != null) burner.Dispose();
            if (muzzleFlash != null) Release(muzzleFlash.gameObject);
            if (deflectEffect != null) Release(deflectEffect.gameObject);
            if (viewArms != null) Release(viewArms.gameObject);
            if (viewLamp != null) Release(viewLamp.gameObject);
        }
        static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
    }
}

