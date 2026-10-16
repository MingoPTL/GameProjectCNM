using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class AK74UPlayValidation
    {
        const string Pending = "Forest.AK.PlayValidation";
        static int frames;
        static double started;
        [InitializeOnLoadMethod]
        static void Hook() { EditorApplication.update += Tick; started = EditorApplication.timeSinceStartup; }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetBool(Pending, true);
            started = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (EditorApplication.timeSinceStartup - started > 120) { Finish(false, "Play startup timeout"); return; }
            if (!EditorApplication.isPlaying || ForestRound.Active == null || ForestRound.Active.Menu == null || ++frames < 12) return;
            try
            {
                var round = ForestRound.Active; var player = round.player;
                Check(player != null && player.Equipment != null, "player and equipment created");
                round.Menu.Resume();
                foreach (var kind in new[] { LootItem.Kind.Gun, LootItem.Kind.Rifle })
                    LootItem.Items.First(i => i.kind == kind).Collect(player);
                Check(player.hasGun && player.hasRifle && player.Magazine == 30, "both weapons collected");
                player.SelectWeapon(false); Check(player.Magazine == 12, "pistol starter magazine retained");
                player.SelectWeapon(true); Check(player.Magazine == 30, "AK starter magazine retained");
                foreach (bool fps in new[] { false, true })
                {
                    typeof(Survivor).GetField("firstPerson", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, fps);
                    player.view.transform.SetPositionAndRotation(player.transform.position + Vector3.up * 1.65f, player.BodyLookRotation);
                    player.Equipment.UpdatePose(0, fps, false, 0, 0);
                    Vector3 muzzle = player.Equipment.MuzzlePosition;
                    Check(!float.IsNaN(muzzle.x) && Vector3.Distance(muzzle, player.transform.position) < 3, "runtime muzzle transform: " + fps + " " + muzzle + " player " + player.transform.position);
                    player.Equipment.OnShot(); player.Equipment.Tick(.016f);
                    Check(player.view.transform.Find("AKMView").gameObject.activeSelf == fps, "runtime AKM visibility");
                    player.SelectWeapon(true, true); player.Equipment.UpdatePose(0, fps, false, 0, 0);
                    Check(!player.GunEquipped && !player.view.transform.Find("AKMView").gameObject.activeSelf, "holster hides AKM");
                    player.SelectWeapon(false, true); player.Equipment.UpdatePose(0, fps, false, 0, 0);
                    Check(player.view.transform.Find("BerettaView").gameObject.activeSelf == fps, "Beretta draws after AKM");
                    player.SelectWeapon(true, true);
                }
                player.BeginReload(); Check(!player.Reloading, "full AK does not reload");
                typeof(Survivor).GetField("rifleMagazine",BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player,10);
                player.BeginReload(); Check(player.Reloading, "AK reload starts in gameplay");
                int reserve = player.ammo;
                player.SelectWeapon(false, true); Check(!player.Reloading && player.ammo == reserve && player.Magazine == 12, "switch cancels reload without consuming reserves");
                player.SelectWeapon(true, true); Check(player.Magazine == 10, "partially used AK magazine retained");
                Finish(true, "Actual ForestPrototype startup, both pickups, FPS/TPS, shot visuals, holster/draw and reload cancellation passed.");
            }
            catch (Exception ex) { Finish(false, ex.ToString()); }
        }
        static void Check(bool condition, string detail) { if (!condition) throw new Exception(detail); }
        static void Finish(bool pass, string detail)
        {
            SessionState.SetBool(Pending, false);
            Debug.Log((pass ? "AK_PLAY_PASS: " : "AK_PLAY_FAIL: ") + detail);
            EditorApplication.Exit(pass ? 0 : 1);
        }
    }
}
