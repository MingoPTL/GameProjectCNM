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
                Check(mission!=null&&mission.Ready,"Reachable bunker failed to initialize");
                if(SessionState.GetInt(Key+"Stage",0)==0)
                {
                    var route=new NavMeshPath();Check(NavMesh.CalculatePath(round.player.transform.position,mission.Entrance,ForestNavigation.HumanoidFilter,route)&&route.status==NavMeshPathStatus.PathComplete,"Bunker approach unreachable");
                    round.Menu.Resume();round.player.enabled=false;
                    mission.Enter();Check(!mission.Inside,"Gate accepted player before relays");
                    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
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
                Check(mission.Lab.Workstations==6&&mission.Lab.Chambers==3,"Missing modular equipment");
                mission.Enter();Check(mission.Inside&&round.player.transform.position.y< -60,"Airlock transition failed");
                Physics.SyncTransforms();
                Check(Physics.Raycast(mission.Lab.Entry+Vector3.up,Vector3.down,out var floor,3,~(1<<2))&&floor.collider.transform.IsChildOf(mission.Lab.transform),"Entry floor missing");
                Check(!Physics.CheckCapsule(mission.Lab.Entry+Vector3.up*.5f,mission.Lab.Entry+Vector3.up*1.5f,.3f,~(1<<2)),"Player entry obstructed");
                // The two aisles around the central chamber must be traversable.
                foreach(float x in new[]{-2.8f,2.8f})
                    Check(!Physics.CapsuleCast(mission.Lab.transform.TransformPoint(new Vector3(x,.5f,-8)),mission.Lab.transform.TransformPoint(new Vector3(x,1.5f,-8)),.3f,Vector3.forward,16,~(1<<2)),"Research aisle obstructed");
                RenderSettings.fog=false;RenderSettings.ambientLight=new Color(.16f,.20f,.21f);
                Debug.Log("B17_RENDER quality="+QualitySettings.GetQualityLevel()+" path="+round.player.view.actualRenderingPath+" lights="+mission.Lab.GetComponentsInChildren<Light>().Length);
                var lamp=mission.Lab.GetComponentInChildren<Light>();Debug.Log("B17_LIGHT_SETTINGS mask="+lamp.cullingMask+" range="+lamp.range+" bake="+lamp.lightmapBakeType+" color="+lamp.color+" active="+lamp.gameObject.activeInHierarchy);
                foreach(var r in mission.Lab.GetComponentsInChildren<MeshRenderer>())if(r.name=="Fluorescent strip"){Debug.Log("B17_MATERIAL "+r.sharedMaterial.shader.name+" lod="+Shader.globalMaximumLOD+" emission="+r.sharedMaterial.GetColor("_EmissionColor")+" keywords="+string.Join(",",r.sharedMaterial.shaderKeywords));break;}
                Directory.CreateDirectory("Logs/Lab");var camera=round.player.view;
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(0,2,-9.5f)),mission.Lab.transform.TransformPoint(new Vector3(0,2.4f,1)),"interior");
                Capture(camera,mission.Lab.transform.TransformPoint(new Vector3(2.8f,1.8f,-3)),mission.Lab.transform.TransformPoint(new Vector3(5.4f,1.3f,-1)),"workstations");
                var controller=round.player.GetComponent<CharacterController>();controller.enabled=false;
                round.player.transform.position=mission.Lab.Console;
                Check(mission.TryRescueInteraction()&&mission.TerminalRecovered&&!mission.Rescued,"Isolation release failed");
                round.player.transform.position=mission.Lab.EmmaPosition;
                Check(mission.TryRescueInteraction()&&mission.Rescued&&round.finished,"Rescue failed");
                controller.enabled=true;
                mission.Leave();Check(!mission.Inside&&Vector3.Distance(round.player.transform.position,mission.Entrance)<2,"Return to forest failed");
                Capture(camera,mission.Entrance+new Vector3(5,3,8),mission.Entrance+Vector3.up*1.5f,"entrance");
                float routeLength=0;
                for(int i=1;i<mission.Route.Length;i++)routeLength+=Vector3.Distance(mission.Route[i-1],mission.Route[i]);
                Finish(true,"Route "+routeLength.ToString("F0")+" m; relays, guarded gate, terminal, rescue and return. Radio intent: "+mission.LastIntent);
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static void Capture(Camera cam,Vector3 p,Vector3 target,string name)
        {
            cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=65;cam.allowHDR=true;
            var rt=RenderTexture.GetTemporary(1600,1000,24);var previous=RenderTexture.active;var old=cam.targetTexture;
            var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes("Logs/Lab/"+name+".png",tex.EncodeToPNG());}
            finally{cam.targetTexture=old;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
        }
        static void Finish(bool ok,string detail){SessionState.SetBool(Key,false);if(ok)Debug.Log("B17_VALIDATION_PASS: "+detail);else Debug.LogError("B17_VALIDATION_FAIL: "+detail);EditorApplication.Exit(ok?0:1);}
    }
}
