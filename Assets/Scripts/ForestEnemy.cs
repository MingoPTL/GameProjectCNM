using UnityEngine;
using System.Collections.Generic;

namespace ForestSurvival
{
    [RequireComponent(typeof(CharacterController))]
    public class ForestEnemy : MonoBehaviour
    {
        CharacterController motor;
        Survivor player;
        Animator animator;
        string animationState;
        int health = 3;
        float attackAt;
        Transform visual;
        Vector3 visualOrigin;
        SkinnedMeshRenderer[] skins;
        Mesh poseMesh;
        readonly List<Vector3> poseVertices = new List<Vector3>();
        readonly Dictionary<Vector2, float> supportHeights = new Dictionary<Vector2, float>();
        float poseCheckAt, footLift;
        public void InitializeVisual(Transform model)
        {
            visual = model;
            visualOrigin = model.localPosition;
            skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            poseMesh = new Mesh { name = "Enemy ground pose probe" };
            foreach (var animation in model.GetComponentsInChildren<Animator>()) animation.applyRootMotion = false;
        }
        void Start()
        {
            motor = GetComponent<CharacterController>(); player = ForestRound.Active.player;
            animator = GetComponentInChildren<Animator>();
        }
        void Update()
        {
            if (!ForestRound.Active.IsPlaying || ForestRound.Active.finished || player.health <= 0 || player.InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            Vector3 delta = player.transform.position - transform.position;
            delta.y = 0;
            Vector3 direction = delta.normalized;
            if (delta.sqrMagnitude > .01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 7f);
            Vector3 origin = transform.position + Vector3.up * .5f;
            if (Physics.SphereCast(origin, .4f, direction, out RaycastHit obstacle, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                // Local obstacle avoidance for the prototype; replace with NavMesh for production levels.
                direction = Vector3.Cross(obstacle.normal, Vector3.up).normalized;
                if (Vector3.Dot(direction, delta) < 0) direction = -direction;
            }
            bool chasing = delta.magnitude > 1.5f;
            motor.Move(((chasing ? direction * 2.6f : Vector3.zero) + Vector3.down * 8) * Time.deltaTime);
            KeepAboveTerrain();
            if (Time.time >= attackAt - .55f) Play(chasing ? "Run" : "Idle");
            Vector3 target = player.transform.position + Vector3.up;
            if (delta.magnitude < 1.9f && Mathf.Abs(target.y - transform.position.y) < 1.8f && Time.time >= attackAt &&
                !Physics.Linecast(origin, target, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                player.Damage(12); attackAt = Time.time + 1.2f; Play("Attack");
            }
        }
        void KeepAboveTerrain()
        {
            var landscape = ForestRound.Active.Landscape;
            Vector3 p = transform.position;
            float floor = landscape.Height(p.x, p.z) + .025f;
            if (p.y < floor)
            {
                // A controller already below a triangle cannot depenetrate reliably on steep seams.
                motor.enabled = false; p.y = floor; transform.position = p; motor.enabled = true;
            }
        }
        void LateUpdate()
        {
            if (visual == null || ForestRound.Active == null || Time.time < poseCheckAt) return;
            poseCheckAt = Time.time + .1f;
            var landscape = ForestRound.Active.Landscape;
            float requiredLift = 0;
            foreach (var skin in skins)
            {
                // Use the animated mesh, not the much larger imported culling bounds.
                skin.BakeMesh(poseMesh);
                poseMesh.GetVertices(poseVertices);
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                foreach (var vertex in poseVertices)
                {
                    Vector3 world = skin.transform.TransformPoint(vertex);
                    float y = world.y - footLift;
                    low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                }
                supportHeights.Clear();
                foreach (var vertex in poseVertices)
                {
                    Vector3 p = skin.transform.TransformPoint(vertex); p.y -= footLift;
                    if (p.y > low + (high - low) * .18f) continue;
                    var key = new Vector2(p.x, p.z);
                    if (!supportHeights.TryGetValue(key, out float floor))
                    {
                        floor = landscape.Height(p.x, p.z);
                        supportHeights.Add(key, floor);
                    }
                    requiredLift = Mathf.Max(requiredLift, floor + .04f - p.y);
                }
            }
            footLift = Mathf.Max(0, requiredLift);
            visual.localPosition = visualOrigin + Vector3.up * footLift;
        }
        void OnDestroy()
        {
            if (poseMesh == null) return;
            if (Application.isPlaying) Destroy(poseMesh); else DestroyImmediate(poseMesh);
        }
        void Play(string state)
        {
            if (animator == null || animationState == state) return;
            animationState = state;
            animator.CrossFade(state, .12f);
        }
        public void TakeHit() { if (--health <= 0) Destroy(gameObject); }
    }
}
