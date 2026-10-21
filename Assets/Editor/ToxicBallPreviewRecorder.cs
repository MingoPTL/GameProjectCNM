using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    // Optional camera-only frame export for comparing successive VFX revisions.
    public static class ToxicBallPreviewRecorder
    {
        static ToxicBallLab lab;
        static int frame,lastUnityFrame,previousCaptureRate;
        static double started;
        public static bool Recording { get; private set; }
        [MenuItem("Forest Survival/Toxic Ball/Record Flight Frames (Play Mode)")]
        public static void Begin()
        {
            if(!Application.isPlaying||Recording)return;
            lab=Object.FindFirstObjectByType<ToxicBallLab>();if(lab==null)return;
            Directory.CreateDirectory("Logs/ToxicBall/FlightFrames");
            previousCaptureRate=Time.captureFramerate;Time.captureFramerate=30;Time.timeScale=1;
            lab.SetMode(4);lab.autoFire=false;lab.yaw=100;lab.zoom=6;frame=0;lastUnityFrame=-1;
            started=EditorApplication.timeSinceStartup;Recording=true;EditorApplication.update+=CaptureFrame;
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        }
        static void CaptureFrame()
        {
            if(!Application.isPlaying||lab==null||EditorApplication.timeSinceStartup-started>90){End();return;}
            if(lastUnityFrame==Time.frameCount)return;lastUnityFrame=Time.frameCount;
            try
            {
                if(frame==5)lab.Fire();
                ToxicBallValidation.CaptureCamera(lab.view,"Logs/ToxicBall/FlightFrames/"+frame.ToString("D4")+".png");
                frame++;if(frame>=180)End();
            }
            catch{End();throw;}
        }
        static void End()
        {
            EditorApplication.update-=CaptureFrame;Recording=false;Time.captureFramerate=previousCaptureRate;
            if(lab!=null)lab.autoFire=true;
            Debug.Log("TOXIC_FLIGHT_CAPTURE frames="+frame+" fps=30");
        }
    }
}
