using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ForestSurvival.Editor
{
    // Pure simulation/math checks; safe to run outside Play Mode or in an offline C# runner.
    public static class PlayerSystemsValidation
    {
        static int checks;
#if UNITY_EDITOR
        [MenuItem("Forest Survival/Validate Player/Stamina and Home Marker")]
#endif
        public static void Run()
        {
            checks = 0;
            CostsAndRecovery(); Exhaustion(); Sprint(1f / 30); Sprint(1f / 120); HomeMarker();
            string result = "PLAYER_SYSTEMS_PASS checks=" + checks + " (stamina costs, exhaustion, held inputs, regeneration and home bearings)";
#if UNITY_EDITOR
            Debug.Log(result);
#else
            Console.WriteLine(result);
#endif
        }

        static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
        static bool Near(float a, float b) => Math.Abs(a - b) < .002f;
        static void CostsAndRecovery()
        {
            var stamina = new PlayerStamina(); stamina.Reset();
            Check(Near(stamina.Current, 100), "new round starts full");
            Check(stamina.TrySpend(stamina.jumpCost) && Near(stamina.Current, 80), "jump cost");
            Check(stamina.TrySpend(stamina.rifleShotCost) && Near(stamina.Current, 76), "AK cost");
            Check(stamina.TrySpend(stamina.pistolShotCost) && Near(stamina.Current, 69), "pistol cost");
            stamina.Tick(.5f); Check(Near(stamina.Current, 69), "no regeneration during initial delay");
            stamina.Tick(1.1f); Check(Near(stamina.Current, 82), "only leftover frame time regenerates after delay");
            stamina.Tick(10); Check(Near(stamina.Current, 100), "regeneration capped at maximum");
            stamina.TrySpend(90); stamina.Tick(.6f);
            Check(!stamina.TrySpend(stamina.jumpCost) && Near(stamina.Current, 10), "insufficient stamina does not spend anything");
            stamina.Tick(1); Check(Near(stamina.Current, 23), "denied action does not postpone regeneration");
            stamina.Tick(0); stamina.Tick(-1); Check(Near(stamina.Current, 23), "zero/negative simulation time does not change stamina");
            stamina.maximum = 50; stamina.Reset();
            Check(Near(stamina.Current, 50) && Near(stamina.Fraction, 1) && !stamina.Exhausted, "restart fills configured capacity and clears exhaustion");
        }

        static void Exhaustion()
        {
            var stamina = new PlayerStamina();
            Check(stamina.TrySpend(100) && stamina.Exhausted && Near(stamina.Current, 0), "spending final stamina enters exhaustion");
            Check(!stamina.TrySpend(stamina.jumpCost), "jump blocked while exhausted");
            Check(!stamina.TrySpend(stamina.rifleShotCost), "AK blocked while exhausted");
            Check(!stamina.TrySpend(stamina.pistolShotCost), "pistol blocked while exhausted");
            Check(!stamina.TrySprint(.1f), "sprint blocked while exhausted");
            stamina.Tick(1.1f); Check(Near(stamina.Current, 0), "exhaustion has regeneration delay");
            stamina.Tick(.5f);
            Check(stamina.Current > stamina.rifleShotCost && stamina.Exhausted && !stamina.TrySpend(stamina.rifleShotCost), "partial recovery below threshold still blocks firing");
            stamina.Tick(.5f);
            Check(!stamina.Exhausted && Near(stamina.Current, 26), "reaching recovery threshold unlocks actions");
            Check(stamina.TrySpend(stamina.jumpCost) && Near(stamina.Current, 6), "jump works again after recovery");
        }

        static void Sprint(float dt)
        {
            var stamina = new PlayerStamina();
            float elapsed = 0;
            while (!stamina.Exhausted && elapsed < 10)
            { stamina.Tick(dt); stamina.TrySprint(dt); elapsed += dt; }
            Check(stamina.Exhausted && Near(stamina.Current, 0), "sprint drains final fraction to zero: " + dt);
            Check(Math.Abs(elapsed - 100f / 18) < .08f, "sprint consumption stable across frame rates: " + dt);
            float resting = 0;
            while (stamina.Exhausted && resting < 5)
            {
                // Holding both inputs must not keep resetting the cooldown.
                Check(!stamina.TrySprint(dt) && !stamina.TrySpend(stamina.rifleShotCost), "held inputs remain blocked during exhaustion");
                stamina.Tick(dt); resting += dt;
            }
            Check(!stamina.Exhausted && resting > 2 && resting < 2.2f, "held inputs allow recovery after roughly two seconds");
            Check(stamina.TrySprint(dt), "running can resume after exhaustion recovery");
        }

        static void HomeMarker()
        {
            Rect rect = new Rect(1056, 61, 188, 188);
            Vector3 home = new Vector3(0, 5, 14);
            Vector2 inside = SurvivalMap.WaypointPoint(home, Vector3.zero, rect, Vector2.zero, 50, out bool outside);
            Vector2 exact = SurvivalMap.MapPoint(home, rect, Vector2.zero, 50);
            Check(!outside && Near(inside.x, exact.x) && Near(inside.y, exact.y), "nearby house uses its actual map location");
            foreach (var player in new[] {
                new Vector3(0,0,136), new Vector3(0,0,-136), new Vector3(136,0,0), new Vector3(-136,0,0),
                new Vector3(136,0,136), new Vector3(-136,0,136), new Vector3(136,0,-136), new Vector3(-136,0,-136) })
            {
                Vector2 center = new Vector2(Mathf.Clamp(player.x, -110, 110), Mathf.Clamp(player.z, -110, 110));
                Vector2 point = SurvivalMap.WaypointPoint(home, player, rect, center, 50, out outside);
                Check(outside, "distant house flagged for edge indicator");
                Check(point.x >= rect.x + 21.99f && point.x <= rect.xMax - 21.99f && point.y >= rect.y + 21.99f && point.y <= rect.yMax - 21.99f, "house stays inside minimap");
                Check(Near(point.x, rect.x + 22) || Near(point.x, rect.xMax - 22) || Near(point.y, rect.y + 22) || Near(point.y, rect.yMax - 22), "distant house lands on minimap edge");
                Vector2 origin = SurvivalMap.MapPoint(player, rect, center, 50);
                Vector2 direction = SurvivalMap.MapPoint(home, rect, center, 50) - origin;
                Vector2 edge = point - origin;
                Check(Math.Abs(edge.x * direction.y - edge.y * direction.x) < .05f && Vector2.Dot(edge, direction) > 0, "edge indicator preserves home bearing at forest boundary");
            }
        }
    }
}
