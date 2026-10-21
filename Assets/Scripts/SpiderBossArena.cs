using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    [RequireComponent(typeof(ForestRound))]
    public sealed class SpiderBossArena : MonoBehaviour
    {
        public bool invulnerable=true,showBossHud=false;
        public SpiderBossCombat Boss {get;private set;}
        public ForestRound Round {get;private set;}
        void Start()
        {
            Round=GetComponent<ForestRound>();var player=Round.player;
            var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=OnMesh(new Vector3(0,0,-14));cc.enabled=true;
            player.hasGun=player.hasRifle=player.hasKnife=true;player.SelectWeapon(true);player.LoadMagazine(30);player.Inventory.TryAdd(SupplyKind.Ammo,240);player.Inventory.TryAdd(SupplyKind.Food,5);player.PracticeInvulnerable=invulnerable;
            Boss=Round.NightDirector.BeginSpiderPractice(OnMesh(new Vector3(0,0,-2)));
            if(Boss==null){Debug.LogError("Spider arena failed to initialize");enabled=false;return;}
            Boss.transform.rotation=Quaternion.LookRotation(Vector3.back);Round.SetPracticeNightLighting();Round.Menu.Resume();
            var fill=new GameObject("Spider arena inspection light").AddComponent<Light>();fill.transform.SetParent(transform);fill.type=LightType.Directional;fill.intensity=.8f;fill.color=new Color(.76f,.86f,.8f);fill.transform.rotation=Quaternion.Euler(50,-30,0);
        }
        Vector3 OnMesh(Vector3 p)
        {p.y=Round.Landscape.Height(p.x,p.z);if(NavMesh.SamplePosition(p,out var hit,5,ForestNavigation.HumanoidFilter))return hit.position;throw new System.InvalidOperationException("No spider arena NavMesh at "+p);}
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F5)){Reload();return;}
            if(Round==null||!Round.SimulationRunning)return;
            if(Input.GetKeyDown(KeyCode.G)){invulnerable=!invulnerable;Round.player.PracticeInvulnerable=invulnerable;}
            if(Input.GetKeyDown(KeyCode.H))showBossHud=!showBossHud;
            if(Boss==null)return;
            if(Input.GetKeyDown(KeyCode.F8))Boss.automaticAI=!Boss.automaticAI;
            if(Input.GetKeyDown(KeyCode.F7))Boss.StartToxic();
            if(Input.GetKeyDown(KeyCode.F6))Boss.StartMelee();
            if(Input.GetKeyDown(KeyCode.F9))Boss.StartAcidRain();
            Round.player.battery=100;if(Round.player.ammo<96)Round.player.Inventory.TryAdd(SupplyKind.Ammo,96);
        }
        void Reload()
        {
            Time.timeScale=1;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
#endif
        }
        void OnGUI()
        {
            if(Round==null||!Round.IsPlaying)return;
            GUI.Box(new Rect(12,126,600,74),"");
            GUI.Label(new Rect(24,128,580,22),"BOSS NHEN | F6: can chien | F7: cau doc | F9: MUA AXIT (10 vien)");
            GUI.Label(new Rect(24,150,580,22),"F8: AI "+(Boss!=null&&Boss.automaticAI?"ON":"OFF")+" | G: bat tu "+(invulnerable?"ON":"OFF")+" | F5: choi lai | H: thanh mau");
            GUI.Label(new Rect(24,172,580,22),"Ne vong tron do, tranh vung axit xanh | "+(Boss!=null&&Boss.Health>0?Boss.CurrentState+" — "+Mathf.CeilToInt(Boss.Health)+" HP":"DA HA BOSS"));
        }
    }
}
