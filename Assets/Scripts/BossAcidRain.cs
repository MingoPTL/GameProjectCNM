using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival
{
    /// <summary>Schedules a staggered barrage. Each warning locks its target at launch.</summary>
    [DisallowMultipleComponent]
    public sealed class BossAcidRain : MonoBehaviour
    {
        [Header("Barrage")]
        [Range(1,30)] public int shotCount=10;
        [Min(.08f)] public float shotInterval=.28f;
        [Min(0)] public float windup=.85f;
        [Min(1)] public float scatterRadius=7;
        [Min(1)] public int aimedEvery=3;
        [Header("Flight / warning")]
        [Min(.4f)] public float ascentDuration=1.15f;
        [Min(4)] public float fallHeight=18;
        [Min(1)] public float fallSpeed=28;
        [Min(.5f)] public float minimumWarning=1.6f;
        [Header("Damage")]
        [Min(.2f)] public float blastRadius=1.8f;
        [Min(0)] public float damage=22,knockback=4.5f;
        [Min(.1f)] public float poolLifetime=5;
        [Min(0)] public float poolDamagePerSecond=8;
        public LayerMask groundMask=~0,targetMask=~0;
        [Header("Optional overrides; existing toxic assets are loaded if empty")]
        public Transform abdomenSocket;
        public Vector3 abdomenOffset=new Vector3(0,.62f,-.18f);
        public AcidRaindrop projectilePrefab;
        public GameObject impactPrefab;
        public AcidPool poolPrefab;

        public bool IsCasting { get; private set; }
        public int ShotsLaunched { get; private set; }
        public float CastAge { get; private set; }
        public float LaunchPulse { get; private set; }
        public int ActiveDrops { get { drops.RemoveAll(d=>d==null||d.Spent||d.Deflected);return drops.Count; } }
        public Vector3 LaunchPosition=>abdomenSocket!=null?abdomenSocket.TransformPoint(abdomenOffset):transform.TransformPoint(new Vector3(0,3.5f,-.5f));
        public bool Paused=>Time.timeScale<=0||(boss!=null&&!boss.Running)||(ForestRound.Active!=null&&!ForestRound.Active.SimulationRunning);
        SpiderBossCombat boss;
        Light glandGlow;
        Survivor target;
        int attempted;
        readonly List<AcidRaindrop> drops=new List<AcidRaindrop>();
        readonly List<Vector3> marked=new List<Vector3>();

        public void Initialize(SpiderBossCombat owner)
        {
            boss=owner;
            if(abdomenSocket==null&&owner!=null&&owner.rig!=null&&owner.rig.bones.Length>2)abdomenSocket=owner.rig.bones[2];
            LoadDefaultAssets();
            if(glandGlow==null)
            {
                glandGlow=new GameObject("Abdomen / acid pressure glow").AddComponent<Light>();
                glandGlow.transform.SetParent(transform,false);glandGlow.color=new Color(.38f,1,.09f);
                glandGlow.range=4;glandGlow.intensity=0;glandGlow.shadows=LightShadows.None;
            }
        }
        public bool TryCast(Survivor player)
        {
            if(IsCasting||ActiveDrops>0||player==null||Paused||(boss!=null&&boss.Health<=0))return false;
            LoadDefaultAssets();
            target=player;CastAge=0;ShotsLaunched=attempted=0;LaunchPulse=0;marked.Clear();IsCasting=true;
            return true;
        }
        void LoadDefaultAssets()
        {
            if(impactPrefab==null)impactPrefab=Resources.Load<GameObject>("ToxicBall/AcidExplosion");
            if(poolPrefab==null)poolPrefab=Resources.Load<GameObject>("ToxicBall/AcidPool")?.GetComponent<AcidPool>();
        }
        void Update()=>Tick(Time.deltaTime);
        public void Tick(float dt)
        {
            if(Paused||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(boss!=null&&boss.Health<=0){Cancel();return;}
            LaunchPulse=Mathf.Max(0,LaunchPulse-dt*5);
            if(glandGlow!=null){glandGlow.transform.position=LaunchPosition;glandGlow.intensity=IsCasting?Mathf.Clamp01(CastAge/Mathf.Max(.1f,windup))*1.2f+LaunchPulse*2:0;}
            if(!IsCasting)return;
            if(target==null||target.health<=0){Cancel();return;}
            CastAge+=dt;
            int count=Mathf.Clamp(shotCount,1,30);
            while(attempted<count&&CastAge>=windup+attempted*Mathf.Max(.08f,shotInterval))
            {
                int index=attempted++;
                if(!TryTarget(index,out RaycastHit ground))continue;
                var drop=projectilePrefab!=null?Instantiate(projectilePrefab):new GameObject("Acid rain / "+(index+1)).AddComponent<AcidRaindrop>();
                drop.transform.position=LaunchPosition;
                float height=Mathf.Max(4,fallHeight),speed=Mathf.Max(1,fallSpeed);
                // Include travel time in the warning; never let a faster fall shorten the dodge window.
                float rise=Mathf.Max(.4f,Mathf.Max(ascentDuration,minimumWarning-height/speed));
                drop.Launch(this,ground,rise,height,speed);
                drops.Add(drop);marked.Add(ground.point);ShotsLaunched++;LaunchPulse=1;
            }
            if(attempted>=count&&CastAge>=windup+(count-1)*Mathf.Max(.08f,shotInterval)+.6f)IsCasting=false;
        }
        bool TryTarget(int index,out RaycastHit ground)
        {
            Vector3 center=target.transform.position;
            for(int attempt=0;attempt<24;attempt++)
            {
                bool aimed=index%Mathf.Max(1,aimedEvery)==0&&attempt==0;
                Vector2 offset=aimed?Vector2.zero:Random.insideUnitCircle*Mathf.Max(1,scatterRadius);
                Vector3 point=center+new Vector3(offset.x,0,offset.y);
                // On the production map, choose a walkable floor rather than a tree or roof.
                if(boss!=null)
                {if(!NavMesh.SamplePosition(point,out var nav,1.8f,ForestNavigation.HumanoidFilter))continue;point=nav.position;}
                if(!AcidPool.TryGround(point+Vector3.up*1.2f,3,groundMask,out ground))continue;
                if(Mathf.Abs(ground.point.y-center.y)>2.5f)continue;
                bool crowded=false;
                if(!aimed&&attempt<18)foreach(var p in marked)if((p-ground.point).sqrMagnitude<blastRadius*blastRadius*1.7f){crowded=true;break;}
                if(!crowded)return true;
            }
            return AcidPool.TryGround(center+Vector3.up*.8f,2,groundMask,out ground);
        }
        public void Cancel()
        {
            IsCasting=false;LaunchPulse=0;if(glandGlow!=null)glandGlow.intensity=0;
            foreach(var drop in drops)if(drop!=null&&!drop.Deflected)drop.Cancel();
            drops.Clear();
        }
        void OnDisable()=>Cancel();
        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.4f,1,.1f);Gizmos.DrawWireSphere(LaunchPosition,.15f);
            Gizmos.DrawLine(LaunchPosition,LaunchPosition+Vector3.up*2);
        }
    }
}
