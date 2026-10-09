using UnityEngine;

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
            if (Time.time >= attackAt - .55f) Play(chasing ? "Run" : "Idle");
            Vector3 target = player.transform.position + Vector3.up;
            if (delta.magnitude < 1.9f && Mathf.Abs(target.y - transform.position.y) < 1.8f && Time.time >= attackAt &&
                !Physics.Linecast(origin, target, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                player.Damage(12); attackAt = Time.time + 1.2f; Play("Attack");
            }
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
