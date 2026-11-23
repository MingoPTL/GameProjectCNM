using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Authored FPS rigs and survivor arm IK for third-person equipment.</summary>
    public sealed class SurvivorEquipment : MonoBehaviour
    {
        Survivor player;
        Transform viewArms;
        FlashlightVisual worldLamp, viewLamp;
        MuzzleFlashEffect muzzleFlash;
        DeflectImpactEffect deflectEffect;
        bool pendingDeflect;
        Arm worldRight, worldLeft;
        BurnerEquipment burner;
        SurvivorEquipmentFit fit;
        BurnerModel bareHands;
        CharacterController motor;
        float aim, stridePhase, strideWeight, sprintWeight, breathPhase, flashlightRaise, flashlightMount;
        int mountWeapon = -1;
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

        sealed class FlashlightVisual
        {
            public Transform Root { get; }
            public Transform Lens { get; }
            readonly Vector3 grip;

            public FlashlightVisual(Transform parent)
            {
                var prefab = Resources.Load<GameObject>("Salvage/FlashlightPickup") ?? Resources.Load<GameObject>("Equipment/Flashlight");
                if (prefab == null) throw new System.InvalidOperationException("Flashlight prefab missing.");
                Root = Instantiate(prefab, parent, false).transform;
                Root.name = "Flashlight";
                foreach (Transform part in Root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 2;
                var lod = Root.GetComponent<LODGroup>();
                if (lod != null) lod.ForceLOD(0);
                Lens = Root.Find("Lens") ?? Root;
                Transform anchor = Root.Find("Grip");
                grip = anchor != null ? anchor.localPosition : Vector3.zero;
            }

            public void Place(Vector3 hand, Quaternion rotation)
            {
                Root.SetPositionAndRotation(hand - rotation * grip, rotation);
            }
        }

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
            public Vector3 WristPosition => hand != null ? hand.position : space.position;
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
            public void Pose(Vector3 target, Quaternion orientation, float side, bool rifleGrip = false, bool lightGrip = false, bool fist = false)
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
                hand.rotation = lightGrip && fingers != null
                    ? orientation * Quaternion.LookRotation(Vector3.right, new Vector3(0, .92f, .39f)) * palmToHand
                    : fist && fingers != null
                    ? orientation * Quaternion.LookRotation(new Vector3(-side * .58f, -.82f, 0), Vector3.forward) * palmToHand
                    : rifleGrip && fingers != null
                    ? orientation * Quaternion.LookRotation(leftHand ? Vector3.up : Vector3.left, leftHand ? Vector3.right : Vector3.forward) * palmToHand
                    : orientation * Quaternion.FromToRotation(handDirection, fist ? Vector3.forward : Vector3.down) * handRest;
                if (fingers != null)
                    foreach (var finger in fingers)
                        finger.bone.localRotation = finger.rest * Quaternion.AngleAxis(lightGrip ? finger.curl * .88f : fist || rifleGrip ? finger.curl : 0, finger.axis);
            }
        }


        public void Initialize(Survivor owner, GameObject model)
        {
            player = owner;
            motor = owner.GetComponent<CharacterController>();
            BindModel(model);
            worldLamp = new FlashlightVisual(transform);
            viewLamp = new FlashlightVisual(owner.view.transform);
            bareHands = BurnerModel.Create("AKM", owner.view.transform);
            bareHands.HideWeapon();
            viewArms = bareHands.transform;
            viewArms.name = "FirstPersonArms";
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
            bool strongman = skinId == "strongman";
            burner?.SetVenomArms(venom);
            burner?.SetStrongmanArms(strongman);
            bareHands?.SetVenomArms(venom);
            bareHands?.SetStrongmanArms(strongman);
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
            TickBareHands(dt);
            bool on = player.hasLight && player.flashlight.enabled;
            bool canCarry = !player.GunEquipped && !player.Healing && !(player.Punching && player.PunchLeft);
            flashlightRaise = canCarry ? Mathf.MoveTowards(flashlightRaise, on && !player.KnifeFlourishing ? 1 : 0, dt * 5.5f) : 0;
            int weapon = on && player.GunEquipped && !player.Healing ? (player.RifleSelected ? 0 : 1) : -1;
            if (weapon != mountWeapon || player.GunDrawing || (player.Reloading && flashlightMount < 1)) flashlightMount = 0;
            mountWeapon = weapon;
            if (weapon >= 0 && !player.GunDrawing && !player.Reloading) flashlightMount = Mathf.MoveTowards(flashlightMount, 1, dt / .48f);
            UpdatePose(aim, player.FirstPerson, player.Reloading, player.ReloadProgress, 0);
            if (pendingDeflect)
            {
                pendingDeflect = false;
                if (player.KnifeDeflecting) deflectEffect.Play(burner.BladeTip, player.BodyLookRotation * Vector3.forward);
            }
        }

        void TickBareHands(float dt)
        {
            // Let actual travel drive the stride; pushing into a wall leaves the arms at rest.
            Vector3 velocity = motor != null && motor.enabled && motor.isGrounded && !player.IsStunned
                ? motor.velocity : Vector3.zero;
            velocity.y = 0;
            float speed = velocity.magnitude;
            float blend = 1 - Mathf.Exp(-11f * dt);
            strideWeight = Mathf.Lerp(strideWeight, Mathf.InverseLerp(.12f, 4f, speed), blend);
            sprintWeight = Mathf.Lerp(sprintWeight, Mathf.InverseLerp(4.25f, 7f, speed), blend);
            const float cycle = 2 * Mathf.PI;
            float strideFrequency = Mathf.Lerp(1.09f, 1.56f, sprintWeight);
            stridePhase = Mathf.Repeat(stridePhase + cycle * strideFrequency * strideWeight * dt, cycle);
            breathPhase = Mathf.Repeat(breathPhase + cycle * .37f * dt, cycle);
        }

        Vector3 RelaxedHandTarget(float side)
        {
            float forwardSwing = Mathf.Sin(stridePhase) * strideWeight * side;
            float breath = Mathf.Sin(breathPhase) * .004f * (1 - strideWeight);
            float step = Mathf.Lerp(1f, .58f, player.CrouchAmount);
            return new Vector3(side * .285f, -.51f + breath + .060f * strideWeight + .072f * sprintWeight + forwardSwing * .078f * step,
                .36f + .042f * strideWeight + .058f * sprintWeight + Mathf.Lerp(.095f, .16f, sprintWeight) * forwardSwing * step);
        }

        static Vector3 PunchWrist(Vector3 rest, float progress, float side)
        {
            var windup = new Vector3(side * .34f, -.36f, .28f);
            var extended = new Vector3(side * .13f, -.225f, .72f);
            if (progress < .23f) return Vector3.Lerp(rest, windup, Mathf.SmoothStep(0, 1, progress / .23f));
            if (progress < .39f) return Vector3.Lerp(windup, extended, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.23f, .39f, progress)));
            return Vector3.Lerp(extended, rest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.39f, 1, progress)));
        }

        public void UpdatePose(float aiming, bool firstPerson, bool reloading, float reloadProgress, float moving)
        {
            burner.Pose(aiming, firstPerson, reloading, reloadProgress, fit);
            bool equipped = player.GunEquipped || player.KnifeEquipped || player.Healing;
            viewArms.gameObject.SetActive(firstPerson && !equipped);
            if (!firstPerson && equipped)
            {
                worldRight.Pose(burner.RightHand, burner.HandRotation, 1, burner.RifleGrip);
                worldLeft.Pose(burner.LeftHand, burner.HandRotation, -1, burner.RifleGrip);
            }
            else if (!firstPerson && player.Punching)
            {
                Quaternion look = player.BodyLookRotation;
                Vector3 eye = player.transform.position + Vector3.up * (1.59f - .60f * player.CrouchAmount);
                float side = player.PunchLeft ? -1 : 1;
                Arm arm = player.PunchLeft ? worldLeft : worldRight;
                Vector3 wrist = PunchWrist(new Vector3(side * .28f, -.55f, .18f), player.PunchProgress, side);
                arm.Pose(eye + look * (wrist + Vector3.back * .14f), look, side, fist: true);
            }

            PoseFlashlight(firstPerson, equipped);
            // Follow the sampled barrel, including recoil, after Pose has updated the weapon.
            muzzleFlash.Follow(burner.MuzzlePosition, burner.MuzzleForward);
            if (!player.GunEquipped || player.Healing) muzzleFlash.Hide();
        }

        void PoseFlashlight(bool firstPerson, bool equipped)
        {
            bool on = player.hasLight && player.flashlight.enabled;
            bool mounting = on && player.GunEquipped && !player.GunDrawing && !player.Healing && (!player.Reloading || flashlightMount >= 1);
            bool leftPunch = player.Punching && player.PunchLeft;
            float raised = player.GunEquipped || player.Healing || leftPunch ? 0 : Mathf.SmoothStep(0, 1, flashlightRaise);
            Transform camera = player.view.transform;
            Quaternion look = firstPerson ? camera.rotation : player.BodyLookRotation;
            FlashlightVisual lamp = firstPerson ? viewLamp : worldLamp;
            viewLamp.Root.gameObject.SetActive(firstPerson && (mounting || raised > 0));
            worldLamp.Root.gameObject.SetActive(!firstPerson && player.hasLight);

            float step = Mathf.Sin(stridePhase * 2) * strideWeight;
            Quaternion heldRotation = look * Quaternion.Euler(Mathf.Lerp(32f, step * 1.2f, raised),
                Mathf.Lerp(-17f, 1.5f, raised), Mathf.Lerp(-21f, -7f, raised));
            if (firstPerson && !equipped)
            {
                float punch = player.Punching ? player.PunchProgress : 1;
                float fist = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .24f, punch))
                    * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.71f, 1, punch)));
                Vector3 rightRest = RelaxedHandTarget(1);
                Vector3 right = camera.TransformPoint(leftPunch
                    ? Vector3.Lerp(rightRest, new Vector3(.28f, -.39f, .43f), fist)
                    : PunchWrist(rightRest, punch, 1));
                Vector3 heldWrist = new Vector3(-.30f, -.292f + step * .012f, .47f);
                Vector3 leftRest = RelaxedHandTarget(-1);
                Vector3 guard = leftPunch ? PunchWrist(leftRest, punch, -1)
                    : Vector3.Lerp(leftRest, new Vector3(-.28f, -.39f, .43f), fist);
                Vector3 left = camera.TransformPoint(Vector3.Lerp(guard, heldWrist, raised));
                bareHands.PoseBareHands(right, left, camera, Mathf.Lerp(.42f, .94f, strideWeight), raised, heldRotation,
                    leftPunch ? 0 : fist, leftPunch ? fist : 0);
                if (leftPunch) PlaceClippedFlashlight(lamp, look, on);
                else lamp.Place(bareHands.LeftFlashlightGrip, heldRotation);
            }
            else if (mounting)
            {
                Quaternion mountRotation = Quaternion.LookRotation(burner.MuzzleForward, look * Vector3.up);
                Vector3 offset = player.RifleSelected ? new Vector3(.077f, -.033f, -.155f) : new Vector3(0, -.070f, -.105f);
                Vector3 mount = burner.MuzzlePosition + mountRotation * offset;
                float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .76f, flashlightMount));
                float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.76f, 1, flashlightMount));
                Vector3 start = firstPerson ? camera.TransformPoint(new Vector3(-.24f, -.38f, .42f))
                    : player.transform.TransformPoint(new Vector3(-.26f, 1.06f - player.CrouchAmount * .55f, .23f));
                Vector3 grip = Vector3.Lerp(start, mount, travel) + look * Vector3.up * (Mathf.Sin(travel * Mathf.PI) * .055f);
                Quaternion rotation = Quaternion.Slerp(look * Quaternion.Euler(22f, -14f, -20f), mountRotation, travel);
                lamp.Place(grip, rotation);
                if (release < 1)
                {
                    Vector3 wrist = grip + rotation * new Vector3(-.025f, -.046f, -.038f);
                    if (firstPerson) burner.ActiveView.GuideLeftHand(wrist, camera, rotation, 1 - release);
                    else worldLeft.Pose(Vector3.Lerp(wrist, burner.LeftHand, release), rotation, -1, lightGrip: true);
                }
            }
            else if (player.KnifeEquipped && firstPerson && raised > 0)
            {
                Vector3 wrist = camera.TransformPoint(new Vector3(-.31f, -.30f + step * .012f, .47f));
                BurnerModel knife = burner.ActiveView;
                knife.GuideLeftHand(wrist, camera, heldRotation, raised);
                lamp.Place(knife.LeftFlashlightGrip, heldRotation);
            }
            else if ((!equipped || player.KnifeEquipped) && raised > 0)
            {
                Vector3 hip = player.transform.TransformPoint(new Vector3(-.24f, .91f - player.CrouchAmount * .55f, .11f));
                Vector3 wrist = player.transform.position + Vector3.up * (1.33f - player.CrouchAmount * .55f)
                    + look * new Vector3(-.30f, -.17f + step * .012f, .36f);
                worldLeft.Pose(Vector3.Lerp(hip, wrist, raised), heldRotation, -1, lightGrip: true);
                lamp.Place(worldLeft.WristPosition + heldRotation * new Vector3(.025f, .043f, .039f), heldRotation);
            }
            else
                PlaceClippedFlashlight(lamp, look, on);
            player.flashlight.transform.SetPositionAndRotation(lamp.Lens.position, lamp.Lens.rotation);
        }

        void PlaceClippedFlashlight(FlashlightVisual lamp, Quaternion look, bool on)
        {
            float height = (on ? 1.30f : .91f) - player.CrouchAmount * .55f;
            Vector3 clipped = player.transform.TransformPoint(new Vector3(-.22f, height, .13f));
            Quaternion rotation = on ? look : player.transform.rotation * Quaternion.Euler(75, 0, -8);
            lamp.Place(clipped, rotation);
        }
        void OnDestroy()
        {
            if (burner != null) burner.Dispose();
            if (muzzleFlash != null) Release(muzzleFlash.gameObject);
            if (deflectEffect != null) Release(deflectEffect.gameObject);
            if (viewArms != null) Release(viewArms.gameObject);
            if (viewLamp != null) Release(viewLamp.Root.gameObject);
        }
        static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
    }
}

