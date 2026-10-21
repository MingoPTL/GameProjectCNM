using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    // Optional live QA, kept in Editor so it cannot enter a player build.
    public static class CreatureLiveProbe
    {
        static readonly List<ForestEnemy> enemies=new List<ForestEnemy>();
        static readonly List<Vector3> starts=new List<Vector3>();
        static readonly List<HashSet<ForestEnemy.State>> states=new List<HashSet<ForestEnemy.State>>();
        static double started; static int firstFrame, lastFrame; static float simulated; static ForestRound round;
        public static void Begin()
        {
            if(!Application.isPlaying)throw new System.Exception("Enter Play Mode first.");
            enemies.Clear(); starts.Clear(); states.Clear(); Setup();
            started=EditorApplication.timeSinceStartup;firstFrame=lastFrame=Time.frameCount;simulated=0;EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        }
        static void Setup()
        {
            round=ForestRound.Active;round.Menu.Resume();round.Menu.enabled=false;round.enabled=false;round.player.enabled=false;
            round.player.health=10000;
            var controller=round.player.GetComponent<CharacterController>();controller.enabled=false;
            Vector3 origin=new Vector3(0,round.Landscape.Height(0,-6),-6);round.player.transform.position=origin;
            string[] names={"Soi","ThayMa2","BossNai"};
            for(int i=0;i<3;i++)
            {
                Vector3 p=origin+new Vector3(i==0?-3:i==1?3:0,0,i==2?-14:-9);p.y=round.Landscape.Height(p.x,p.z);
                if(!NavMesh.SamplePosition(p,out NavMeshHit hit,4,ForestNavigation.HumanoidFilter))throw new System.Exception("No probe spawn for "+names[i]);
                var root=new GameObject("Live QA "+names[i]);root.transform.SetParent(round.transform);root.transform.position=hit.position;
                UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Creatures/"+names[i]),root.transform,false);
                var enemy=root.AddComponent<ForestEnemy>();enemy.Initialize(round.NightDirector,(CreatureKind)i);
                enemies.Add(enemy);starts.Add(hit.position);states.Add(new HashSet<ForestEnemy.State>());
            }
            round.player.view.transform.position=origin+new Vector3(9,7,-16);
            round.player.view.transform.LookAt(origin+new Vector3(0,1,-6));Physics.SyncTransforms();
        }
        static void Tick()
        {
            if(!Application.isPlaying||round==null){EditorApplication.update-=Tick;return;}
            // Tool calls can take focus away from Game view and invoke the game's normal
            // auto-pause. This editor-only probe deliberately resumes its controlled run.
            if(!round.IsPlaying)round.Menu.Resume();
            Cursor.lockState=CursorLockMode.Locked;Time.timeScale=1;
            if(lastFrame!=Time.frameCount){if(round.SimulationRunning)simulated+=Time.deltaTime;lastFrame=Time.frameCount;}
            float time=(float)(EditorApplication.timeSinceStartup-started);int frames=Time.frameCount-firstFrame;
            for(int i=0;i<enemies.Count;i++)states[i].Add(enemies[i].CurrentState);
            if(simulated<14&&time<45)return;
            string report="CREATURE_LIVE_QA seconds="+time.ToString("F2")+" simulated="+simulated.ToString("F2")+" frames="+frames+" damage="+(10000-round.player.health);
            for(int i=0;i<enemies.Count;i++)report+="\n"+enemies[i].Kind+" moved="+Vector3.Distance(starts[i],enemies[i].transform.position).ToString("F2")+" states="+string.Join(",",states[i]);
            System.IO.Directory.CreateDirectory("Logs/Creatures");System.IO.File.WriteAllText("Logs/Creatures/live-qa.txt",report);
            Debug.Log(report);round.player.SetInventory(true);EditorApplication.update-=Tick;
        }
    }
}
