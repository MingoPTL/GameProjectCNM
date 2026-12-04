using UnityEngine;

namespace ForestSurvival
{
    // These are the visual prefabs. Their routes and poses run in lab-local coordinates.
    internal sealed class B17TabletopPatrols : MonoBehaviour
    {
        static readonly Vector3[] DeerRoute =
        {
            new Vector3(2.75f, .04f, -12f), new Vector3(2.75f, .04f, 17f),
            new Vector3(2.75f, .04f, -19f)
        };

        static readonly Vector3[] SpiderRoute =
        {
            new Vector3(-2.8f, .04f, -12f), new Vector3(-2.8f, .04f, 18f),
            new Vector3(-2.8f, .04f, -19.5f), new Vector3(-7.4f, .04f, -19.5f),
            new Vector3(-2.8f, .04f, -19.5f)
        };

        CreatureRig deer;
        SpiderBossRig spider;
        Patrol deerPatrol, spiderPatrol;
        float spiderTime;

        void Awake()
        {
            deer = MakePatrol<CreatureRig>("Creatures/BossNai", .66f, DeerRoute, 1.7f, out deerPatrol);
            spider = MakePatrol<SpiderBossRig>("SpiderBoss/BossNhen", .32f, SpiderRoute, .95f, out spiderPatrol);
            if (spider != null) spider.autoAnimate = false;
        }

        T MakePatrol<T>(string path, float scale, Vector3[] route, float speed, out Patrol patrol) where T : Component
        {
            patrol = null;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null || !prefab.TryGetComponent<T>(out _))
            {
                Debug.LogWarning("B-17 patrol prefab is missing its rig: " + path, this);
                return null;
            }

            var model = Instantiate(prefab, transform, false);
            model.transform.localScale = Vector3.one * scale;
            patrol = new Patrol(model.transform, route, speed);
            return model.GetComponent<T>();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (deer != null)
            {
                var motion = deerPatrol.Step(dt);
                deer.Sample(motion == SpiderBossRig.Motion.Idle ? 0f : 1.6f, ForestEnemy.State.Patrol, 0f, 0, dt);
            }
            if (spider != null)
            {
                var motion = spiderPatrol.Step(dt);
                spiderTime += dt * (motion == SpiderBossRig.Motion.Walk ? 2.5f : 1f);
                spider.Sample(motion, spiderTime);
            }
        }

        sealed class Patrol
        {
            readonly Transform model;
            readonly Vector3[] route;
            readonly float speed;
            int next = 1;
            float dwell;

            internal Patrol(Transform model, Vector3[] route, float speed)
            {
                this.model = model;
                this.route = route;
                this.speed = speed;
                model.SetLocalPositionAndRotation(route[0], Quaternion.LookRotation(route[1] - route[0]));
            }

            internal SpiderBossRig.Motion Step(float dt)
            {
                if (dwell > 0f)
                {
                    dwell -= dt;
                    return SpiderBossRig.Motion.Idle;
                }

                Vector3 destination = route[next];
                Quaternion facing = Quaternion.LookRotation(destination - model.localPosition);
                model.localRotation = Quaternion.RotateTowards(model.localRotation, facing, 165f * dt);
                if (Quaternion.Angle(model.localRotation, facing) > 8f) return SpiderBossRig.Motion.Turn;

                model.localPosition = Vector3.MoveTowards(model.localPosition, destination, speed * dt);
                if (model.localPosition == destination)
                {
                    next = (next + 1) % route.Length;
                    dwell = .7f;
                }
                return SpiderBossRig.Motion.Walk;
            }
        }
    }
}
