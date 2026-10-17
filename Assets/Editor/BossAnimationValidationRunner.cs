using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    // Command-line entry points also work when the Unity MCP bridge is unavailable.
    [InitializeOnLoad]
    public static class BossAnimationValidationRunner
    {
        const string Key="BossAnimationValidationRunner.Mode";
        static int frames;
        static double started;
        static BossAnimationValidationRunner()
        {
            started=EditorApplication.timeSinceStartup;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=OnLog;
        }
        public static void RunCombat()=>Begin("combat","Assets/Scenes/ForestPrototype.unity");
        public static void RunLive()=>Begin("live","Assets/Scenes/ForestPrototype.unity");
        public static void RunLab()=>Begin("lab",BossAnimationLabBuilder.ScenePath);
        public static void OpenLab()=>Begin("show",BossAnimationLabBuilder.ScenePath);
        static void Begin(string mode,string scene)
        {
            EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,mode);
            started=EditorApplication.timeSinceStartup;frames=0;EditorApplication.isPlaying=true;
        }
        static void OnLog(string message,string trace,LogType type)
        {
            if(SessionState.GetString(Key,"")!="live-wait")return;
            if(message.StartsWith("WENDIGO_SMASH_LIVE_PASS"))SessionState.SetString(Key,"passed");
            if(message.StartsWith("WENDIGO_SMASH_LIVE_FAIL"))SessionState.SetString(Key,"failed");
        }
        static void Tick()
        {
            string mode=SessionState.GetString(Key,"");if(mode=="")return;
            if(mode=="passed" || mode=="failed"){Finish(mode=="passed");return;}
            if(EditorApplication.timeSinceStartup-started>150){Debug.LogError("BOSS_RUNNER_TIMEOUT "+mode);Finish(false);return;}
            if(EditorApplication.isCompiling || !EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode!=EditorApplication.isPlaying)return;
            if(++frames<20 || mode=="live-wait")return;
            try
            {
                if(mode=="combat")
                {
                    if(ForestRound.Active==null || ForestRound.Active.Menu==null)return;
                    CreatureCombatValidation.Run();Finish(true);
                }
                else if(mode=="live")
                {
                    if(ForestRound.Active==null || ForestRound.Active.Menu==null)return;
                    SessionState.SetString(Key,"live-wait");BossSmashLiveProbe.Begin();
                }
                else
                {
                    var lab=UnityEngine.Object.FindFirstObjectByType<BossAnimationLab>();if(lab==null)return;
                    if(mode=="show")
                    {
                        lab.yaw=45;lab.distance=11;lab.playbackSpeed=.5f;lab.time=0;lab.playing=true;
                        var gameView=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                        EditorWindow.GetWindow(gameView).Focus();SessionState.EraseString(Key);return;
                    }
                    BossAnimationLabValidation.Run();lab.yaw=55;lab.distance=10;
                    float[] times={lab.Wind*.75f,lab.Wind,lab.Wind+lab.Leap*.5f,lab.Wind+lab.Leap*.92f,lab.Wind+lab.Leap+.001f,lab.Wind+lab.Leap+.131f};
                    string[] names={"push-windup","push-launch","push-apex","push-descent","push-landing","push-impact"};
                    for(int i=0;i<times.Length;i++){lab.Seek(times[i]);BossAnimationLabBuilder.Capture(names[i]);}
                    Finish(true);
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(false);}
        }
        static void Finish(bool success)
        {
            SessionState.EraseString(Key);Debug.Log(success?"BOSS_RUNNER_PASS":"BOSS_RUNNER_FAIL");
            if(Application.isBatchMode)EditorApplication.Exit(success?0:1);
            else EditorApplication.isPlaying=false;
        }
    }
}
