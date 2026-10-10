using UnityEngine;

namespace ForestSurvival
{
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
