// HOC: BẢN HỌC — chỉ thêm chú thích, không sửa câu lệnh của source. Không chép đè vào Assets.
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
        [Header("BossNai - melee, twin fireballs and ground smash")]
        public GameObject hunterPrefab;
        [Min(1)] public float hunterHealth = 3000;
        [Range(.5f,3)] public float bossScale = 1.6f;
        [Min(.1f)] public float hunterSpeed = 2.4f;
        [Min(1)] public float hunterDamage = 24;
        [Min(.1f)] public float bossMeleeSpeed = 1;
        [Min(.1f)] public float dashWarning = 1.8f;
        [Min(.1f)] public float dashSpeed = 13;
        [Min(.1f)] public float dashDuration = .85f;
        [Min(1)] public float dashCooldown = 7;
        // Retained only for compatibility with old serialized presets.
        [HideInInspector] public float wallStun = 2;
        [HideInInspector] public float dashDamage = 32;
        [Header("Ground smash (dashWarning/Speed/Duration/Cooldown above control the lunge)")]
        [Min(.2f)] public float smashStrikeTime = .65f;
        [Min(.2f)] public float smashRecovery = 1.4f;
        [Min(.1f)] public float smashCenterRadius = 1.5f;
        [Min(.2f)] public float smashOuterRadius = 3.8f;
        [Min(1)] public float smashDamage = 42;
        [Min(0)] public float smashKnockback = 10;
        [Min(0)] public float smashStun = .65f;
        [Header("Ballistic leap")]
        [Min(.5f)] public float leapHeight = 3.3f;
        [Min(1)] public float leapGravity = 22;
        [Min(1)] public float rangedDamage = 18;
        [Min(1)] public float rangedSpeed = 9;
        [Min(1)] public float rangedCooldown = 6;
        public GameObject fireballPrefab;
        [Min(0)] public float bossFireballKnockback = 3;
        [Range(1.5f, 2f)] public float fireballChargeTime = 2f;
        [Min(.1f)] public float bossFireballScale = 1.8f;
        [Header("Survival")]
        [Min(0)] public float lightDrainPerSecond = .35f;
        [Range(.001f, .04f)] public float nightFogDensity = .012f;

        // HOC: Giới hạn thông số Inspector; giá trị đã lưu trong asset/prefab có thể khác mặc định trong C#.
        void OnValidate()
        {
            if (waveSizes == null || waveSizes.Length == 0) waveSizes = new[] { 4, 6, 8 };
            for (int i = 0; i < waveSizes.Length; i++) waveSizes[i] = Mathf.Max(1, waveSizes[i]);
            maxAlive = Mathf.Max(1, maxAlive);
            fireballChargeTime = Mathf.Clamp(fireballChargeTime, 1.5f, 2f);
            smashOuterRadius = Mathf.Max(smashCenterRadius + .1f, smashOuterRadius);
            minSpawnDistance = Mathf.Max(8, minSpawnDistance);
            maxSpawnDistance = Mathf.Max(minSpawnDistance + 2, maxSpawnDistance);
        }
    }
}
