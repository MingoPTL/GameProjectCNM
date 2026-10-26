using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ForestSurvival.Editor
{
    public static class BossNaiTrialValidation
    {
        const string Output="Logs/BossNaiTrial";
        [MenuItem("Forest Survival/Wendigo/New Model Trial/Validate Assets")]
        public static void Assets()
        {
            var original=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(BossNaiTrialBuilder.BaselinePath);
            var trial=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(BossNaiTrialBuilder.Folder+"/TrialConfig.asset");
            Require(trial!=null && trial!=original,"Separate config");
            Require(trial.hunterPrefab!=original.hunterPrefab,"Separate model");
            Require(trial.fireballPrefab!=original.fireballPrefab,"Separate fireball");
            foreach(var f in typeof(FirstNightConfig).GetFields())
            {
                if(f.Name=="hunterPrefab"||f.Name=="fireballPrefab"||f.Name=="bossFireballKnockback"
                    ||f.Name=="bossScale"||f.Name=="rangedSpeed"||f.Name=="bossMeleeSpeed")continue;
                var a=f.GetValue(original);var b=f.GetValue(trial);
                if(a is Array aa && b is Array bb)Require(aa.Cast<object>().SequenceEqual(bb.Cast<object>()),f.Name);
                else Require(Equals(a,b),"Unchanged gameplay: "+f.Name);
            }
            Require(Mathf.Approximately(original.bossFireballKnockback,3),"Original knockback preserved");
            Require(Mathf.Approximately(trial.bossFireballKnockback,3.9f),"Trial knockback +30%");
            Require(Mathf.Approximately(trial.bossScale,original.bossScale*.7f),"Trial size -30%");
            Require(Mathf.Approximately(trial.bossMeleeSpeed,1.7f),"Claw speed +70%");
            Require(Mathf.Approximately(trial.rangedSpeed,original.rangedSpeed*1.5f),"Flight speed +50%");
            var projectile=trial.fireballPrefab.GetComponent<FireballController>();
            var originalProjectile=original.fireballPrefab.GetComponent<FireballController>();
            Require(projectile.spinDegreesPerSecond==originalProjectile.spinDegreesPerSecond*1.4f,"Spin +40%");
            Require(Mathf.Approximately(projectile.speed,trial.rangedSpeed),"Prefab flight speed matches boss");
            var rig=trial.hunterPrefab.GetComponent<CreatureRig>();
            Require(rig.compactBossMelee && !original.hunterPrefab.GetComponent<CreatureRig>().compactBossMelee,"Trial melee isolated");
            Require(rig.bones.Length==58 && rig.bones.All(b=>b!=null),"Complete rig");
            var skins=rig.GetComponentsInChildren<SkinnedMeshRenderer>();
            Require(skins.Length==3,"Three LODs");
            foreach(var skin in skins)
            {
                var mesh=skin.sharedMesh;
                Require(mesh.bindposes.Length==58,"Bind poses");
                Require(mesh.colors.Length==mesh.vertexCount,"Chest mask");
                foreach(var w in mesh.boneWeights)
                    Require(Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)<.001f,"Normalized weights");
                Require(skin.sharedMaterial==rig.bossLavaMaterial,"Preserve new textures at runtime");
            }
            float oldHeight=original.hunterPrefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.bounds.size.y*original.bossScale;
            float newHeight=skins[0].sharedMesh.bounds.size.y*trial.bossScale;
            Require(Mathf.Abs(oldHeight*.7f-newHeight)<.035f,"Measured height -30%");
            var impact=trial.fireballPrefab.GetComponent<FireballController>().impactPrefab;
            var oldImpact=original.fireballPrefab.GetComponent<FireballController>().impactPrefab;
            Require(impact!=oldImpact && impact.transform.localScale==oldImpact.transform.localScale*2.8f,"Explosion +40% on previous x2");
            Require(impact.GetComponentsInChildren<ParticleSystem>().All(p=>p.main.scalingMode==ParticleSystemScalingMode.Hierarchy),"Particles inherit explosion scale");
            var dependencies=AssetDatabase.GetDependencies(BossNaiTrialBuilder.ScenePath,true);
            Require(!dependencies.Any(p=>p.EndsWith("NewBoss.fbx",StringComparison.OrdinalIgnoreCase)),"Trial runs without source FBX");
            Require(!EditorBuildSettings.scenes.Any(s=>s.path==BossNaiTrialBuilder.ScenePath),"Trial not added to production build scenes");
            ValidateSkinning(trial.hunterPrefab);
            string report="TRIAL_ASSETS_PASS oldHeight="+oldHeight.ToString("F3")+" newHeight="+newHeight.ToString("F3")+" bones=58 lods=3 HP="+trial.hunterHealth+" knockback=3.9 explosionScale=2.8 flightSpeed="+trial.rangedSpeed+" spin="+projectile.spinDegreesPerSecond;
            Directory.CreateDirectory(Output);File.WriteAllText(Output+"/assets-validation.txt",report);Debug.Log(report);
        }
        static void Require(bool condition,string detail){if(!condition)throw new Exception("TRIAL_VALIDATION_FAIL: "+detail);}

        [MenuItem("Forest Survival/Wendigo/New Model Trial/Validate Main Game (Fresh Forest Play Mode)")]
        public static void MainGame()
        {
            Require(Application.isPlaying && SceneManager.GetActiveScene().path=="Assets/Scenes/ForestPrototype.unity","Fresh main-game session required");
            FirstNightValidation.FlowToDeer();
            var round=ForestRound.Active;var boss=round.NightDirector.Boss;
            var game=Resources.Load<FirstNightConfig>("FirstNight");
            var trial=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(BossNaiTrialBuilder.Folder+"/TrialConfig.asset");
            Require(round.NightDirector.Config==game,"Main game uses production configuration");
            Require(game.hunterPrefab==trial.hunterPrefab && game.fireballPrefab==trial.fireballPrefab,"New model and fireball promoted");
            Require(Mathf.Approximately(game.bossScale,1.12f) && Mathf.Approximately(game.rangedSpeed,13.5f),"Approved scale and projectile speed");
            var rig=boss.GetComponentInChildren<CreatureRig>();
            Require(rig.compactBossMelee && rig.bossLavaMaterial==trial.hunterPrefab.GetComponent<CreatureRig>().bossLavaMaterial,"New rig and chest material spawned");
            Require(Mathf.Abs(boss.AttackDuration-1.75f/1.7f)<.0001f,"Main-game claw speed +70%");
            Require(Mathf.Approximately(rig.transform.localScale.y,game.bossScale),"Spawn scale applied");
            FirstNightValidation.BossAndVictory();
            const string report="MAIN_GAME_NEW_DEER_PASS waves -> new deer -> dawn -> victory; scale=1.12 clawDuration=1.029 speed=1.7x";
            Directory.CreateDirectory(Output);File.WriteAllText(Output+"/main-game-validation.txt",report);Debug.Log(report);
        }

        [MenuItem("Forest Survival/Wendigo/New Model Trial/Validate Melee (Play Mode)")]
        public static void Melee()
        {
            Require(Application.isPlaying && SceneManager.GetActiveScene().path==BossNaiTrialBuilder.ScenePath,"Play trial arena first");
            var round=ForestRound.Active;var lab=round.GetComponent<BossPracticeArena>();
            var boss=lab.Boss;var rig=boss.GetComponentInChildren<CreatureRig>();
            round.Menu.Resume();round.Menu.enabled=false;round.enabled=false;lab.enabled=false;
            round.player.enabled=false;round.player.PracticeInvulnerable=false;boss.enabled=false;
            foreach(var ball in round.GetComponentsInChildren<FireballController>())ball.Cancel();
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var begin=typeof(ForestEnemy).GetMethod("BeginAttack",flags);
            var variantField=typeof(ForestEnemy).GetField("attackVariant",flags);
            var immunity=typeof(Survivor).GetField("impactRecoveryUntil",flags);
            var camera=new GameObject("Melee validation camera").AddComponent<Camera>();
            camera.CopyFrom(round.player.view);camera.enabled=false;
            var report=new System.Text.StringBuilder("TRIAL_MELEE_PASS ");
            try
            {
                for(int variant=0;variant<2;variant++)
                foreach(float distance in new[]{boss.MeleeRange,3.6f})
                {
                    Vector3 point=round.player.transform.position+round.player.transform.forward*distance;
                    NavMeshHit nav;Require(NavMesh.SamplePosition(point,out nav,2,NavMesh.AllAreas),"Melee test point");
                    boss.ResetPracticePosition(nav.position);
                    round.player.health=1000;immunity.SetValue(round.player,0f);
                    variantField.SetValue(boss,variant-1);begin.Invoke(boss,null);
                    Require(Mathf.Abs(boss.AttackDuration-1.75f/1.7f)<.0001f,"Attack duration follows 1.7x speed");
                    float hitPhase=-1;
                    int attackFrames=Mathf.CeilToInt(boss.AttackDuration*60);
                    for(int frame=0;frame<=attackFrames;frame++)
                    {
                        boss.Tick(1f/60);
                        if(hitPhase<0 && round.player.health<1000)hitPhase=boss.AttackProgress;
                        if(frame==Mathf.FloorToInt(attackFrames*.55f) && distance<2)
                        {
                            camera.transform.position=boss.transform.TransformPoint(new Vector3(-4,2.8f,5.5f));
                            camera.transform.LookAt(boss.transform.position+Vector3.up*1.8f);camera.fieldOfView=46;
                            BossPoseCapture.Capture(rig,camera,Output+"/live_melee_"+variant+".png");
                        }
                    }
                    float damage=1000-round.player.health;
                    Require(Mathf.Approximately(damage,distance<2?boss.AttackDamage:0),"Melee damage/range variant "+variant+" distance "+distance+" damage "+damage);
                    if(distance<2)Require(hitPhase>=.4f && hitPhase<=.68f,"Hit follows visible claw swing");
                    report.Append("hand="+variant+" distance="+distance.ToString("F2")+" damage="+damage+" phase="+hitPhase.ToString("F2")+" duration="+boss.AttackDuration.ToString("F3")+"; ");
                }
                File.WriteAllText(Output+"/melee-validation.txt",report.ToString());Debug.Log(report);
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                round.player.health=100;round.player.PracticeInvulnerable=true;round.player.enabled=true;
                round.enabled=true;round.Menu.enabled=true;lab.enabled=true;lab.invulnerable=true;
                lab.automaticAI=false;boss.enabled=false;
            }
        }

        static void ValidateSkinning(GameObject prefab)
        {
            var instance=Object.Instantiate(prefab);
            var baked=new Mesh();
            try
            {
                var rig=instance.GetComponent<CreatureRig>();
                var skin=instance.GetComponentInChildren<SkinnedMeshRenderer>();
                var source=skin.sharedMesh.vertices;var triangles=skin.sharedMesh.triangles;
                rig.Sample(0,ForestEnemy.State.Chase,0,0,0);
                int[] limbStarts={6,7,9,10,12,13,15,16};
                var lengths=limbStarts.Select(i=>Vector3.Distance(rig.bones[i].position,rig.bones[i+1].position)).ToArray();
                // Catch the hip/claw weight leakage that previously stretched edges
                // by almost a metre when the arms moved away from the legs.
                foreach(var state in new[]{ForestEnemy.State.Attack,ForestEnemy.State.Ranged,
                    ForestEnemy.State.DashWarning,ForestEnemy.State.Dash,ForestEnemy.State.GroundSmash})
                foreach(float phase in new[]{.1f,.3f,.5f,.7f,.9f})
                for(int variant=0;variant<(state==ForestEnemy.State.Attack?2:1);variant++)
                {
                    rig.SmashGroundTarget=new Vector3(0,.025f,1.2f);
                    rig.Sample(0,state,phase,variant,0);skin.BakeMesh(baked);var posed=baked.vertices;
                    if(state==ForestEnemy.State.Attack)
                    {
                        Require(Quaternion.Angle(instance.transform.rotation,rig.bones[39].rotation)<22,"Melee torso stays upright");
                        for(int l=0;l<limbStarts.Length;l++)
                        {
                            int first=limbStarts[l];
                            Require(Mathf.Abs(Vector3.Distance(rig.bones[first].position,rig.bones[first+1].position)-lengths[l])<.001f,"Melee limb length preserved");
                        }
                    }
                    for(int i=0;i<triangles.Length;i+=3)
                    for(int edge=0;edge<3;edge++)
                    {
                        int a=triangles[i+edge],b=triangles[i+(edge+1)%3];
                        float growth=Vector3.Distance(posed[a],posed[b])-Vector3.Distance(source[a],source[b]);
                        if(float.IsNaN(growth)||growth>=.4f)
                            throw new Exception("TRIAL_VALIDATION_FAIL: Skin spike "+state+" phase "+phase);
                    }
                }
            }
            finally{Object.DestroyImmediate(baked);Object.DestroyImmediate(instance);}
        }

        static BossPracticeArena lab;
        static ForestRound round;
        static ForestEnemy boss;
        static CreatureRig rig;
        static Camera captureCamera;
        static float started,releaseAt,minCharge,maxCharge,maxFlash,maxForce,maxDisplacement,maxChest,lastMotorTime,fireballDamage;
        static int initialSmashes,stage;
        static Vector3 playerStart;
        static double wallStarted;
        static bool chargeShot,windShot,airShot,impactShot;
        static readonly HashSet<int> released=new HashSet<int>(),impacts=new HashSet<int>();
        static readonly HashSet<int> previousImpacts=new HashSet<int>();

        [MenuItem("Forest Survival/Wendigo/New Model Trial/Validate Live Combat (Play Mode)")]
        public static void BeginLive()
        {
            Require(Application.isPlaying && SceneManager.GetActiveScene().path==BossNaiTrialBuilder.ScenePath,"Play trial arena first");
            Assets();
            EditorApplication.update-=Tick;
            round=ForestRound.Active;lab=round.GetComponent<BossPracticeArena>();boss=lab.Boss;
            Require(boss!=null,"Trial boss spawned");rig=boss.GetComponentInChildren<CreatureRig>();
            lab.automaticAI=false;lab.enabled=false;lab.invulnerable=false;
            round.player.PracticeInvulnerable=false;round.player.health=10000;round.player.enabled=false;
            round.enabled=false;round.Menu.Resume();round.Menu.enabled=false;
            captureCamera=new GameObject("Trial validation camera").AddComponent<Camera>();
            captureCamera.CopyFrom(round.player.view);captureCamera.enabled=false;
            minCharge=100;maxCharge=maxFlash=maxForce=maxDisplacement=maxChest=0;releaseAt=-1;
            chargeShot=windShot=airShot=impactShot=false;stage=0;released.Clear();impacts.Clear();
            previousImpacts.Clear();
            foreach(var fx in Object.FindObjectsByType<FireballImpact>(FindObjectsSortMode.None))
                previousImpacts.Add(fx.GetInstanceID());
            playerStart=round.player.transform.position;initialSmashes=boss.SmashImpactCount;
            Application.runInBackground=true;Time.timeScale=1;
            lab.StageAttack(false);
            started=Time.time;wallStarted=EditorApplication.timeSinceStartup;
            lastMotorTime=Time.time;fireballDamage=0;
            EditorApplication.update+=Tick;
        }
        static void Tick()
        {
            if(!Application.isPlaying||round==null||boss==null){Cleanup();return;}
            // Keep a validation run advancing when the editor loses focus to a tool.
            round.Menu.Resume();Cursor.lockState=CursorLockMode.Locked;
            float time=Time.time-started;
            if(EditorApplication.timeSinceStartup-wallStarted>60){Finish(false,"wall-clock timeout");return;}
            if(stage==0)
            {
                maxFlash=Mathf.Max(maxFlash,round.player.DamageFlash);
                maxForce=Mathf.Max(maxForce,round.player.KnockbackVelocity.magnitude);
                // Use the same collision-aware motor path while leaving camera/input stable.
                round.player.GetComponent<CharacterController>().Move(round.player.ConsumeKnockbackStep(Time.time-lastMotorTime));
                lastMotorTime=Time.time;
                maxDisplacement=Mathf.Max(maxDisplacement,Vector3.ProjectOnPlane(round.player.transform.position-playerStart,Vector3.up).magnitude);
                foreach(var ball in Object.FindObjectsByType<FireballController>(FindObjectsSortMode.None))
                {
                    if(ball.IsCharging)
                    {minCharge=Mathf.Min(minCharge,ball.transform.localScale.x);maxCharge=Mathf.Max(maxCharge,ball.transform.localScale.x);}
                    else {released.Add(ball.GetInstanceID());if(releaseAt<0)releaseAt=time;boss.enabled=false;}
                }
                foreach(var fx in Object.FindObjectsByType<FireballImpact>(FindObjectsSortMode.None))
                    if(!previousImpacts.Contains(fx.GetInstanceID()))impacts.Add(fx.GetInstanceID());
                if(!chargeShot && time>1.7f && time<2){Capture("live_fireball_charge");chargeShot=true;}
                if(time>5)
                {
                    bool fireOK=released.Count==2&&impacts.Count==2&&releaseAt>=1.95f&&releaseAt<2.35f
                        &&minCharge<.5f&&maxCharge>2&&maxFlash>.7f&&maxForce>3.5f&&maxDisplacement>.25f&&round.player.health<10000;
                    if(!fireOK){Finish(false,"fireball phase");return;}
                    fireballDamage=10000-round.player.health;
                    stage=1;started=Time.time;lab.StageAttack(true);
                }
            }
            else
            {
                var block=new MaterialPropertyBlock();rig.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(block);
                maxChest=Mathf.Max(maxChest,block.GetFloat("_LavaPower"));
                if(!windShot&&boss.CurrentState==ForestEnemy.State.DashWarning&&boss.AttackProgress>.7f)
                {Capture("live_red_chest_windup");windShot=true;}
                if(!airShot&&boss.IsAirborne&&boss.AttackProgress>.43f)
                {Capture("live_airborne");airShot=true;}
                if(!impactShot&&boss.SmashImpactCount>initialSmashes&&boss.CurrentState==ForestEnemy.State.GroundSmash)
                {Capture("live_ground_smash");impactShot=true;}
                if(time>5.5f)
                    Finish(boss.SmashImpactCount==initialSmashes+1&&boss.LeapPeakHeight>3&&maxChest>.9f&&windShot&&airShot&&impactShot,"smash phase");
            }
        }
        static void Capture(string name)
        {
            Vector3 focus=boss.transform.position+Vector3.up*2.5f;
            captureCamera.transform.position=boss.transform.position+boss.transform.rotation*new Vector3(-8,5.5f,11);
            captureCamera.transform.LookAt(focus);captureCamera.fieldOfView=48;
            BossPoseCapture.Capture(rig,captureCamera,Output+"/"+name+".png");
        }
        static void Finish(bool pass,string detail)
        {
            string report=(pass?"TRIAL_LIVE_PASS":"TRIAL_LIVE_FAIL")+" "+detail+" launched="+released.Count+" impacts="+impacts.Count
                +" release="+releaseAt.ToString("F3")+" chargeScale="+minCharge.ToString("F2")+".."+maxCharge.ToString("F2")
                +" fireballDamage="+fireballDamage+" totalDamage="+(10000-round.player.health)+" fireballKnockback="+maxForce.ToString("F2")+" displacement="+maxDisplacement.ToString("F2")
                +" redFlash="+maxFlash.ToString("F2")+" chestPower="+maxChest.ToString("F2")
                +" smashes="+(boss.SmashImpactCount-initialSmashes)+" leapPeak="+boss.LeapPeakHeight.ToString("F2");
            File.WriteAllText(Output+"/live-validation.txt",report);Debug.Log(report);
            boss.enabled=false;round.player.enabled=true;round.enabled=true;round.Menu.enabled=true;
            lab.enabled=true;lab.invulnerable=true;round.player.PracticeInvulnerable=true;round.player.health=100;
            round.Menu.Resume();Cleanup();
        }
        static void Cleanup()
        {
            EditorApplication.update-=Tick;
            if(captureCamera!=null)Object.DestroyImmediate(captureCamera.gameObject);
        }
    }
}
