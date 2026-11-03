using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    [InitializeOnLoad]
    public static class BloodwoodIntroValidation
    {
        const string Key = "Bloodwood.Intro.Validation";
        static int frames;
        static double start;
        static readonly float[] shotTimes = { 8, 20, 41, 60, 75.1f, 83.1f, 83.8f, 84.6f, 85.4f, 91, 110, 124, 134, 140 };
        static float fov;
        static Color ambient;
        static BloodwoodIntroValidation() { EditorApplication.update += Update; start = EditorApplication.timeSinceStartup; }
        public static void Run()
        {
            ShaderUtil.allowAsyncCompilation=false;
            start = EditorApplication.timeSinceStartup;
            SessionState.SetBool(Key+"LanguageExists",PlayerPrefs.HasKey("ForestSurvival.Language"));
            SessionState.SetString(Key+"Language",PlayerPrefs.GetString("ForestSurvival.Language","en"));
            GameLanguage.SetVietnamese(false);
            SessionState.SetInt(Key,-1);
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            EditorApplication.isPlaying = true;
        }
        static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
        static void Update()
        {
            int stage=SessionState.GetInt(Key,0); if(stage==0)return;
            if(EditorApplication.timeSinceStartup-start>180){Finish(false,"timeout");return;}
            if(!EditorApplication.isPlaying || ForestRound.Active==null || ++frames<15)return;
            try
            {
                var round=ForestRound.Active;
                if(stage==-1)
                {
                    if(!Application.isBatchMode){var game=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));game.Show();game.Focus();}
                    ScreenCapture.CaptureScreenshot("Logs/Intro/english-title.png");SessionState.SetInt(Key,-2);frames=0;
                }
                else if(stage==-2)
                {
                    Check(!GameLanguage.Vietnamese,"English default not loaded");
                    GameLanguage.SetVietnamese(true);GameLanguage.Load();
                    Check(GameLanguage.Vietnamese&&GameLanguage.Text("HEALTH")=="SINH LỰC","language persistence or HUD translation failed");
                    Check(GameLanguage.Text("WAVE 2 / 3   ·   8 HOSTILES")=="ĐỢT 2 / 3   ·   8 QUÁI","dynamic wave translation failed");
                    Check(GameLanguage.Text("[E] Pick up MED INJECTOR ×2")=="[E] Nhặt ỐNG TIÊM HỒI MÁU ×2","pickup translation failed");
                    Check(GameLanguage.Text("PICKED UP: BATTERY x2 - B: replace cell")=="ĐÃ NHẶT: PIN x2 - B: thay pin","numeric pickup prefix translation failed");
                    typeof(GameMenu).GetMethod("OpenSettings",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(round.Menu,null);
                    ScreenCapture.CaptureScreenshot("Logs/Intro/vietnamese-settings.png");SessionState.SetInt(Key,-3);frames=0;
                }
                else if(stage==-3)
                {
                    typeof(GameMenu).GetMethod("CloseSettings",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(round.Menu,null);
                    ScreenCapture.CaptureScreenshot("Logs/Intro/vietnamese-title.png");SessionState.SetInt(Key,-4);frames=0;
                }
                else if(stage==-4)
                {
                    GameLanguage.SetVietnamese(false);GameLanguage.Load();Check(!GameLanguage.Vietnamese,"English switch not persisted");
                    SessionState.SetInt(Key,1);frames=0;
                }
                else if(stage==1)
                {
                    fov=round.player.view.fieldOfView;ambient=RenderSettings.ambientLight;
                    round.Menu.BeginIntro();
                    var intro=round.GetComponent<BloodwoodIntro>();
                    Check(intro!=null&&intro.Playing,"intro did not start");
                    Check(!round.IsPlaying&&!round.SimulationRunning&&Time.timeScale==0,"gameplay not paused");
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,true);
                    var clips=(AudioClip[])typeof(BloodwoodIntro).GetField("clips",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(intro);
                    Check(clips.Length==14,"expected 14 mission voice clips");
                    for(int i=0;i<clips.Length;i++)Check(clips[i]!=null&&clips[i].length<=intro.Dialogue.cues[i].end-intro.Dialogue.cues[i].start,"missing voice or voice longer than slot: "+i);
                    for(int i=0;i<clips.Length;i++)Check(intro.Dialogue.cues[i].voice=="User supplied English recording","legacy synthesized voice metadata remains");
                    Check(clips[8].length>4.4f&&intro.Dialogue.cues[8].end-intro.Dialogue.cues[8].start>5,"longer user take 09 cut off");
                    Check(Resources.Load<AudioClip>("Intro/Sound/LabDistress").length>=23,"lab distress sound bed missing");
                    Check(intro.Aircraft!=null&&intro.Aircraft.GetComponentsInChildren<Renderer>().Length>100,"troop compartment missing");
                    Check(intro.Aircraft.InteriorDetailCount>500&&intro.Aircraft.InteriorBatchCount<20,"cabin fittings missing or not batched");
                    Check(intro.Aircraft.WindowCount==8,"aircraft windows missing");
                    var watcher=UnityEngine.Object.FindFirstObjectByType<IntroForestWatcher>(FindObjectsInactive.Include);
                    Check(watcher!=null&&watcher.EyeCount==2,"antlered watcher or small eyes missing");
                    Check(watcher.MistLayerCount==7,"expanded watcher mist missing");
                    Check(Resources.Load<AudioClip>("Intro/Sound/WatcherBreathing").length>=24,"watcher breath/growl cue missing");
                    Check(Mathf.Abs(BloodwoodIntro.FlightDuration-4f/3)<.001f,"flight duration is not 3x faster");
                    Vector3 pathA=intro.ProjectilePoint(BloodwoodIntro.LaunchTime),pathB=intro.ProjectilePoint(84),mid=intro.ProjectilePoint(BloodwoodIntro.LaunchTime+BloodwoodIntro.FlightDuration*.5f);
                    Check(Vector3.Distance(mid,(pathA+pathB)*.5f)<.001f,"flight is not straight with constant speed");
                    for(int i=0;i<intro.Dialogue.cues.Length;i++)Check(!string.IsNullOrEmpty(intro.Dialogue.cues[i].textVi),"Vietnamese subtitle missing: "+i);
                    Check(round.Cabin.GetComponentInChildren<AircraftSet>().IsWreck,"crash shelter missing");
                    Check(RenderSettings.skybox.GetFloat("_Night")==1,"intro sky is not night");
                    var focus=typeof(BloodwoodIntro).GetMethod("OnApplicationFocus",BindingFlags.Instance|BindingFlags.NonPublic);
                    focus.Invoke(intro,new object[]{false});intro.Tick(3);Check(intro.Elapsed==0,"lost focus did not pause timeline");
                    focus.Invoke(intro,new object[]{true});
                    intro.Tick(shotTimes[0]);
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,false);
                    Check(round.NightDirector.PhaseTime==0,"intro consumed day time");
                    if (!Application.isBatchMode)
                    {
                        var game = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                        game.Show(); game.Focus();
                    }
                    ScreenCapture.CaptureScreenshot("Logs/Intro/shot-0.png");
                    SessionState.SetInt(Key,2);frames=0;
                }
                else if(stage>=2 && stage<=shotTimes.Length)
                {
                    var intro=round.GetComponent<BloodwoodIntro>();
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,true);
                    intro.Tick(Mathf.Max(.001f,shotTimes[stage-1]-intro.Elapsed));
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,false);
                    if(stage==8||stage==9)
                    {
                        foreach(string field in new[]{"blast","engineFire"})
                        {
                            var effect=(GameObject)typeof(BloodwoodIntro).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(intro);
                            foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>()){ps.Simulate(intro.Elapsed-84,false,true);ps.Play(false);}
                        }
                    }
                    GameLanguage.SetVietnamese(stage==2||stage==3||stage==13);
                    if(stage==2)
                    {
                        Check(intro.LabRecordingActive,"Emma lab sound bed did not start");
                        var voice=(AudioSource)typeof(BloodwoodIntro).GetField("voice",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(intro);
                        Check(voice.clip==Resources.Load<AudioClip>("Intro/MissionVoice/RAVEN_02"),"Vietnamese selected a different spoken voice");
                        Check(GameLanguage.Vietnamese&&!string.IsNullOrEmpty(intro.Dialogue.cues[1].textVi),"Vietnamese captions lost");
                    }
                    if(stage==3)Check(!intro.LabRecordingActive,"lab sound leaked into Bale's conversation");
                    if(stage==5)
                    {
                        var watcher=UnityEngine.Object.FindFirstObjectByType<IntroForestWatcher>();
                        Check(watcher!=null&&watcher.BreathAudioActive,"watcher audio did not enter forest shot");
                        int puffs=0;foreach(var tr in watcher.GetComponentsInChildren<Transform>())if(tr.name=="Cold exhaled breath")puffs++;
                        Check(puffs>0,"visible exhalation missing during breath pulse");
                        var rig=watcher.GetComponentInChildren<CreatureRig>();var spine=rig.bones[(int)CreatureBone.Spine];
                        var before=spine.localRotation;watcher.Sample(intro.Elapsed+.8f,round.player.view.transform.position);
                        Check(Quaternion.Angle(before,spine.localRotation)>.1f,"watcher sway is static");
                        watcher.Sample(intro.Elapsed,round.player.view.transform.position);
                    }
                    if(stage==10)
                    {
                        var watcher=UnityEngine.Object.FindFirstObjectByType<IntroForestWatcher>(FindObjectsInactive.Include);
                        Check(!watcher.BreathAudioActive,"watcher audio leaked into crash shot");
                    }
                    if(stage==7)
                    {
                        Check(intro.ProjectileScale>2.35f,"cinematic projectile scale lost");
                        Check(intro.GetComponentInChildren<IntroFireball>()==null,"intro VFX must live in disposable set");
                    }
                    Check(round.NightDirector.PhaseTime==0,"day advanced between shots");
                    ScreenCapture.CaptureScreenshot("Logs/Intro/shot-"+(stage-1)+".png");
                    SessionState.SetInt(Key,stage+1);frames=0;
                }
                else if(stage==shotTimes.Length+1)
                {
                    var intro=round.GetComponent<BloodwoodIntro>();
                    Check(intro.ImpactShown,"aircraft impact did not play");
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,true);
                    intro.Tick(150);
                    Check(!intro.Playing&&intro.CompletedCount==1&&round.Menu.IsPlaying,"completion did not restore gameplay");
                    Check(Time.timeScale==1,"timescale not restored");
                    Check(round.player.view.fieldOfView==fov&&RenderSettings.ambientLight==ambient,"camera/lighting not restored");
                    intro.Finish();Check(intro.CompletedCount==1,"completion fired twice");
                    int callbacks=0;intro.Play(round,()=>callbacks++);
                    typeof(BloodwoodIntro).GetField("focused",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(intro,true);
                    for(int s=1;s<intro.SceneCount;s++){intro.AdvanceScene();Check(intro.SceneIndex==s&&intro.Playing&&callbacks==0,"click skipped more than one scene or ended intro");if(s==1)Check(intro.LabRecordingActive,"click did not seek lab audio");if(s==2)Check(!intro.LabRecordingActive,"click did not stop lab audio");}
                    float last=intro.Elapsed;intro.AdvanceScene();Check(intro.Elapsed==last&&intro.Playing,"last scene click must not skip entire intro");
                    intro.Finish();intro.Finish();
                    Check(callbacks==1&&!intro.Playing,"skip completion not idempotent");
                    Check(!intro.LabRecordingActive,"lab audio remained after intro finished");
                    Physics.SyncTransforms();
                    Check(!Physics.Linecast(new Vector3(0,round.Landscape.Height(0,0)+1.2f,0),new Vector3(0,round.Landscape.Height(0,8)+1.2f,8),~(1<<2),QueryTriggerInteraction.Ignore),"wreck entrance blocked");
                    Check(round.Cabin.GetComponentsInChildren<CabinInteractable>().Length==0,"legacy furniture puzzle remains in wreck");
                    round.Menu.Resume();
                    GameLanguage.SetVietnamese(false);
                    ScreenCapture.CaptureScreenshot("Logs/Intro/english-gameplay.png");
                    SessionState.SetInt(Key,shotTimes.Length+2);frames=0;
                }
                else if(stage==shotTimes.Length+2)
                {
                    round.Menu.Resume();round.player.SetInventory(true);
                    ScreenCapture.CaptureScreenshot("Logs/Intro/english-inventory.png");
                    SessionState.SetInt(Key,shotTimes.Length+3);frames=0;
                }
                else if(stage==shotTimes.Length+3)
                {
                    GameLanguage.SetVietnamese(true);
                    ScreenCapture.CaptureScreenshot("Logs/Intro/vietnamese-inventory.png");
                    SessionState.SetInt(Key,shotTimes.Length+4);frames=0;
                }
                else if(stage==shotTimes.Length+4)
                {
                    round.player.SetInventory(false);round.Menu.Resume();
                    ScreenCapture.CaptureScreenshot("Logs/Intro/vietnamese-gameplay.png");
                    SessionState.SetInt(Key,shotTimes.Length+5);frames=0;
                }
                else if(stage==shotTimes.Length+5)
                {
                    round.player.SetInventory(false);round.Menu.Resume();
                    var cabin=round.Cabin;
                    int lootCount=0;
                    int ammoBefore=round.player.ammo;
                    foreach(var loot in round.GetComponentsInChildren<LootItem>())if(loot.name.Contains("(crash supplies)"))
                    {lootCount++;if(loot.kind==LootItem.Kind.Ammo)loot.Collect(round.player);}
                    Check(lootCount==4&&round.player.ammo>ammoBefore,"direct cargo supplies missing or cannot be collected");
                    cabin.Interact(CabinInteractable.Target.WinKey,round.player);
                    cabin.Interact(CabinInteractable.Target.WinCabinet,round.player);
                    Check(!round.finished&&!cabin.Progress.HasWinKey,"removed furniture still allows legacy victory");
                    var wreck=cabin.GetComponentInChildren<AircraftSet>();
                    Check(wreck.transform.Find("Surviving port equipment bulkhead")!=null&&wreck.transform.Find("Surviving starboard equipment bulkhead")!=null,"equipment bulkhead supports missing");
                    CaptureEquipment(round.player.view,wreck.transform);
                    Finish(true,"12 sequential click scenes; final scene stays; straight constant-speed 1.333s flight; 8 glazed windows; dedicated intro VFX; bilingual captions; camera restore; open wreck without furniture puzzle; 4 direct cargo supplies collectible");
                }
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static void CaptureEquipment(Camera camera,Transform wreck)
        {
            var p=camera.transform.position;var q=camera.transform.rotation;var target=camera.targetTexture;float fov=camera.fieldOfView;
            var rt=RenderTexture.GetTemporary(1280,720,24);var previous=RenderTexture.active;
            var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                camera.transform.position=wreck.TransformPoint(new Vector3(0,1.65f,4.5f));
                camera.transform.LookAt(wreck.TransformPoint(new Vector3(0,1.75f,9.2f)));camera.fieldOfView=70;
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
                System.IO.File.WriteAllBytes("Logs/Intro/wreck-equipment.png",texture.EncodeToPNG());
            }
            finally {camera.transform.SetPositionAndRotation(p,q);camera.fieldOfView=fov;camera.targetTexture=target;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(texture);}
        }
        static void Finish(bool pass,string message)
        {
            SessionState.SetInt(Key,0);
            if(SessionState.GetBool(Key+"LanguageExists",false))PlayerPrefs.SetString("ForestSurvival.Language",SessionState.GetString(Key+"Language","en"));
            else PlayerPrefs.DeleteKey("ForestSurvival.Language");
            PlayerPrefs.Save();GameLanguage.Load();
            if(pass)Debug.Log("INTRO_VALIDATION_PASS: "+message);else Debug.LogError("INTRO_VALIDATION_FAIL: "+message);
            EditorApplication.Exit(pass?0:1);
        }
    }
}
