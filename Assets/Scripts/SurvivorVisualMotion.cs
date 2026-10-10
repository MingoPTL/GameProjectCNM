using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Locomotion for the imported soldier; equipment poses the arms in LateUpdate.</summary>
    public sealed class SurvivorVisualMotion : MonoBehaviour
    {
        Animator animator;
        Survivor player;
        CharacterController motor;
        string state;
        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            player = GetComponentInParent<Survivor>();
            if (player != null) motor = player.GetComponent<CharacterController>();
        }
        void Update()
        {
            if (animator == null || player == null || motor == null) return;
            var round = ForestRound.Active;
            bool active = round != null && round.IsPlaying && !round.finished && player.health > 0
                && !player.InventoryOpen && Cursor.lockState == CursorLockMode.Locked;
            animator.speed = active ? 1 : 0;
            if (!active) return;
            Vector3 velocity = motor.velocity; velocity.y = 0;
            string next = !motor.isGrounded ? "Air" : velocity.magnitude > 5 ? "Run"
                : velocity.magnitude > .1f ? "Walk" : "Idle";
            if (state == next) return;
            state = next;
            animator.CrossFade(next, .15f);
        }
    }
}
