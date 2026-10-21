using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    public static class QuanMergeValidation
    {
        const string Pending = "Forest.QuanMerge.Validation";
        static int frames;
        static double started;
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [InitializeOnLoadMethod]
        static void Hook() { EditorApplication.update += Tick; started = EditorApplication.timeSinceStartup; }
        public static void Run()
        {
            AK74UValidation.Run();
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetBool(Pending, true); started = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }
        static void Check(bool condition, string message) { if (!condition) throw new Exception("MERGE: " + message); }
        static void Set(object target, string field, object value) { target.GetType().GetField(field, Private).SetValue(target,value); }
        static void Tick()
        {
            if (!SessionState.GetBool(Pending,false)) return;
            if (EditorApplication.timeSinceStartup - started > 180) { Finish(false,"Startup timeout"); return; }
            var round = ForestRound.Active;
            if (!EditorApplication.isPlaying || round == null || round.Menu == null || ++frames < 12) return;
            try
            {
                round.Menu.Resume();
                var player = round.player;
                LootItem.Items.First(i => i.kind == LootItem.Kind.Rifle).Collect(player);
                Check(player.hasRifle && !player.hasGun && player.HasAnyWeapon && player.Magazine == 30,"AK-only ownership supports early night gate");
                LootItem.Items.First(i => i.kind == LootItem.Kind.Gun).Collect(player);
                player.SelectWeapon(true,true); Check(player.GunEquipped && player.Magazine == 30,"1 replaces pistol with AK");
                player.SelectWeapon(true,true); Check(!player.GunEquipped,"1 again holsters AK");
                player.SelectWeapon(false,true); Check(player.GunEquipped && player.Magazine == 12,"2 draws pistol from empty hands");
                Check(RenderSettings.skybox != null && RenderSettings.skybox.shader.name == "ForestSurvival/CelestialSky","sun and moon preserved");
                Check(player.GetComponentsInChildren<Renderer>(true).Any(r => r.name.Contains("Hair_Back")),"rear hair preserved");
                Shots(round);
                Debug.Log("MERGED_SHOTS_PASS: AK and pistol raycasts in FPS/TPS, ammunition, shot hearing, hit marker and wall blocking.");
                CreatureCombatValidation.Run();
                player.SetInventory(false);
                FirstNightValidation.FlowToBoss();
                FirstNightValidation.BossAndVictory();
                Check(player.hasRifle && player.hasGun,"both weapons survive complete wave/boss flow");
                Debug.Log("QUAN_MERGE_PASS: two weapons, 1/2, four real raycast shots, AI shot signal, wall blocks damage, hair/sky, combat and all waves/boss/victory.");
                SessionState.SetBool(Pending,false);
                Finish(true,"Merged gameplay checks completed.");
            }
            catch(Exception ex) { Finish(false,ex.ToString()); }
        }
        static void Shots(ForestRound round)
        {
            var player = round.player; var motor = player.GetComponent<CharacterController>();
            Vector3 previous = player.transform.position;
            Check(NavMesh.SamplePosition(new Vector3(0,round.Landscape.Height(0,-10),-10),out NavMeshHit point,3,ForestNavigation.HumanoidFilter),"shot clearing navigable");
            motor.enabled=false; player.transform.position=point.position;
            Check(NavMesh.SamplePosition(point.position+Vector3.forward*4,out NavMeshHit target,2,ForestNavigation.HumanoidFilter),"shot target navigable");
            var obj=new GameObject("Merged shot target"); obj.transform.position=target.position;
            UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Creatures/ThayMa2"),obj.transform,false);
            var enemy=obj.AddComponent<ForestEnemy>();enemy.Initialize(round.NightDirector,CreatureKind.Reaper);enemy.enabled=false;
            try
            {
                foreach(bool rifle in new[]{true,false})
                foreach(bool fps in new[]{true,false})
                {
                    typeof(ForestEnemy).GetProperty("Health").SetValue(enemy,enemy.MaxHealth);
                    player.SelectWeapon(rifle); Set(player,"firstPerson",fps);
                    player.view.transform.SetPositionAndRotation(point.position+Vector3.up*1.65f,Quaternion.identity);
                    player.Equipment.UpdatePose(0,fps,false,0,0);Physics.SyncTransforms();
                    int before=player.Magazine;
                    var ray=new Ray(player.view.transform.position,(enemy.GetComponent<CapsuleCollider>().bounds.center-player.view.transform.position).normalized);
                    Set(player,"nextShot",-1f);
                    typeof(Survivor).GetMethod("FireRound",Private).Invoke(player,new object[]{ray,player.view.transform.position});
                    Check(enemy.Health==enemy.MaxHealth-25 && player.Magazine==before-1,"real shot damage and ammo: "+rifle+"/"+fps);
                    Check(player.LastShotTime==Time.time && player.HitMarkerUntil>Time.time,"shot hearing and hit marker");
                }
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    wall.transform.position=(point.position+target.position)*.5f+Vector3.up*1.5f;wall.transform.localScale=new Vector3(5,3,.2f);Physics.SyncTransforms();
                    float before=enemy.Health;Set(player,"nextShot",-1f);
                    var ray=new Ray(player.view.transform.position,(enemy.GetComponent<CapsuleCollider>().bounds.center-player.view.transform.position).normalized);
                    typeof(Survivor).GetMethod("FireRound",Private).Invoke(player,new object[]{ray,player.view.transform.position});
                    Check(enemy.Health==before,"wall blocks merged gun damage");
                }
                finally { UnityEngine.Object.DestroyImmediate(wall); }
            }
            finally { UnityEngine.Object.DestroyImmediate(obj);player.transform.position=previous;motor.enabled=true; }
        }
        static void Finish(bool pass,string message)
        {
            SessionState.SetBool(Pending,false);Debug.Log((pass?"MERGE_VALIDATION_OK: ":"MERGE_VALIDATION_FAIL: ")+message);
            EditorApplication.Exit(pass?0:1);
        }
    }
}
