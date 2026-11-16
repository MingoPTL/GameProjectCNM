using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    // Opt-in smoke test: opens the main scene in Play Mode without saving scene changes.
    [InitializeOnLoad]
    public static class EmmaRadioValidation
    {
        const string Key="Emma.Chat.Validation";
        static double started;
        static int frames;
        static bool oldLanguage;
        static EmmaRadioValidation(){EditorApplication.update+=Tick;started=EditorApplication.timeSinceStartup;}
        public static void Run()
        {
            // Keep this second Editor's scenery within a 4 GB GPU budget. UI stays full resolution.
            QualitySettings.globalTextureMipmapLimit=2;
            QualitySettings.antiAliasing=0;
            QualitySettings.shadowDistance=25;
            EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            SessionState.SetInt(Key,1);started=EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            int stage=SessionState.GetInt(Key,0);if(stage==0)return;
            EditorApplication.QueuePlayerLoopUpdate();
            if(EditorApplication.timeSinceStartup-started>300){Finish(false,"Timeout");return;}
            if(!EditorApplication.isPlaying||ForestRound.Active==null)return;
            var round=ForestRound.Active;var mission=round.Expedition;
            if(mission==null||!mission.Ready||++frames<15)return;
            try
            {
                if(stage==1)
                {
                    Application.runInBackground=true;
                    round.Menu.Resume();mission.OpenRadio();
                    if(!mission.Writing||Time.timeScale!=0)throw new Exception("Radio did not pause gameplay");
                    oldLanguage=GameLanguage.Vietnamese;GameLanguage.SetVietnamese(false);
                    mission.SendRadioQuestion("Emma, I am terrified after the crash. Stay with me. What should I do next?");
                    var gameView=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                    gameView.Show();gameView.Focus();
                    SessionState.SetInt(Key,2);frames=0;return;
                }
                if(stage==2)
                {
                    if(mission.ChatBusy)return;
                    bool offline=Array.IndexOf(Environment.GetCommandLineArgs(),"-emma-offline-ui")>=0;
                    if(!offline&&(string.IsNullOrEmpty(mission.LastGeneratedEnglish)||string.IsNullOrEmpty(mission.LastGeneratedVietnamese)))throw new Exception("No bilingual LLM reply");
                    if(offline&&mission.LastIntent!="unavailable")throw new Exception("Expected unavailable service in offline UI test");
                    Debug.Log("EMMA_CHAT_RESPONSE: "+mission.LastGeneratedEnglish+" / "+mission.LastGeneratedVietnamese);
                    Directory.CreateDirectory("Logs/EmmaChat");
                    ScreenCapture.CaptureScreenshot("Logs/EmmaChat/chat-en.png");
                    SessionState.SetInt(Key,3);frames=0;return;
                }
                if(stage==3){GameLanguage.SetVietnamese(true);SessionState.SetInt(Key,4);frames=0;return;}
                if(stage==4){ScreenCapture.CaptureScreenshot("Logs/EmmaChat/chat-vi.png");SessionState.SetInt(Key,5);frames=0;return;}
                GameLanguage.SetVietnamese(oldLanguage);
                mission.CloseRadio();
                if(mission.Writing||Time.timeScale!=1)throw new Exception("Radio did not resume gameplay");
                Finish(true,Array.IndexOf(Environment.GetCommandLineArgs(),"-emma-offline-ui")>=0
                    ?"Offline fallback UI; radio pause/resume; captures saved. Live inference NOT validated."
                    :"Unity -> Docker LLM bilingual response; radio pause/resume; captures saved.");
            }
            catch(Exception e){Finish(false,e.ToString());}
        }
        static void Finish(bool pass,string detail)
        {
            SessionState.SetInt(Key,0);GameLanguage.SetVietnamese(oldLanguage);
            if(pass)Debug.Log("EMMA_CHAT_VALIDATION_PASS: "+detail);else Debug.LogError("EMMA_CHAT_VALIDATION_FAIL: "+detail);
            EditorApplication.Exit(pass?0:1);
        }
    }
}
