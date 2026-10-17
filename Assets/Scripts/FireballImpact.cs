using UnityEngine;

namespace ForestSurvival
{
    public sealed class FireballImpact : MonoBehaviour
    {
        public Light flash;
        [Min(.01f)] public float flashDuration = .22f;
        [Min(.1f)] public float lifetime = 2.6f;
        float age, intensity;
        void Awake() { intensity = flash != null ? flash.intensity : 0; }
        void Update()
        {
            age += Time.deltaTime;
            if (flash != null) flash.intensity = intensity * Mathf.Pow(Mathf.Clamp01(1 - age / flashDuration), 2);
            if (age >= lifetime) Destroy(gameObject);
        }
    }
}
