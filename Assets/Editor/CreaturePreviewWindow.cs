using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public sealed class CreaturePreviewWindow : EditorWindow
    {
        PreviewRenderUtility preview;
        GameObject model;
        CreatureRig rig;
        CreatureKind kind;
        int motion, variant;
        float clock, yaw = 35, speed = 1;
        bool playing = true;
        double previous;
        readonly string[] motions = { "Idle", "Run", "Attack", "Ranged", "Hit", "Death" };
        [MenuItem("Forest Survival/Preview Creature Animations")]
        public static void Open() => GetWindow<CreaturePreviewWindow>("Creature Animations");
        void OnEnable() { previous=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick; }
        void OnDisable() { EditorApplication.update-=Tick;Dispose(); }
        void Dispose() { if(preview!=null)preview.Cleanup();preview=null;model=null;rig=null; }
        void Load()
        {
            Dispose();preview=new PreviewRenderUtility();
            string name=kind==CreatureKind.Wolf?"Soi":kind==CreatureKind.Reaper?"ThayMa2":"BossNai";
            var prefab=Resources.Load<GameObject>("Creatures/"+name);if(prefab==null)return;
            model=Instantiate(prefab);preview.AddSingleGO(model);rig=model.GetComponent<CreatureRig>();
            preview.ambientColor=new Color(.4f,.4f,.45f);
            preview.lights[0].intensity=1.4f;preview.lights[0].transform.rotation=Quaternion.Euler(35,-30,0);
            preview.lights[1].intensity=.8f;preview.lights[1].transform.rotation=Quaternion.Euler(20,150,0);
            preview.camera.clearFlags=CameraClearFlags.Color;preview.camera.backgroundColor=new Color(.07f,.08f,.10f);
            preview.camera.fieldOfView=40;preview.camera.nearClipPlane=.01f;clock=0;
        }
        void Tick()
        {
            double now=EditorApplication.timeSinceStartup;float dt=Mathf.Min(.05f,(float)(now-previous));previous=now;
            if(rig==null||!playing)return;
            clock+=dt*speed;
            ForestEnemy.State state=motion==2?ForestEnemy.State.Attack:motion==3?ForestEnemy.State.Ranged:motion==5?ForestEnemy.State.Dead:ForestEnemy.State.Chase;
            float duration=motion==2?(kind==CreatureKind.Wolf?.95f:kind==CreatureKind.Reaper?1.4f:1.75f):motion==3?2:motion==5?2.5f:2;
            if(clock>=duration){clock=0;variant++;if(motion==4)rig.Impact(Vector3.back,1);}
            rig.Sample(motion==1?(kind==CreatureKind.Wolf?4.8f:2):0,state,clock/duration,variant,dt*speed);Repaint();
        }
        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();kind=(CreatureKind)EditorGUILayout.EnumPopup("Creature",kind);
            if(EditorGUI.EndChangeCheck()||preview==null)Load();
            EditorGUI.BeginChangeCheck();motion=GUILayout.Toolbar(motion,motions);
            if(EditorGUI.EndChangeCheck()){clock=0;if(motion==4&&rig!=null)rig.Impact(Vector3.back,1);}
            playing=EditorGUILayout.Toggle("Play",playing);speed=EditorGUILayout.Slider("Playback speed",speed,.1f,1.5f);
            yaw=EditorGUILayout.Slider("Camera angle",yaw,-180,180);
            if(rig==null){EditorGUILayout.HelpBox("Run Rebuild Night 1 Creatures first.",MessageType.Info);return;}
            if(motion==3&&kind!=CreatureKind.DeerBoss)EditorGUILayout.HelpBox("Ranged is a BossNai skill.",MessageType.Info);
            Rect rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(Event.current.type!=EventType.Repaint)return;
            Vector3 target=Vector3.up*rig.height*.48f;
            preview.camera.transform.position=target+Quaternion.Euler(12,yaw,0)*new Vector3(0,0,rig.height*2.8f);
            preview.camera.transform.LookAt(target);
            preview.BeginPreview(rect,GUIStyle.none);preview.camera.Render();GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.StretchToFill);
        }
    }
}
