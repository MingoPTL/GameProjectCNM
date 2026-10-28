using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    // Only present in BossNaiPractice.unity. Uses the production player and boss.
    public sealed class BossPracticeArena : MonoBehaviour
    {
        public bool invulnerable = true;
        public bool automaticAI = true;
        public bool inspectionLight = true;
        public bool showBossHud = false;
        public string labTitle = "BOSSNAI / ANIMATION & COMBAT LAB";
        public void ToggleBossHud(){showBossHud=!showBossHud;}
        Light fill;
        public ForestEnemy Boss { get; private set; }
        ForestRound round;
        bool stagedAttack;
        GUIStyle title, copy;
        void Start()
        {
            round=GetComponent<ForestRound>();
            Vector3 playerPoint=OnMesh(new Vector3(0,0,-12));
            var motor=round.player.GetComponent<CharacterController>();motor.enabled=false;
            round.player.transform.position=playerPoint;motor.enabled=true;
            round.player.hasGun=round.player.hasRifle=true;round.player.SelectWeapon(true);round.player.LoadMagazine(30);
            round.player.Inventory.TryAdd(SupplyKind.Ammo,240);round.player.Inventory.TryAdd(SupplyKind.Food,5);
            round.player.PracticeInvulnerable=invulnerable;
            Boss=round.NightDirector.BeginBossPractice(OnMesh(playerPoint+Vector3.forward*8));
            if(Boss==null){Debug.LogError("Boss lab could not initialize.",this);enabled=false;return;}
            Boss.transform.LookAt(new Vector3(playerPoint.x,Boss.transform.position.y,playerPoint.z));
            round.SetPracticeNightLighting();round.Menu.Resume();
            fill=new GameObject("Practice inspection light").AddComponent<Light>();fill.transform.SetParent(transform,false);
            fill.type=LightType.Directional;fill.color=new Color(.68f,.78f,1);fill.intensity=.55f;
            fill.transform.rotation=Quaternion.Euler(35,-30,0);fill.enabled=inspectionLight;
            StageAttack(true);
        }
        Vector3 OnMesh(Vector3 p)
        {
            p.y=round.Landscape.Height(p.x,p.z);
            if(NavMesh.SamplePosition(p,out NavMeshHit hit,5,ForestNavigation.HumanoidFilter))return hit.position;
            throw new System.InvalidOperationException("No navigable practice position: "+p);
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F5)){Reload();return;}
            if(round==null || !round.SimulationRunning)return;
            if(Input.GetKeyDown(KeyCode.H))ToggleBossHud();
            if(Input.GetKeyDown(KeyCode.G)){invulnerable=!invulnerable;round.player.PracticeInvulnerable=invulnerable;}
            if(Input.GetKeyDown(KeyCode.L)){inspectionLight=!inspectionLight;fill.enabled=inspectionLight;}
            if(Boss==null)return;
            if(Boss.Health<=0){Boss.enabled=true;return;}
            if(Input.GetKeyDown(KeyCode.F8))
            {
                automaticAI=!automaticAI;stagedAttack=false;Boss.enabled=automaticAI;
                if(!automaticAI)Boss.GetComponent<NavMeshAgent>().isStopped=true;
            }
            if(Input.GetKeyDown(KeyCode.F6))StageAttack(true);
            if(Input.GetKeyDown(KeyCode.F7))StageAttack(false);
            if(stagedAttack && !automaticAI && Boss.CurrentState==ForestEnemy.State.Chase)
            {Boss.enabled=false;Boss.GetComponent<NavMeshAgent>().isStopped=true;stagedAttack=false;}
        }
        void LateUpdate()
        {
            if(round==null || !round.SimulationRunning)return;
            if(invulnerable)round.player.health=100;
            round.player.battery=100;
            if(round.player.ammo<96)round.player.Inventory.TryAdd(SupplyKind.Ammo,96);
        }
        public void StageAttack(bool smash)
        {
            if(Boss==null || Boss.Health<=0 || !round.SimulationRunning)return;
            foreach(var ball in round.GetComponentsInChildren<FireballController>())ball.Cancel();
            Vector3 point=OnMesh(round.player.transform.position+round.player.transform.forward*8);
            Boss.ResetPracticePosition(point);
            Boss.enabled=true;stagedAttack=Boss.StartPracticeAttack(smash);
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
            if(round==null || !round.IsPlaying)return;
            if(title==null)
            {
                title=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(1,.65f,.3f);
                copy=new GUIStyle(GUI.skin.label){fontSize=13};copy.normal.textColor=Color.white;
            }
            float width=Mathf.Min(590,Screen.width-24);
            var old=GUI.color;GUI.color=new Color(0,0,0,.82f);GUI.DrawTexture(new Rect(12,Screen.height-110,width,98),Texture2D.whiteTexture);GUI.color=old;
            GUI.Label(new Rect(24,Screen.height-106,width-20,24),labTitle,title);
            GUI.Label(new Rect(24,Screen.height-80,width-20,22),"F6: dam dat   F7: hai cau lua   F8: AI "+(automaticAI?"ON":"OFF")+"   G: bat tu "+(invulnerable?"ON":"OFF"),copy);
            GUI.Label(new Rect(24,Screen.height-58,width-20,22),"WASD / Shift: di-chay   Chuot: ngam-ban   R: nap   V: FPS/TPS   F5: thu lai",copy);
            GUI.Label(new Rect(24,Screen.height-36,width-20,22),(Boss!=null && Boss.Health>0?"Boss: "+Boss.CurrentState+"   HP: "+Mathf.CeilToInt(Boss.Health):"Boss da bi ha. Nhan F5 de thu lai.")+"   H: thanh mau "+(showBossHud?"ON":"OFF")+"   L: den "+(inspectionLight?"ON":"OFF"),copy);
        }
    }
}
