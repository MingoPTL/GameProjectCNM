using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class BossAnimationLabBuilder
    {
        public const string ScenePath="Assets/Scenes/BossAnimationLab.unity";
        [MenuItem("Forest Survival/Wendigo/Create Animation Lab")]
        public static void Build()
        {
            if(Application.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.35f,.38f,.42f);
                RenderSettings.fog=false;RenderSettings.skybox=null;
                Directory.CreateDirectory("Assets/Art/BossLab");
                var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/BossLab/Floor.mat");
                if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,"Assets/Art/BossLab/Floor.mat");}
                mat.color=new Color(.22f,.26f,.29f);mat.SetFloat("_Glossiness",.1f);
                var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Neutral floor";
                ground.transform.position=new Vector3(0,-.1f,0);ground.transform.localScale=new Vector3(60,.2f,60);ground.GetComponent<Renderer>().sharedMaterial=mat;
                var key=new GameObject("Key light").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.35f;
                key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(35,-40,0);
                var fill=new GameObject("Rim light").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.color=new Color(.6f,.75f,1);fill.transform.rotation=Quaternion.Euler(25,145,0);
                var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.10f,.13f);camera.fieldOfView=42;camera.nearClipPlane=.05f;
                var lab=new GameObject("Animation controls").AddComponent<BossAnimationLab>();lab.view=camera;lab.config=Resources.Load<FirstNightConfig>("FirstNight");
                var model=(GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("Creatures/BossNai"),scene);
                lab.rig=model.GetComponent<CreatureRig>();model.transform.localScale=Vector3.one*lab.config.bossScale;
                // Keep the prefab in its bind pose in the saved scene. Sampling here
                // would serialize animation transforms as prefab overrides.
                camera.transform.position=new Vector3(6.5f,4.5f,10);camera.transform.LookAt(Vector3.up*2.3f);
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            }
            finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
            Debug.Log("BOSS_ANIMATION_LAB_CREATED "+ScenePath);
        }
        [MenuItem("Forest Survival/Wendigo/Open Animation Lab")]
        public static void Open(){EditorSceneManager.OpenScene(ScenePath);}
        public static void Capture(string name)
        {
            var lab=Object.FindFirstObjectByType<BossAnimationLab>();
            Directory.CreateDirectory("Logs/Wendigo/AnimationLab");
            BossPoseCapture.Capture(lab.rig,lab.view,"Logs/Wendigo/AnimationLab/"+name+".png");
        }
    }
}
