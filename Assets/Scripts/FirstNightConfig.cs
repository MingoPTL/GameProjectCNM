using UnityEngine;

namespace ForestSurvival
{
    [CreateAssetMenu(menuName = "Forest Survival/First Night")]
    public class FirstNightConfig : ScriptableObject
    {
        [Header("Waves")]
        public int[] waveSizes = { 4, 6, 8 };
        [Min(1)] public int maxAlive = 8;
        [Min(.1f)] public float spawnInterval = 3;
        [Min(1)] public float waveRest = 8;
        [Min(8)] public float minSpawnDistance = 18;
        [Min(12)] public float maxSpawnDistance = 30;
        [Header("Soi - fast bite")]
        public GameObject wolfPrefab;
        [Min(1)] public float wolfHealth = 75;
        [Min(.1f)] public float wolfSpeed = 4.8f;
        [Min(1)] public float wolfDamage = 10;
        [Header("ThayMa2 - twin scythes")]
        public GameObject zombiePrefab;
        [Min(1)] public float zombieHealth = 75;
        [Min(.1f)] public float zombieSpeed = 1.8f;
        [Min(1)] public float zombieDamage = 12;
        [Header("BossNai - melee, antler bolts and charge")]
        public GameObject hunterPrefab;
        [Min(1)] public float hunterHealth = 600;
        [Min(.1f)] public float hunterSpeed = 2.4f;
        [Min(1)] public float hunterDamage = 24;
        [Min(.1f)] public float dashWarning = .8f;
        [Min(.1f)] public float dashSpeed = 13;
        [Min(.1f)] public float dashDuration = .85f;
        [Min(1)] public float dashCooldown = 7;
        [Min(.1f)] public float wallStun = 2;
        [Min(1)] public float dashDamage = 32;
        [Min(1)] public float rangedDamage = 18;
        [Min(1)] public float rangedSpeed = 9;
        [Min(1)] public float rangedCooldown = 6;
        [Header("Survival")]
        [Min(0)] public float lightDrainPerSecond = .35f;
        [Range(.001f, .04f)] public float nightFogDensity = .012f;

        void OnValidate()
        {
            if (waveSizes == null || waveSizes.Length == 0) waveSizes = new[] { 4, 6, 8 };
            for (int i = 0; i < waveSizes.Length; i++) waveSizes[i] = Mathf.Max(1, waveSizes[i]);
            maxAlive = Mathf.Max(1, maxAlive);
            minSpawnDistance = Mathf.Max(8, minSpawnDistance);
            maxSpawnDistance = Mathf.Max(minSpawnDistance + 2, maxSpawnDistance);
        }
    }
}
