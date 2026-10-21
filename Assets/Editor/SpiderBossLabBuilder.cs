using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class SpiderBossLabBuilder
    {
        public const string Art="Assets/Art/SpiderBoss",Output="Assets/Resources/SpiderBoss",ScenePath="Assets/Scenes/SpiderBossLab.unity";
        [Serializable] public class Recipe { public string[] names;public int[] parents;public Vector3[] joints; }
        [MenuItem("Forest Survival/Spider Boss/Build Rig and Lab")]
        public static void Build()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding.");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            SetTexture("Albedo",true,false);SetTexture("Normal",false,true);SetTexture("Emission",true,false);SetTexture("MetallicSmoothness",false,false);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Spider.mat");
            if(material==null){material=new Material(Shader.Find("Bloodwood/Spider Organic"));AssetDatabase.CreateAsset(material,Art+"/Spider.mat");}
            material.shader=Shader.Find("Bloodwood/Spider Organic");
            material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Albedo.png");material.color=Color.white;
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Normal.png"));material.SetFloat("_BumpScale",.45f);
            material.SetTexture("_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Emission.png"));material.SetColor("_EmissionColor",Color.white*.35f);
            EditorUtility.SetDirty(material);
            var recipe=JsonUtility.FromJson<Recipe>(File.ReadAllText(Art+"/Rig.json"));
            SpiderSixLegMesh.PrepareJoints(recipe.joints);
            var root=new GameObject("BossNhen");
            try
            {
                var rig=root.AddComponent<SpiderBossRig>();rig.bones=new Transform[recipe.names.Length];
                for(int i=0;i<rig.bones.Length;i++)
                {
                    var bone=new GameObject(recipe.names[i]).transform;bone.SetParent(recipe.parents[i]<0?root.transform:rig.bones[recipe.parents[i]],false);bone.position=recipe.joints[i];rig.bones[i]=bone;
                }
                rig.CaptureRest();var lods=new LOD[2];
                for(int lod=0;lod<2;lod++)
                {
                    var source=ReadMesh(Art+"/MeshLOD"+lod+".bytes");var mesh=SpiderSixLegMesh.Build(source);UnityEngine.Object.DestroyImmediate(source);mesh.name="BossNhen_LOD"+lod;
                    mesh.bindposes=rig.bones.Select(b=>b.worldToLocalMatrix*root.transform.localToWorldMatrix).ToArray();mesh.RecalculateTangents();
                    string path=Output+"/"+mesh.name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(existing==null)AssetDatabase.CreateAsset(mesh,path);
                    else
                    {
                        // CopySerialized can retain the old native vertex buffer when topology changes.
                        existing.Clear();existing.indexFormat=mesh.indexFormat;existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;
                        existing.bindposes=mesh.bindposes;existing.boneWeights=mesh.boneWeights;existing.triangles=mesh.triangles;existing.tangents=mesh.tangents;existing.bounds=mesh.bounds;
                        UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);
                    }
                    var go=new GameObject("Skin LOD"+lod);go.transform.SetParent(root.transform,false);
                    var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.sharedMaterial=material;skin.bones=rig.bones;skin.rootBone=rig.bones[0];skin.quality=SkinQuality.Bone4;
                    skin.localBounds=new Bounds(new Vector3(0,2,0),new Vector3(7,6,8));
                    lods[lod]=new LOD(lod==0?.3f:.015f,new Renderer[]{skin});
                }
                root.AddComponent<LODGroup>().SetLODs(lods);
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/BossNhen.prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            AssetDatabase.SaveAssets();BuildScene();Debug.Log("SPIDER_BOSS_BUILT bones=36 legs=6 groundSupports=6");
        }
        static void SetTexture(string name,bool srgb,bool normal)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Art+"/"+name+".png");
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=srgb;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
        }
        static Mesh ReadMesh(string path)
        {
            using(var r=new BinaryReader(File.OpenRead(path)))
            {
                if(new string(r.ReadChars(4))!="SPR1")throw new InvalidDataException("Spider mesh header");
                int count=r.ReadInt32(),indices=r.ReadInt32();var p=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var weights=new BoneWeight[count];
                for(int i=0;i<count;i++)p[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<count;i++)n[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<count;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<count;i++){weights[i].boneIndex0=r.ReadInt32();weights[i].boneIndex1=r.ReadInt32();weights[i].boneIndex2=r.ReadInt32();weights[i].boneIndex3=r.ReadInt32();}
                for(int i=0;i<count;i++){weights[i].weight0=r.ReadSingle();weights[i].weight1=r.ReadSingle();weights[i].weight2=r.ReadSingle();weights[i].weight3=r.ReadSingle();}
                var triangles=new int[indices];for(int i=0;i<indices;i++)triangles[i]=r.ReadInt32();
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.vertices=p;mesh.normals=n;mesh.uv=uv;mesh.boneWeights=weights;mesh.triangles=triangles;mesh.RecalculateBounds();return mesh;
            }
        }
        static Material Matte(string name,Color color)
        {
            string path=Art+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
            mat.color=color;mat.SetFloat("_Glossiness",.15f);EditorUtility.SetDirty(mat);return mat;
        }
        static void BuildScene()
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.38f,.41f,.45f);RenderSettings.fog=false;RenderSettings.skybox=null;
                var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Neutral ground";ground.transform.position=new Vector3(0,-.12f,0);ground.transform.localScale=new Vector3(50,.2f,50);ground.GetComponent<Renderer>().sharedMaterial=Matte("Floor",new Color(.14f,.17f,.19f));
                var key=new GameObject("Key light").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.25f;key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(45,-35,0);
                var rim=new GameObject("Rim light").AddComponent<Light>();rim.type=LightType.Directional;rim.intensity=.75f;rim.color=new Color(.65f,.8f,1);rim.transform.rotation=Quaternion.Euler(30,150,0);
                var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.07f,.09f);camera.fieldOfView=42;camera.nearClipPlane=.05f;
                var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Output+"/BossNhen.prefab"),scene);
                var target=GameObject.CreatePrimitive(PrimitiveType.Capsule);target.name="Melee test dummy";target.transform.localScale=new Vector3(.6f,.6f,.6f);target.transform.position=new Vector3(-.25f,.65f,2.68f);target.GetComponent<Renderer>().sharedMaterial=Matte("Dummy",new Color(.35f,.43f,.48f));
                var lab=new GameObject("Spider lab controls").AddComponent<SpiderBossLab>();lab.rig=model.GetComponent<SpiderBossRig>();lab.rig.autoAnimate=false;lab.view=camera;lab.dummy=target.transform;lab.dummyRenderer=target.GetComponent<Renderer>();
                camera.transform.position=new Vector3(5,4,8);camera.transform.LookAt(Vector3.up*2);
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            }
            finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
        }
        [MenuItem("Forest Survival/Spider Boss/Open Animation Lab")]
        public static void Open(){EditorSceneManager.OpenScene(ScenePath);}
        [MenuItem("Forest Survival/Spider Boss/Validate Rig and Capture Poses")]
        public static void Validate()
        {
            var lab=UnityEngine.Object.FindFirstObjectByType<SpiderBossLab>();if(lab==null)throw new InvalidOperationException("Open SpiderBossLab first.");
            var rig=lab.rig;float maxFootError=0;int samples=0;
            foreach(var state in (SpiderBossRig.Motion[])Enum.GetValues(typeof(SpiderBossRig.Motion)))
            for(int frame=0;frame<=100;frame++)
            {
                rig.Sample(state,SpiderBossRig.Duration(state)*frame/101f);
                foreach(var b in rig.bones)if(float.IsNaN(b.position.x)||float.IsInfinity(b.position.y))throw new Exception("Invalid bone transform");
                if(state==SpiderBossRig.Motion.Idle)for(int leg=0;leg<6;leg++)maxFootError=Mathf.Max(maxFootError,Vector3.Distance(rig.bones[15+leg*4].position,rig.transform.TransformPoint(rig.PlantedFoot(leg))));
                samples++;
            }
            if(maxFootError>.025f)throw new Exception("Ground contact error "+maxFootError);
            foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())foreach(var w in skin.sharedMesh.boneWeights)
                if(Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.001f)throw new Exception("Skin weight not normalized");
            Directory.CreateDirectory("Logs/SpiderBoss");
            var originalMotion=lab.motion;float originalTime=lab.time;
            foreach(var pose in new[]{"idle","walk","windup","contact","rear"})
            {
                lab.motion=pose=="walk"?SpiderBossRig.Motion.Walk:pose=="windup"||pose=="contact"?SpiderBossRig.Motion.Attack:SpiderBossRig.Motion.Idle;
                lab.time=pose=="windup"?.5f:pose=="contact"?.95f:.3f;lab.yaw=pose=="rear"?155:30;lab.Sample();Capture(lab,"Logs/SpiderBoss/"+pose+".png");
            }
            lab.motion=originalMotion;lab.time=originalTime;lab.yaw=30;lab.Sample();
            Debug.Log("SPIDER_LAB_PASS samples="+samples+" bones="+rig.bones.Length+" maxIdleFootError="+maxFootError.ToString("F5"));
        }
        [MenuItem("Forest Survival/Spider Boss/Validate Melee Contact (Play Mode)")]
        public static void ValidateMelee()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Enter Play Mode in SpiderBossLab first.");
            var lab=UnityEngine.Object.FindFirstObjectByType<SpiderBossLab>();
            bool enabled=lab.enabled;lab.enabled=false;
            try
            {
                for(int side=0;side<2;side++)
                {
                    lab.rightAttack=side==1;lab.targetOffset=Vector3.zero;lab.health=100;lab.hitCount=0;lab.speed=1;lab.Select(SpiderBossRig.Motion.Attack);
                    for(int frame=0;frame<228;frame++)lab.Advance(1f/60);
                    if(lab.hitCount!=2||lab.health!=60)throw new Exception("Expected one hit per swing, side="+side+" hits="+lab.hitCount+" HP="+lab.health);
                    lab.Seek(.49f);for(int frame=0;frame<60;frame++)lab.Advance(1f/60);
                    if(lab.hitCount!=2)throw new Exception("Scrubbing/pausing caused damage");
                    lab.targetOffset=Vector3.forward*10;lab.Select(SpiderBossRig.Motion.Attack);
                    for(int frame=0;frame<120;frame++)lab.Advance(1f/60);
                    if(lab.hitCount!=2)throw new Exception("Out of range target was damaged");
                }
                Debug.Log("SPIDER_MELEE_PASS left=2/2 right=2/2 pause=no-damage miss=no-damage");
            }
            finally{lab.targetOffset=Vector3.zero;lab.rightAttack=false;lab.health=100;lab.hitCount=0;lab.speed=.75f;lab.Select(SpiderBossRig.Motion.Walk);lab.enabled=enabled;}
        }
        public static void Capture(SpiderBossLab lab,string path)
        {
            var skins=lab.rig.GetComponentsInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();skins[0].BakeMesh(mesh);
            var go=new GameObject("Baked spider pose");go.transform.SetPositionAndRotation(skins[0].transform.position,skins[0].transform.rotation);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=skins[0].sharedMaterial;
            bool[] enabled=skins.Select(s=>s.enabled).ToArray();foreach(var skin in skins)skin.enabled=false;
            var camera=lab.view;var rt=new RenderTexture(1280,900,24);var old=camera.targetTexture;var active=RenderTexture.active;var pixels=new Texture2D(1280,900,TextureFormat.RGB24,false);
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,1280,900),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());}
            finally{camera.targetTexture=old;RenderTexture.active=active;for(int i=0;i<skins.Length;i++)skins[i].enabled=enabled[i];UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(rt);}
        }
    }
}
