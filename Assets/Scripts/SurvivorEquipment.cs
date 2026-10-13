using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Lightweight arm IK and weapon motion for the survivor's custom generic rig.</summary>
    public sealed class SurvivorEquipment : MonoBehaviour
    {
        public static readonly Vector3 RifleSupport = new Vector3(-.13f, .02f, .23f);
        public static readonly Vector3 RifleGrip = new Vector3(.025f, -.025f, -.02f);
        Survivor player;
        Transform worldGun, worldLamp, viewGun, viewLamp, viewArms, flash;
        Transform worldRifle;
        AK74UView rifleView;
        bool previousRifle;
        Arm worldRight, worldLeft, viewRight, viewLeft;
        float recoil, flashTime, motionTime, aim;
        Material flashMaterial;
        SkinnedMeshRenderer[] handMeshes;
        public Vector3 MuzzlePosition => player.RifleSelected
            ? (player.FirstPerson ? rifleView.muzzle.position : worldRifle.Find("Muzzle").position)
            : (player.FirstPerson ? viewGun : worldGun).Find("Muzzle").position;

        sealed class Arm
        {
            readonly Transform upper, lower, hand, space;
            readonly Quaternion upperRest, lowerRest, handRest;
            readonly Vector3 handDirection;
            readonly Quaternion palmToHand;
            readonly bool leftHand;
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
                Transform[] bones = model.GetComponentsInChildren<Transform>(true);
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
                upper.localRotation = upperRest; lower.localRotation = lowerRest;
                Vector3 start = upper.position;
                float a = Vector3.Distance(start, lower.position), b = Vector3.Distance(lower.position, hand.position);
                Vector3 delta = target - start;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b) + .001f, a+b-.002f);
                Vector3 direction = delta.normalized;
                Vector3 pole = space.TransformDirection(new Vector3(side * .7f, -.8f, -.2f));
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
            // Initialize the authored idle pose before caching bone axes; FBX preview poses can be mid-stride.
            var bodyAnimator = model.GetComponentInChildren<Animator>();
            if (bodyAnimator != null && bodyAnimator.runtimeAnimatorController != null) { bodyAnimator.Rebind(); bodyAnimator.Update(0); }
            worldGun = Spawn("Pistol", transform); worldLamp = Spawn("Flashlight", transform);
            viewArms = Spawn("FirstPersonArms", owner.view.transform);
            viewArms.localPosition = new Vector3(0, -1.65f, -.08f);
            viewGun = Spawn("Pistol", owner.view.transform); viewLamp = Spawn("Flashlight", owner.view.transform);
            worldRifle = Spawn("AK74UWorld", transform);
            rifleView = Spawn("AK74UView", owner.view.transform).GetComponent<AK74UView>();
            worldRight = new Arm(model.transform, "R", transform); worldLeft = new Arm(model.transform, "L", transform);
            viewRight = new Arm(viewArms, "R", owner.view.transform); viewLeft = new Arm(viewArms, "L", owner.view.transform);
            handMeshes = model.GetComponentsInChildren<SkinnedMeshRenderer>().Concat(viewArms.GetComponentsInChildren<SkinnedMeshRenderer>()).ToArray();
            GameObject burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            burst.name = "Muzzle flash"; burst.layer = 2;
            Collider c = burst.GetComponent<Collider>(); c.enabled = false; Release(c);
            flash = burst.transform; flash.SetParent(transform, false); flash.localScale = new Vector3(.035f, .035f, .09f);
            flashMaterial = new Material(Shader.Find("Standard")); flashMaterial.color = new Color(1, .65f, .15f);
            flashMaterial.EnableKeyword("_EMISSION"); flashMaterial.SetColor("_EmissionColor", new Color(5, 2, .3f));
            burst.GetComponent<Renderer>().sharedMaterial = flashMaterial;
            burst.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            burst.SetActive(false);
            UpdatePose(0, false, false, 0, 0);
        }

        static Transform Spawn(string name, Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Equipment/" + name);
            if (prefab == null) throw new System.InvalidOperationException("Equipment prefab missing: " + name);
            Transform result = Instantiate(prefab, parent, false).transform;
            result.name = name;
            foreach (Transform t in result.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            return result;
        }

        public void OnShot() { recoil = 1; flashTime = .045f; if (player.RifleSelected) rifleView.OnShot(); }

        public void Tick(float dt)
        {
            aim = Mathf.MoveTowards(aim, player.IsAiming ? 1 : 0, dt * 7);
            float speed = player.GetComponent<CharacterController>().velocity.magnitude;
            motionTime += dt * Mathf.Lerp(2, 10, Mathf.Clamp01(speed / 4));
            recoil = Mathf.MoveTowards(recoil, 0, dt * 8);
            flashTime = Mathf.Max(0, flashTime - dt);
            if (previousRifle != player.RifleSelected) { rifleView.ResetPose(); previousRifle = player.RifleSelected; }
            if (player.RifleSelected) rifleView.Pose(dt, player.Reloading, player.ReloadProgress);
            UpdatePose(aim, player.FirstPerson, player.Reloading, player.ReloadProgress, Mathf.Clamp01(speed / 4));
        }

        // Explicit inputs also let the editor validate and render every pose without simulating mouse input.
        public void UpdatePose(float aiming, bool firstPerson, bool reloading, float reloadProgress, float moving)
        {
            bool gun = player.GunEquipped, lamp = player.hasLight && player.flashlight.enabled;
            foreach (var skin in handMeshes)
                for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                    if (skin.sharedMesh.GetBlendShapeName(i).Contains("Grip.")) skin.SetBlendShapeWeight(i, gun || lamp ? 100 : 0);
            bool rifle = player.RifleSelected && gun;
            viewArms.gameObject.SetActive(firstPerson && !rifle);
            viewGun.gameObject.SetActive(firstPerson && gun && !rifle); worldGun.gameObject.SetActive(!firstPerson && gun && !rifle);
            rifleView.gameObject.SetActive(firstPerson && rifle); worldRifle.gameObject.SetActive(!firstPerson && rifle);
            viewLamp.gameObject.SetActive(firstPerson && lamp); worldLamp.gameObject.SetActive(!firstPerson && player.hasLight);
            float reload = reloading ? Mathf.Sin(reloadProgress * Mathf.PI) : 0;
            float bob = Mathf.Sin(motionTime) * .008f * (1-aiming) * moving;
            // Orbiting the camera must not twist the flashlight arm around the body.
            Quaternion direction = !firstPerson && !gun ? player.BodyLookRotation : player.view.transform.rotation;
            Quaternion gunRotation = direction * Quaternion.Euler(-recoil * 9 - reload * 25, reload * -15, reload * -30);
            Vector3 viewPosition = Vector3.Lerp(new Vector3(.17f, -.15f, .34f), new Vector3(0, -.08f, .34f), aiming);
            viewPosition += new Vector3(reload * .05f, bob - reload * .14f, -recoil * .035f);
            viewGun.SetPositionAndRotation(player.view.transform.TransformPoint(viewPosition), gunRotation);
            Vector3 shoulderAnchor = transform.position + Vector3.up * (1.43f - .55f * player.CrouchAmount);
            Vector3 gunPosition = shoulderAnchor + direction * Vector3.Lerp(new Vector3(.22f, -.07f + bob, .36f), new Vector3(.12f, .045f, .41f), aiming);
            gunPosition += direction * new Vector3(reload*.04f, -reload*.16f, -recoil*.035f);
            worldGun.SetPositionAndRotation(gunPosition, gunRotation);
            // Keep the rifle close enough for both survivor arms to reach its grip sockets.
            Vector3 riflePosition = Vector3.Lerp(new Vector3(.20f, -.20f, .10f), new Vector3(.20f, -.08f, .11f), aiming);
            riflePosition.y += bob - reload * .10f;
            worldRifle.SetPositionAndRotation(shoulderAnchor + direction * riflePosition, gunRotation);
            rifleView.transform.localPosition = Vector3.Lerp(new Vector3(0, -1.65f, .06f), new Vector3(-.0674f, -1.58f, .06f), aiming);
            rifleView.transform.localRotation = Quaternion.identity;
            if (rifle) rifleView.Pose(0, reloading, reloadProgress);
            viewLamp.SetPositionAndRotation(player.view.transform.TransformPoint(new Vector3(-.18f, -.10f + bob, .34f)), direction);
            worldLamp.SetPositionAndRotation(lamp ? shoulderAnchor + direction * new Vector3(-.23f, -.12f + bob, .31f)
                : transform.TransformPoint(new Vector3(-.18f, .93f - .55f * player.CrouchAmount, .035f)), lamp ? direction : transform.rotation);
            Transform activeGun = rifle ? (firstPerson ? rifleView.transform : worldRifle) : firstPerson ? viewGun : worldGun;
            Transform activeLamp = firstPerson ? viewLamp : worldLamp;
            Arm right = firstPerson ? viewRight : worldRight, left = firstPerson ? viewLeft : worldLeft;
            if (gun && !(rifle && firstPerson)) right.Pose(rifle ? activeGun.TransformPoint(RifleGrip) : activeGun.position, gunRotation, 1, rifle);
            else if (firstPerson && !rifle) right.Pose(player.view.transform.TransformPoint(new Vector3(.32f, -.55f, .10f)), transform.rotation, 1);
            Vector3 support = activeGun.TransformPoint(rifle ? RifleSupport : new Vector3(-.055f, -.025f - reload*.12f, .025f));
            if (!(rifle && firstPerson) && (lamp || gun || firstPerson)) left.Pose(lamp && !rifle ? activeLamp.position : gun ? support : firstPerson ? player.view.transform.TransformPoint(new Vector3(-.32f, -.55f, .1f)) : transform.TransformPoint(new Vector3(-.25f, 1.02f, .1f)), lamp && !rifle ? direction : gunRotation, -1, rifle);
            // On a two-handed rifle, mount the light alongside the fore-end instead of pulling a hand away.
            if (rifle)
                activeLamp.SetPositionAndRotation((firstPerson ? rifleView.muzzle.position : worldRifle.Find("Muzzle").position) + direction * new Vector3(-.07f, -.04f, -.12f), direction);
            Transform lens = activeLamp.Find("Lens");
            player.flashlight.transform.SetPositionAndRotation(lens.position, direction);
            flash.gameObject.SetActive(gun && flashTime > 0);
            flash.SetPositionAndRotation(rifle && firstPerson ? rifleView.muzzle.position : activeGun.Find("Muzzle").position, gunRotation);
        }

        void OnDestroy()
        {
            if (flashMaterial != null) Release(flashMaterial);
            if (viewArms != null) Release(viewArms.gameObject);
            if (viewGun != null) Release(viewGun.gameObject);
            if (viewLamp != null) Release(viewLamp.gameObject);
            if (rifleView != null) Release(rifleView.gameObject);
        }

        static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
    }
}


