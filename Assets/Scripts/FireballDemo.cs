using UnityEngine;

namespace ForestSurvival
{
    /// <summary>Standalone lab only; does not bind a new key in the survival game.</summary>
    public sealed class FireballDemo : MonoBehaviour
    {
        public FireballController prefab;
        public Transform muzzle;
        public bool autoFire = true;
        [Min(1)] public float previewSpeed = 10;
        float next;
        void Update() { if (autoFire && Time.time >= next) Fire(); }
        public void Fire()
        {
            next = Time.time + 2.2f;
            if (prefab == null || muzzle == null) return;
            var ball = Instantiate(prefab, muzzle.position, muzzle.rotation);
            ball.speed = previewSpeed;
            ball.respectGamePause = false;
            ball.Initialize(null, muzzle.forward);
        }
        void OnGUI()
        {
            GUI.Box(new Rect(18,18,350,90), "FIREBALL LAB — procedural textures / no EmberGen");
            if (GUI.Button(new Rect(30,50,130,34), "Fire")) Fire();
            autoFire = GUI.Toggle(new Rect(180,58,170,28), autoFire, "Automatic fire");
        }
    }
}
