using UnityEngine;

namespace ForestSurvival
{
    public sealed class AntlerBolt : MonoBehaviour
    {
        ForestEnemy owner;
        Survivor player;
        Vector3 velocity;
        float damage, age;
        Material material;
        readonly RaycastHit[] hits = new RaycastHit[32];
        public static AntlerBolt Launch(ForestEnemy owner, Survivor target, Vector3 position, Vector3 direction, float speed, float damage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "BossNai antler bolt";
            go.transform.position = position; go.transform.localScale = Vector3.one * .28f;
            var collider = go.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            go.transform.SetParent(ForestRound.Active.transform);
            var bolt = go.AddComponent<AntlerBolt>(); bolt.owner = owner; bolt.player = target;
            bolt.velocity = direction.normalized * speed; bolt.damage = damage;
            bolt.material = new Material(Shader.Find("Sprites/Default")); bolt.material.color = new Color(1, .48f, .1f);
            go.GetComponent<Renderer>().sharedMaterial = bolt.material;
            var trail = go.AddComponent<TrailRenderer>(); trail.sharedMaterial = bolt.material;
            trail.time = .2f; trail.startWidth = .22f; trail.endWidth = .02f;
            trail.startColor = new Color(1, .75f, .2f); trail.endColor = new Color(1, .15f, 0, 0);
            var glow = go.AddComponent<Light>(); glow.color = new Color(1, .4f, .06f); glow.range = 2; glow.intensity = 1;
            return bolt;
        }
        void Update() { Tick(Time.deltaTime); }
        public void Tick(float dt)
        {
            if (ForestRound.Active == null || !ForestRound.Active.SimulationRunning) return;
            if (owner == null || owner.Health <= 0 || !player.CanAct) { Destroy(gameObject); return; }
            age += dt; if (age > 4) { Destroy(gameObject); return; }
            Vector3 start = transform.position, step = velocity * dt;
            float allowed = step.magnitude;
            bool blocked = false;
            int count = Physics.SphereCastNonAlloc(start, .14f, velocity.normalized, hits, allowed, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var other = hits[i].collider.transform;
                if (other.IsChildOf(owner.transform) || other.IsChildOf(player.transform) || other.IsChildOf(transform)) continue;
                if (hits[i].distance <= allowed) { blocked = true; allowed = hits[i].distance; }
            }
            Vector3 end = start + velocity.normalized * allowed;
            if (CreatureCombat.TouchesPlayer(player, start, end, .14f))
            {
                player.ReceiveImpact(damage, start, 3); Destroy(gameObject); return;
            }
            transform.position = end;
            if (blocked || count == hits.Length) Destroy(gameObject);
        }
        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
