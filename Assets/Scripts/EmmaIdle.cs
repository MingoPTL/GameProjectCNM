using UnityEngine;

namespace ForestSurvival
{
    public sealed class EmmaIdle : MonoBehaviour
    {
        [SerializeField] Transform chest, head, leftArm, rightArm;
        float elapsed;

        void LateUpdate()
        {
            // The ending pauses the world while its actors and dialogue keep moving.
            var mission = ForestRound.Active?.Expedition;
            elapsed += mission != null && mission.Rescued ? Time.unscaledDeltaTime : Time.deltaTime;
            float breath = Mathf.Sin(elapsed * 1.8f);
            chest.localRotation = Quaternion.Euler(-1.6f + .85f * breath, 0, .45f);
            head.localRotation = Quaternion.Euler(2.5f - .6f * breath, 3f * Mathf.Sin(elapsed * .52f), -1.5f);
            leftArm.localRotation = Quaternion.Euler(-5f, 0, 14f + .5f * breath);
            rightArm.localRotation = Quaternion.Euler(-7f, 0, -16f - .5f * breath);
        }
    }
}
