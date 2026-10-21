using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    // Sinh NavMesh tu collider cua rung thu tuc, khong bake co/la trang tri.
    public class ForestNavigation : MonoBehaviour
    {
        NavMeshData data;
        NavMeshDataInstance instance;
        NavMeshPath path;
        public bool Ready { get; private set; }

        public void Build(ForestRound round)
        {
            path = new NavMeshPath();
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(Vector3.up * 35, new Vector3(round.mapSize, 120, round.mapSize));
            NavMeshBuilder.CollectSources(bounds, ~(1 << 2), NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = .48f;
            settings.agentHeight = 2;
            settings.agentSlope = 40;
            settings.agentClimb = .35f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .16f;
            data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null) { Debug.LogError("First night: could not build forest NavMesh."); return; }
            instance = NavMesh.AddNavMeshData(data);
            Ready = NavMesh.SamplePosition(round.player.transform.position, out _, 3, NavMesh.AllAreas);
            if (!Ready) Debug.LogError("First night: player spawn has no reachable NavMesh.");
        }

        public bool TrySpawn(ForestRound round, FirstNightConfig config, out Vector3 position,float clearanceRadius=.48f,float clearanceHeight=2)
        {
            position = default;
            if (!Ready || !NavMesh.SamplePosition(round.player.transform.position, out NavMeshHit target, 5, NavMesh.AllAreas)) return false;
            for (int attempt = 0; attempt < 48; attempt++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(config.minSpawnDistance, config.maxSpawnDistance);
                Vector3 candidate = round.player.transform.position + new Vector3(ring.x, 0, ring.y);
                if (Mathf.Abs(candidate.x) > round.Landscape.PlayLimit || Mathf.Abs(candidate.z) > round.Landscape.PlayLimit ||
                    SpawnCabin.InFootprint(candidate.x, candidate.z, 2)) continue;
                candidate.y = round.Landscape.Height(candidate.x, candidate.z);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2, NavMesh.AllAreas) ||
                    Vector3.Distance(hit.position, target.position) < config.minSpawnDistance ||
                    Mathf.Abs(hit.position.y - candidate.y) > 1) continue;
                if (!NavMesh.CalculatePath(hit.position, target.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                bool blocked = false;
                foreach (Collider c in Physics.OverlapCapsule(hit.position + Vector3.up * (clearanceRadius+.07f),
                    hit.position + Vector3.up * (clearanceHeight-clearanceRadius+.03f), clearanceRadius, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    if (c != round.Landscape.GroundCollider) { blocked = true; break; }
                if (blocked) continue;
                Vector3 viewport = round.player.view.WorldToViewportPoint(hit.position + Vector3.up);
                if (viewport.z > 0 && viewport.x > -.1f && viewport.x < 1.1f && viewport.y > -.1f && viewport.y < 1.1f &&
                    !Physics.Linecast(round.player.view.transform.position, hit.position + Vector3.up, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                position = hit.position;
                return true;
            }
            return false;
        }

        void OnDestroy()
        {
            if (instance.valid) instance.Remove();
            if (data != null) Destroy(data);
        }
    }
}
