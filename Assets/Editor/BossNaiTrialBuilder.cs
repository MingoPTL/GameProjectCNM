using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ForestSurvival.Editor
{
    /// <summary>Build from a fixed legacy baseline; promotion to the game is explicit.</summary>
    public static class BossNaiTrialBuilder
    {
        public const string Folder = "Assets/Art/BossNaiTrial";
        public const string ScenePath = "Assets/Scenes/BossNaiModelTrialArena.unity";
        public const string PrefabPath = Folder + "/BossNaiTrial.prefab";
        public const string BaselinePath = "Assets/Editor/BossNaiLegacyConfig.asset";
        const float Height = 3.5f;

        [MenuItem("Forest Survival/Wendigo/New Model Trial/Build Assets and Arena")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Source/NewBoss.fbx");
            if (source == null) throw new FileNotFoundException("Import the supplied FBX as " + Folder + "/Source/NewBoss.fbx first.");
            var filter = source.GetComponentInChildren<MeshFilter>();
            var input = filter.sharedMesh;
            var points = input.vertices.Select(filter.transform.TransformPoint).ToArray();
            var normals = input.normals.Select(filter.transform.TransformDirection).ToArray();
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) bounds.Encapsulate(p);
            var center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            for (int i = 0; i < points.Length; i++) points[i] = (points[i] - center) * (Height / bounds.size.y);

            var root = Object.Instantiate(Resources.Load<GameObject>("Creatures/BossNai"));
            root.name = "BossNai New Model Trial";
            try
            {
                Object.DestroyImmediate(root.GetComponent<LODGroup>());
                foreach (var old in root.GetComponentsInChildren<SkinnedMeshRenderer>()) Object.DestroyImmediate(old.gameObject);
                var rig = root.GetComponent<CreatureRig>();
                var joints = Joints();
                foreach (int i in Enumerable.Range(0, rig.bones.Length).OrderBy(i => Depth(rig.bones[i])))
                {
                    rig.bones[i].position = joints[i] * Height;
                    rig.bones[i].rotation = Quaternion.identity;
                }
                rig.height = Height;
                rig.compactBossMelee = true;
                rig.leftLandingFoot = new Vector3(.50f, 0, -.40f);
                rig.rightLandingFoot = new Vector3(-.50f, 0, -.40f);
                rig.palmRestDirection = new Vector3(0, -.09f, .025f);
                rig.CaptureRest();
                rig.mouth.localPosition = new Vector3(0, -.04f, .18f);
                rig.leftBlade.localPosition = rig.rightBlade.localPosition = new Vector3(0, -.18f, .05f);
                rig.castPoint.localPosition = new Vector3(0, .3f, .1f);
                Material material = MakeMaterial();
                rig.bossLavaMaterial = material;
                var lods = new LOD[3];
                float[] cells = { .0035f, .007f, .014f };
                float[] thresholds = { .25f, .10f, .012f };
                for (int lod = 0; lod < lods.Length; lod++)
                {
                    var mesh = CreatureAssetBuilder.Reduce(input, points, normals, Height * cells[lod]);
                    mesh.name = "Trial Wendigo LOD" + lod;
                    var vertices = mesh.vertices;
                    mesh.boneWeights = vertices.Select(p => Weight(p / Height, joints)).ToArray();
                    mesh.bindposes = rig.bones.Select(b => b.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
                    mesh.colors = vertices.Select(p => ChestMask(p / Height)).ToArray();
                    var curl = new Vector3[vertices.Length];
                    for (int i = 0; i < curl.Length; i++)
                    {
                        Vector3 p = vertices[i] / Height;
                        float finger = S(.30f, .35f, Mathf.Abs(p.x)) * (1 - S(.23f, .28f, p.y));
                        curl[i] = new Vector3(0, .025f, .035f) * (Height * finger);
                    }
                    mesh.AddBlendShapeFrame("ClenchFists", 100, curl, null, null);
                    string meshPath = Folder + "/TrialLOD" + lod + ".asset";
                    SaveMesh(mesh, meshPath);
                    var go = new GameObject("Trial skin LOD" + lod);
                    go.transform.SetParent(root.transform, false);
                    var skin = go.AddComponent<SkinnedMeshRenderer>();
                    skin.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    skin.sharedMaterial = material;
                    skin.bones = rig.bones; skin.rootBone = rig.bones[0];
                    skin.quality = SkinQuality.Bone4;
                    // Includes the overhead fists and airborne pose, avoiding culling pops.
                    skin.localBounds = new Bounds(Vector3.up * 2, new Vector3(8, 10, 8));
                    skin.shadowCastingMode = ShadowCastingMode.On;
                    skin.receiveShadows = true;
                    lods[lod] = new LOD(thresholds[lod], new Renderer[] { skin });
                    Debug.Log("TRIAL_MESH LOD" + lod + " vertices=" + skin.sharedMesh.vertexCount + " triangles=" + skin.sharedMesh.triangles.Length / 3);
                }
                var group = root.AddComponent<LODGroup>(); group.SetLODs(lods); group.RecalculateBounds();
                // Stable LOD reference size, independent of animated antler bounds.
                group.size = Height; group.localReferencePoint = Vector3.up * Height * .5f;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
            BuildArena();
            AssetDatabase.SaveAssets();
            CapturePoses();
            Debug.Log("BOSS_NEW_MODEL_TRIAL_READY " + ScenePath);
        }

        static int Depth(Transform t) { int d = 0; while (t.parent != null) { d++; t = t.parent; } return d; }

        static Vector3[] Joints()
        {
            var j = new Vector3[58];
            j[0]=new Vector3(0,.365f,-.105f); j[21]=new Vector3(0,.405f,-.09f);
            j[38]=new Vector3(0,.44f,-.065f); j[1]=new Vector3(0,.475f,-.035f);
            j[18]=new Vector3(0,.535f,.025f); j[39]=new Vector3(0,.595f,.09f);
            j[2]=new Vector3(0,.65f,.22f); j[3]=new Vector3(0,.65f,.32f);
            j[4]=new Vector3(0,.60f,.37f); j[5]=new Vector3(0,.335f,-.23f);
            for (int side=0;side<2;side++)
            {
                float x=side==0?1:-1; int arm=side==0?6:9, leg=side==0?12:15;
                j[arm]=new Vector3(x*.205f,.59f,.075f);
                j[arm+1]=new Vector3(x*.30f,.435f,.005f);
                j[arm+2]=new Vector3(x*.375f,.295f,.12f);
                j[leg]=new Vector3(x*.105f,.355f,-.12f);
                j[leg+1]=new Vector3(x*.14f,.235f,-.005f);
                j[leg+2]=new Vector3(x*.17f,.045f,-.145f);
                j[19+side]=new Vector3(x*.12f,.59f,.08f);
                j[22+side]=Vector3.Lerp(j[arm+1],j[arm+2],.5f);
                j[24+side]=Vector3.Lerp(j[arm],j[arm+1],.5f);
                j[26+side]=Vector3.Lerp(j[leg],j[leg+1],.5f);
                j[28+side*2]=j[arm+2]+new Vector3(0,-.05f,.012f);
                j[29+side*2]=j[arm+2]+new Vector3(0,-.10f,.025f);
                j[32+side]=j[leg+2]+new Vector3(0,-.015f,.05f);
                j[34+side]=new Vector3(x*.14f,.77f,.32f);
                j[36+side]=new Vector3(x*.34f,.67f,.32f);
                j[40+side]=new Vector3(x*.16f,.59f,.075f);
                j[42+side]=Vector3.Lerp(j[arm],j[arm+1],.2f);
                j[44+side]=j[arm+1]; j[46+side]=j[arm+2];
                j[48+side]=j[leg]; j[50+side]=j[leg+1];
                j[52+side]=new Vector3(x*.16f,.13f,-.16f);
                j[54+side]=j[leg+2]; j[56+side]=new Vector3(x*.07f,.39f,-.10f);
            }
            return j;
        }

        static Color ChestMask(Vector3 p)
        {
            float mask=(1-S(.12f,.205f,Mathf.Abs(p.x))) * S(.35f,.40f,p.y)
                * (1-S(.57f,.63f,p.y)) * S(-.03f,.08f,p.z);
            return new Color(mask,0,0,1);
        }
        static float S(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static BoneWeight Pair(int a,int b,float t) => new BoneWeight { boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t };
        static BoneWeight Weight(Vector3 p,Vector3[] joints)
        {
            int[] axis={0,21,38,1,18,39}; int segment=0;
            while(segment<axis.Length-2 && p.y>joints[axis[segment+1]].y)segment++;
            var body=Pair(axis[segment],axis[segment+1],S(joints[axis[segment]].y,joints[axis[segment+1]].y,p.y));
            float legs=(1-S(.30f,.38f,p.y))*S(.035f,.085f,Mathf.Abs(p.x));
            body=Blend(body,Limb(p,joints,p.x>=0?12:15),legs);
            body=Blend(body,Pair(5,5,0),(1-S(-.24f,-.19f,p.z))*(1-S(.38f,.45f,p.y))*(1-S(.04f,.085f,Mathf.Abs(p.x))));
            // The forearms hang OUTSIDE the hips in this model. The old rig's
            // narrow waist mask incorrectly assigned the outer pelvis to the arms.
            float sideBoundary=Mathf.Lerp(.24f,.18f,Mathf.InverseLerp(.35f,.60f,p.y));
            float arms=S(sideBoundary,sideBoundary+.045f,Mathf.Abs(p.x))*(1-S(.61f,.68f,p.y));
            // Wide hooves reach X=.27; low hanging claw tips reach X=.48.
            // Keep every distal claw on its hand, including tips below the knee.
            arms*=Mathf.Max(S(.16f,.24f,p.y),S(.30f,.35f,Mathf.Abs(p.x)));
            body=Blend(body,Limb(p,joints,p.x>=0?6:9),arms);
            // Hanging skulls belong to the head even when lower than the shoulders.
            float head=Mathf.Max(S(.665f,.72f,p.y),S(.20f,.275f,p.z)*S(.48f,.59f,p.y));
            var headWeights=Pair(2,3,S(.19f,.28f,p.z));
            return Blend(body,headWeights,head);
        }
        static BoneWeight Limb(Vector3 p,Vector3[] j,int start)
        {
            float blend=S(j[start+1].y+.055f,j[start+1].y-.055f,p.y);
            var weight=Pair(start,start+1,blend);
            return Blend(weight,Pair(start+2,start+2,0),S(j[start+2].y+.025f,j[start+2].y-.012f,p.y));
        }
        static BoneWeight Blend(BoneWeight a,BoneWeight b,float t)
        {
            if(t<=0)return a;if(t>=1)return b;
            var map=new System.Collections.Generic.Dictionary<int,float>();
            int[] ids={a.boneIndex0,a.boneIndex1,a.boneIndex2,a.boneIndex3,b.boneIndex0,b.boneIndex1,b.boneIndex2,b.boneIndex3};
            float[] w={a.weight0*(1-t),a.weight1*(1-t),a.weight2*(1-t),a.weight3*(1-t),b.weight0*t,b.weight1*t,b.weight2*t,b.weight3*t};
            for(int i=0;i<8;i++){if(!map.ContainsKey(ids[i]))map[ids[i]]=0;map[ids[i]]+=w[i];}
            var best=map.OrderByDescending(x=>x.Value).Take(4).ToArray();float total=best.Sum(x=>x.Value);
            int[] bi=new int[4];float[] bw=new float[4];
            for(int i=0;i<best.Length;i++){bi[i]=best[i].Key;bw[i]=best[i].Value/total;}
            return new BoneWeight{boneIndex0=bi[0],boneIndex1=bi[1],boneIndex2=bi[2],boneIndex3=bi[3],weight0=bw[0],weight1=bw[1],weight2=bw[2],weight3=bw[3]};
        }

        static Material MakeMaterial()
        {
            const string tex=Folder+"/Textures/texture_pbr_20250901";
            foreach(string suffix in new[]{"","_normal","_roughness","_metallic"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(tex+suffix+".png");
                importer.textureType=suffix=="_normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=suffix=="";importer.maxTextureSize=suffix==""||suffix=="_normal"?4096:2048;
                importer.anisoLevel=4;importer.SaveAndReimport();
            }
            string path=Folder+"/TrialWendigo.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(Shader.Find("ForestSurvival/TrialWendigo"));AssetDatabase.CreateAsset(mat,path);}
            mat.shader=Shader.Find("ForestSurvival/TrialWendigo");
            mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(tex+".png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex+"_normal.png"));
            mat.SetTexture("_RoughnessMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex+"_roughness.png"));
            mat.SetTexture("_MetalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex+"_metallic.png"));
            mat.SetFloat("_BumpScale",.65f);mat.SetFloat("_LavaPower",0);EditorUtility.SetDirty(mat);
            return mat;
        }
        static void SaveMesh(Mesh value,string path)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null){AssetDatabase.CreateAsset(value,path);return;}
            mesh.Clear();mesh.indexFormat=value.indexFormat;mesh.vertices=value.vertices;
            mesh.normals=value.normals;mesh.uv=value.uv;mesh.colors=value.colors;
            mesh.tangents=value.tangents;mesh.triangles=value.triangles;
            mesh.boneWeights=value.boneWeights;mesh.bindposes=value.bindposes;mesh.bounds=value.bounds;
            mesh.ClearBlendShapes();var delta=new Vector3[value.vertexCount];
            value.GetBlendShapeFrameVertices(0,0,delta,null,null);mesh.AddBlendShapeFrame("ClenchFists",100,delta,null,null);
            EditorUtility.SetDirty(mesh);Object.DestroyImmediate(value);
        }

        public static void BuildArena()
        {
            var original=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(BaselinePath);
            if(original==null)throw new InvalidOperationException("Missing legacy authoring baseline: "+BaselinePath);
            var projectile=Object.Instantiate(original.fireballPrefab);
            projectile.name="Trial Twin Fireball";
            try
            {
                var ball=projectile.GetComponent<FireballController>();
                var impact=Object.Instantiate(ball.impactPrefab);impact.name="Trial Fireball Impact x2.8";
                try
                {
                    impact.transform.localScale*=2.8f;
                    foreach(var ps in impact.GetComponentsInChildren<ParticleSystem>())
                    {var main=ps.main;main.scalingMode=ParticleSystemScalingMode.Hierarchy;}
                    foreach(var lamp in impact.GetComponentsInChildren<Light>())lamp.range*=2.8f;
                    ball.impactPrefab=PrefabUtility.SaveAsPrefabAsset(impact,Folder+"/TrialFireballImpact.prefab");
                }
                finally{Object.DestroyImmediate(impact);}
                ball.playerImpactForce=3.9f;
                ball.spinDegreesPerSecond*=1.4f;
                ball.speed=original.rangedSpeed*1.5f;
                var fireball=PrefabUtility.SaveAsPrefabAsset(projectile,Folder+"/TrialFireball.prefab");
                string path=Folder+"/TrialConfig.asset";
                var config=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(path);
                if(config==null){config=Object.Instantiate(original);AssetDatabase.CreateAsset(config,path);}
                else EditorUtility.CopySerialized(original,config);
                config.hunterPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                config.fireballPrefab=fireball;config.bossFireballKnockback=3.9f;
                config.bossScale=original.bossScale*.7f;
                config.rangedSpeed=original.rangedSpeed*1.5f;
                config.bossMeleeSpeed=1.7f;
                EditorUtility.SetDirty(config);
                // Open a copy additively; preserve the user's current scene and its edits.
                if(!File.Exists(ScenePath))AssetDatabase.CopyAsset("Assets/Scenes/BossNaiPractice.unity",ScenePath);
                var previous=SceneManager.GetActiveScene();
                var scene=SceneManager.GetSceneByPath(ScenePath);
                bool openedHere=!scene.IsValid() || !scene.isLoaded;
                if(openedHere)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
                try
                {
                    var round=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ForestRound>(true)).Single();
                    round.name="BossNai NEW MODEL - isolated combat trial";round.firstNightConfig=config;
                    var lab=round.GetComponent<BossPracticeArena>();lab.showBossHud=false;
                    lab.labTitle="BOSS NAI / NEW MODEL TRIAL";
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
                finally{if(openedHere)EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
            }
            finally{Object.DestroyImmediate(projectile);}
        }

        [MenuItem("Forest Survival/Wendigo/New Model Trial/Apply Boss to Main Game")]
        public static void PromoteToGame()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var trial=AssetDatabase.LoadAssetAtPath<FirstNightConfig>(Folder+"/TrialConfig.asset");
            var game=Resources.Load<FirstNightConfig>("FirstNight");
            if(trial==null || game==null)throw new InvalidOperationException("Missing boss configuration.");
            game.hunterPrefab=trial.hunterPrefab;game.bossScale=trial.bossScale;
            game.bossMeleeSpeed=trial.bossMeleeSpeed;
            game.fireballPrefab=trial.fireballPrefab;game.rangedSpeed=trial.rangedSpeed;
            game.bossFireballKnockback=trial.bossFireballKnockback;
            EditorUtility.SetDirty(game);AssetDatabase.SaveAssets();
        }

        public static void CapturePoses()
        {
            Directory.CreateDirectory("Logs/BossNaiTrial");
            var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            try
            {
                root.GetComponent<LODGroup>().ForceLOD(0);
                var rig=root.GetComponent<CreatureRig>();
                var states=new[]{ForestEnemy.State.Chase,ForestEnemy.State.DashWarning,ForestEnemy.State.Dash,ForestEnemy.State.GroundSmash,ForestEnemy.State.Ranged,ForestEnemy.State.Attack};
                var phases=new[]{0f,.65f,.45f,.55f,.6f,.48f};
                for(int i=0;i<states.Length;i++)
                {
                    rig.SmashGroundTarget=new Vector3(0,.025f,1.2f);
                    rig.Sample(0,states[i],phases[i],0,0);
                    CreatureAssetBuilder.Preview(root,"Logs/BossNaiTrial/pose_"+states[i],new Vector3(5,2.3f,7),new Vector3(0,1.8f,0));
                }
            }
            finally{Object.DestroyImmediate(root);}
        }
        [MenuItem("Forest Survival/Wendigo/New Model Trial/Open Combat Arena")]
        public static void Open() { EditorSceneManager.OpenScene(ScenePath); }
    }
}
