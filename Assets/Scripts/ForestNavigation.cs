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
        NavMeshData spiderData;
        NavMeshDataInstance spiderInstance;
        public bool Ready { get; private set; }
        public static NavMeshQueryFilter HumanoidFilter => new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        public int SpiderAgentTypeID { get; private set; } = -1;
        public NavMeshQueryFilter SpiderFilter => new NavMeshQueryFilter { agentTypeID = SpiderAgentTypeID, areaMask = NavMesh.AllAreas };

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
            Ready = NavMesh.SamplePosition(round.player.transform.position, out _, 3, HumanoidFilter);
            if (!Ready) Debug.LogError("First night: player spawn has no reachable NavMesh.");

            // Changing an agent's radius does not change the clearance baked into its mesh.
            var spiderSettings = NavMesh.CreateSettings();
            SpiderAgentTypeID = spiderSettings.agentTypeID;
            spiderSettings.agentRadius = SpiderBossCombat.NavigationRadius;
            spiderSettings.agentHeight = SpiderBossCombat.NavigationHeight;
            spiderSettings.agentSlope = settings.agentSlope;
            spiderSettings.agentClimb = settings.agentClimb;
            spiderSettings.overrideVoxelSize = true;
            spiderSettings.voxelSize = settings.voxelSize;
            spiderData = NavMeshBuilder.BuildNavMeshData(spiderSettings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (spiderData != null) spiderInstance = NavMesh.AddNavMeshData(spiderData);
            else Debug.LogError("First night: could not build spider NavMesh.");
        }

        public bool TrySampleSpiderPosition(Vector3 position, out NavMeshHit hit, float distance = 5)
        {
            hit = default;
            return spiderInstance.valid && NavMesh.SamplePosition(position, out hit, distance, SpiderFilter);
        }

        // The player can enter low cover. Pursue the nearest ground-level point the spider fits.
        public bool TrySpiderDestination(Vector3 position, out NavMeshHit hit)
        {
            hit = default;
            bool found = TrySampleSpiderPosition(position, out var nearby, 2) && Mathf.Abs(nearby.position.y - position.y) < 2;
            float nearest = found ? (nearby.position - position).sqrMagnitude : float.PositiveInfinity;
            if (found) { hit = nearby; return true; }
            for (int ring = 1; ring <= 4; ring++)
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector3 probe = position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (ring * 3);
                if (!TrySampleSpiderPosition(probe, out nearby, 2) || Mathf.Abs(nearby.position.y - position.y) >= 2) continue;
                float distance = (nearby.position - position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance; hit = nearby; found = true;
            }
            return found;
        }

        public bool TrySpawn(ForestRound round, FirstNightConfig config, out Vector3 position, bool spider = false)
        {
            position = default;
            var filter = spider ? SpiderFilter : HumanoidFilter;
            NavMeshHit target;
            if (!Ready || (spider ? !TrySpiderDestination(round.player.transform.position, out target)
                : !NavMesh.SamplePosition(round.player.transform.position, out target, 5, filter))) return false;
            float clearanceRadius = spider ? SpiderBossCombat.NavigationRadius : .48f;
            float clearanceHeight = spider ? SpiderBossCombat.NavigationHeight : 2;
            for (int attempt = 0; attempt < 48; attempt++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(config.minSpawnDistance, config.maxSpawnDistance);
                Vector3 candidate = round.player.transform.position + new Vector3(ring.x, 0, ring.y);
                if (Mathf.Abs(candidate.x) > round.Landscape.PlayLimit || Mathf.Abs(candidate.z) > round.Landscape.PlayLimit ||
                    SpawnCabin.InFootprint(candidate.x, candidate.z, 2)) continue;
                candidate.y = round.Landscape.Height(candidate.x, candidate.z);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2, filter) ||
                    Vector3.Distance(hit.position, target.position) < config.minSpawnDistance ||
                    Mathf.Abs(hit.position.y - candidate.y) > 1) continue;
                if (!NavMesh.CalculatePath(hit.position, target.position, filter, path) || path.status != NavMeshPathStatus.PathComplete) continue;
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
            if (spiderInstance.valid) spiderInstance.Remove();
            if (spiderData != null) Destroy(spiderData);
            if (SpiderAgentTypeID != -1) NavMesh.RemoveSettings(SpiderAgentTypeID);
            if (instance.valid) instance.Remove();
            if (data != null) Destroy(data);
        }
    }
}
