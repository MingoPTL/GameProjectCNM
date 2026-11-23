using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ForestSurvival.Editor
{
    [InitializeOnLoad]
    public static class BiologicalLabValidation
    {
        const string Key="B17.Validation";static int frames;static double started;
        static BiologicalLabValidation(){EditorApplication.update+=Tick;started=EditorApplication.timeSinceStartup;}
        [MenuItem("Forest Survival/B-17/Create Interior Preview Scene")]
        public static void CreatePreview()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("B-17 interior preview").AddComponent<BiologicalLabPreview>();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/BiologicalLabPreview.unity");
        }
        public static void Run()
        {
            ShaderUtil.allowAsyncCompilation=false;
            var normal=AssetImporter.GetAtPath("Assets/Resources/BiologicalLab/MetalNormal.jpg") as TextureImporter;
            if(normal!=null){normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();}
            CreatePreview();AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;started=EditorApplication.timeSinceStartup;
            SessionState.SetInt(Key+"Stage",0);
        }
        static void Check(bool value,string message){if(!value)throw new Exception(message);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false))return;
            if(EditorApplication.timeSinceStartup-started>180){Finish(false,"Timeout");return;}
            if(!EditorApplication.isPlaying||ForestRound.Active==null||++frames<40)return;
            try
            {
                var round=ForestRound.Active;var mission=round.Expedition;
                bool preview=Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyEndingPreview")>=0;
                Check(mission!=null&&mission.Ready,"Reachable bunker failed to initialize");
                if(SessionState.GetInt(Key+"Stage",0)==2)
                {
                    var film=round.GetComponentInChildren<BloodwoodEnding>();
                    int seen=SessionState.GetInt(Key+"Shots",0);
                    if(film!=null){
                        if((seen & (1<<film.Shot))==0){
                            var cam=film.GetComponent<Camera>();
                            if(film.Shot==2){
                                var survivors=round.transform.Find("Survivors at the extraction light");
                                Check(survivors!=null && survivors.GetComponentInChildren<EmmaIdle>()!=null,"Emma absent from extraction");
                            }
                            Capture(cam,cam.transform.position,cam.transform.position+cam.transform.forward,"epilogue-"+film.Shot,cam.fieldOfView);
                            SessionState.SetInt(Key+"Shots",seen | (1<<film.Shot));
                        }
                        return;
                    }
                    Check(seen==15 && round.Menu.ShowingResult,"Ending did not pass through all four shots to results");
                    Finish(true,preview ? "Title checkpoint, manual isolation release and rescue, four ending shots and results." : "Unmarked route, relays, guardian, terminal, rescue, four ending shots and results.");
                    return;
                }
                if(SessionState.GetInt(Key+"Stage",0)==0)
                {
                    if(preview)
                    {
                        Check(round.Menu.TryBeginEndingPreview() && round.Menu.IsPlaying,"Preview unavailable from title");
                        Check(mission.GateOpen && mission.RestoredRelays==2 && mission.Inside &&
                            round.NightDirector.CurrentPhase==FirstNightDirector.Phase.Complete,"Incomplete post-guardian checkpoint");
                        Check(!mission.TerminalRecovered && !mission.Rescued && !round.finished,"Preview auto-completed rescue");
                        var emma=mission.Lab.EmmaModel;
                        Check(emma.gameObject.activeInHierarchy && mission.Lab.transform.InverseTransformPoint(emma.position).z>24,
                            "Emma must wait inside the isolation ward");
                        Check(SealBlocksPassage(mission.Lab),"Isolation door did not block the player before release");
                        Check(!round.Menu.TryBeginEndingPreview(),"Checkpoint could be retriggered in play");
                        Check(mission.TryRescueInteraction() && mission.TerminalRecovered,"Terminal out of reach from preview spawn");
                        Check(!SealBlocksPassage(mission.Lab),"Released isolation door still blocked the passage");
                        var body=emma.GetComponent<SkinnedMeshRenderer>();
                        Check(emma.gameObject.activeInHierarchy && body && body.sharedMesh && body.sharedMaterial.mainTexture
                            && emma.GetComponent<EmmaIdle>() && body.bones.Length==5,"Emma model or rig missing after isolation release");
                        Check(!mission.TryRescueInteraction() && !mission.Rescued && !round.finished,"Rescue accepted from terminal");
                        round.player.enabled=false;
                        SessionState.SetInt(Key+"Stage",1);frames=0;return;
                    }
                    var route=new NavMeshPath();Check(NavMesh.CalculatePath(round.player.transform.position,mission.Entrance,ForestNavigation.HumanoidFilter,route)&&route.status==NavMeshPathStatus.PathComplete,"Bunker approach unreachable");
                    round.Menu.Resume();round.player.enabled=false;
                    foreach(Transform child in mission.transform)
                        Check(!child.name.StartsWith("B-17 service marker"),"Trail posts still visible");
                    mission.Enter();Check(!mission.Inside,"Gate accepted player before relays");
                    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                    var bearing=typeof(EmmaLabExpedition).GetMethod("Bearing",flags);
                    string original=(string)bearing.Invoke(mission,null);
                    var facing=round.player.view.transform.rotation;
                    round.player.view.transform.rotation=Quaternion.AngleAxis(180,Vector3.up)*facing;
                    Check(original!=(string)bearing.Invoke(mission,null),"Radio bearing ignored facing");
                    round.player.view.transform.rotation=facing;
                    Check(Resources.Load<AudioClip>("BiologicalLab/Radio/bearing_"+original)!=null,"Missing bearing audio");
                    var relays=(Vector3[])typeof(EmmaLabExpedition).GetField("relays",flags).GetValue(mission);
                    var motor=round.player.GetComponent<CharacterController>();motor.enabled=false;
                    foreach(var point in relays){round.player.transform.position=point;Check(mission.TryRelay(),"Relay activation failed");}
                    mission.Enter();Check(!mission.Inside,"Relays bypassed guardian");
                    round.player.transform.position=mission.Entrance;
                    var director=round.NightDirector;
                    Check(mission.GuardPosition(false,out _)&&mission.GuardPosition(true,out _),"Missing reachable guard positions");
                    typeof(FirstNightDirector).GetMethod("BeginBossEncounter",flags).Invoke(director,new object[]{0f});
                    director.Tick(.1f);
                    if(director.IsSpiderBoss && !director.SpiderBoss.Running && Application.isBatchMode)
                    {
                        // Headless editor cannot capture a cursor. Exercise the director's
                        // confirmed-death entry point without changing live combat guards.
                        typeof(SpiderBossCombat).GetProperty("Health").SetValue(director.SpiderBoss,0f);
                        director.RegisterSpiderDeath(director.SpiderBoss);
                    }
                    else if(director.IsSpiderBoss)director.SpiderBoss.TakeDamage(100000,mission.Entrance);
                    else director.Boss.TakeDamage(100000,mission.Entrance);
                    Check(mission.GateOpen,"Guardian death did not unlock B-17");
                    motor.enabled=true;mission.Enter();
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyEmmaRadio")>=0)
                        mission.StartCoroutine("Transmit","How do I survive the spider?");
                    if(!Application.isBatchMode)EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();
                    SessionState.SetInt(Key+"Stage",1);frames=0;return;
                }
                Check(mission.Route.Length>=2,"No exploration path");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyEmmaRadio")>=0)
                {
                    if(mission.LastIntent==null)return;
                    Check(mission.LastIntent=="generated"&&!string.IsNullOrEmpty(mission.LastGeneratedEnglish),"Unity radio response: "+mission.LastIntent);
                    Check(Resources.Load<AudioClip>("BiologicalLab/Radio/fight")!=null,"Missing English radio take");
                }
                Check(mission.Lab.Workstations==18&&mission.Lab.Chambers==6,"Missing research benches or containment tanks");
                foreach(var id in new[]{"AntlerCrown","SpiderLimb","WolfHead"})
                    Check(Array.Exists(mission.Lab.GetComponentsInChildren<MeshFilter>(),f=>f.name==id && f.sharedMesh.vertexCount>100),"Missing specimen: "+id);
                mission.Enter();Check(mission.Inside&&round.player.transform.position.y< -60,"Airlock transition failed");
                Physics.SyncTransforms();
                Check(Physics.Raycast(mission.Lab.Entry+Vector3.up,Vector3.down,out var floor,3,~(1<<2))&&floor.collider.transform.IsChildOf(mission.Lab.transform),"Entry floor missing");
                Check(!Physics.CheckCapsule(mission.Lab.Entry+Vector3.up*.5f,mission.Lab.Entry+Vector3.up*1.5f,.3f,~(1<<2)),"Player entry obstructed");
                // The two aisles around the central chamber must be traversable.
                foreach(float x in new[]{-2.8f,2.8f})
                    Check(!Physics.CapsuleCast(mission.Lab.transform.TransformPoint(new Vector3(x,.5f,-21)),mission.Lab.transform.TransformPoint(new Vector3(x,1.5f,-21)),.3f,mission.Lab.transform.forward,41,~(1<<2)),"Research aisle obstructed");
                RenderSettings.fog=false;RenderSettings.ambientLight=new Color(.16f,.20f,.21f);
                Debug.Log("B17_RENDER quality="+QualitySettings.GetQualityLevel()+" path="+round.player.view.actualRenderingPath+" lights="+mission.Lab.GetComponentsInChildren<Light>().Length);
                var lamp=mission.Lab.GetComponentInChildren<Light>();Debug.Log("B17_LIGHT_SETTINGS mask="+lamp.cullingMask+" range="+lamp.range+" bake="+lamp.lightmapBakeType+" color="+lamp.color+" active="+lamp.gameObject.activeInHierarchy);
                foreach(var r in mission.Lab.GetComponentsInChildren<MeshRenderer>())if(r.name=="Fluorescent strip"){Debug.Log("B17_MATERIAL "+r.sharedMaterial.shader.name+" lod="+Shader.globalMaximumLOD+" emission="+r.sharedMaterial.GetColor("_EmissionColor")+" keywords="+string.Join(",",r.sharedMaterial.shaderKeywords));break;}
                Directory.CreateDirectory("Logs/Lab");var camera=round.player.view;
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(.5f,2.2f,-18)),mission.Lab.transform.TransformPoint(new Vector3(-1,2,2)),"interior");
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(-1.15f,1.75f,-4.7f)),mission.Lab.transform.TransformPoint(new Vector3(0,2.38f,1)),"culture-gallery",55);
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(-4.7f,1.65f,17.6f)),mission.Lab.transform.TransformPoint(new Vector3(-6.6f,1.26f,20.55f)),"gas-stores",52);
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(-3.1f,1.85f,-7.6f)),mission.Lab.transform.TransformPoint(new Vector3(-6.55f,1.4f,-4.4f)),"workstations");
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(-5.5f,2.25f,-14.8f)),mission.Lab.transform.TransformPoint(new Vector3(-5.8f,2.1f,-11.5f)),"antler-vessel");
                var controller=round.player.GetComponent<CharacterController>();controller.enabled=false;
                if(!preview){
                    round.player.transform.position=mission.Lab.Console;
                    Check(mission.TryRescueInteraction()&&mission.TerminalRecovered&&!mission.Rescued,"Isolation release failed");
                    mission.Leave();Check(!mission.Inside,"Return to forest failed");mission.Enter();
                }
                round.Menu.Resume();
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(.25f,1.6f,24.25f)),mission.Lab.EmmaPosition+Vector3.up*1.1f,"isolation-suite");
                round.player.transform.position=mission.Lab.EmmaPosition;
                Check(mission.TryRescueInteraction()&&mission.Rescued&&round.finished,"Rescue failed");
                Check(!mission.TryRescueInteraction(),"Duplicate rescue accepted");
                controller.enabled=true;
                SessionState.SetInt(Key+"Shots",0);
                SessionState.SetInt(Key+"Stage",2);frames=0;
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static bool SealBlocksPassage(BiologicalLaboratory lab)
        {
            var feet=lab.transform.TransformPoint(new Vector3(0,.4f,22.5f));
            return Physics.CapsuleCast(feet,feet+Vector3.up,.32f,lab.transform.forward,4,~(1<<2),QueryTriggerInteraction.Ignore);
        }
        static void Capture(Camera cam,Vector3 p,Vector3 target,string name,float fieldOfView=65f)
        {
            cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=fieldOfView;cam.allowHDR=true;
            var rt=RenderTexture.GetTemporary(1600,1000,24);var previous=RenderTexture.active;var old=cam.targetTexture;
            var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes("Logs/Lab/"+name+".png",tex.EncodeToPNG());}
            finally{cam.targetTexture=old;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
        }
        static void Finish(bool ok,string detail){SessionState.SetBool(Key,false);if(ok)Debug.Log("B17_VALIDATION_PASS: "+detail);else Debug.LogError("B17_VALIDATION_FAIL: "+detail);EditorApplication.Exit(ok?0:1);}
    }
}
