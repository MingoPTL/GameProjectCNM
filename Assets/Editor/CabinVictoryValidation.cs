using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class CabinVictoryValidation
    {
        const string Pending = "Forest.CabinVictory.Validation";
        const string Night = "Forest.CabinVictory.Night";
        static int frames, checks;
        [InitializeOnLoadMethod]
        static void Hook() { EditorApplication.update += Tick; }
        public static void Day() { Run(false); }
        public static void DuringNight() { Run(true); }
        static void Run(bool night)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetBool(Night,night);SessionState.SetBool(Pending,true);
            EditorApplication.isPlaying=true;
        }
        static void Check(bool ok,string label) { if(!ok) throw new Exception(label);checks++; }
        static void Tick()
        {
            if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || ForestRound.Active==null || ++frames<12) return;
            SessionState.SetBool(Pending,false);
            try
            {
                var round=ForestRound.Active;round.Menu.Resume();var player=round.player;var cabin=round.Cabin;
                cabin.Interact(CabinInteractable.Target.WinCabinet,player);
                Check(!round.finished && !cabin.Progress.FragmentRecovered,"locked cabinet cannot win");
                round.WinWithFragment();Check(!round.finished,"missing fragment cannot win");
                for(int i=0;i<player.Inventory.Capacity;i++) Check(player.Inventory.TryAdd(SupplyKind.Ammo,48),"fill inventory");
                Check(player.Inventory.Used==player.Inventory.Capacity,"bag full");
                ForestEnemy enemy=null;
                if(SessionState.GetBool(Night,false))
                {
                    round.NightDirector.BeginNight();
                    for(int i=0;i<5 && round.NightDirector.AliveCount==0;i++)round.NightDirector.Tick(3);
                    Check(round.NightDirector.IsNight && round.NightDirector.AliveCount>0,"active night and enemy");
                    enemy=round.NightDirector.Enemies.First();
                }
                cabin.Interact(CabinInteractable.Target.WinKey,player);
                Check(cabin.Progress.HasWinKey && !round.finished,"hidden floor key alone does not win");
                cabin.Interact(CabinInteractable.Target.WinCabinet,player);
                Check(cabin.Progress.FragmentRecovered && round.WonWithFragment && round.finished,"floor key and cabinet win immediately");
                Check(round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Complete,"director completes immediately");
                Check(!round.SimulationRunning && !player.CanAct,"combat stops after puzzle victory");
                round.NightDirector.Tick(10000);round.WinWithFragment();
                Check(round.finished && round.WonWithFragment && round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Complete,"victory remains terminal");
                if(enemy!=null)
                {
                    float health=player.health;enemy.Tick(5);
                    Check(enemy.GetComponent<NavMeshAgent>().isStopped && player.health==health,"enemy cannot continue attack after puzzle victory");
                }
                SceneManager.LoadScene(SceneManager.GetActiveScene().path);
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var fresh=ForestRound.Active;
                        Check(fresh!=null && !fresh.finished && !fresh.WonWithFragment && !fresh.Cabin.Progress.WinKeyPicked && !fresh.Cabin.Progress.FragmentRecovered,"replay resets hidden key/cabinet/victory");
                        Finish(true,"checks="+checks+" night="+SessionState.GetBool(Night,false));
                    }
                    catch(Exception ex){Finish(false,ex.ToString());}
                };
            }
            catch(Exception ex){Finish(false,ex.ToString());}
        }
        static void Finish(bool pass,string message)
        {
            Debug.Log((pass?"CABIN_VICTORY_PASS: ":"CABIN_VICTORY_FAIL: ")+message);
            EditorApplication.Exit(pass?0:1);
        }
    }
}
