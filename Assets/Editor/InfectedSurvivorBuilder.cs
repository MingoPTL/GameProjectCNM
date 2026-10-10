using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class InfectedSurvivorBuilder
    {
        const string Art = "Assets/Art/Monsters/Codersan";
        const string Output = "Assets/Resources/Monsters/InfectedSurvivor";

        [MenuItem("Forest Survival/Rebuild Infected Survivor")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string file in new[] { "InfectedSurvivor.fbx", "Idle.fbx" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(Art + "/" + file);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.importAnimation = file == "Idle.fbx";
                importer.importCameras = importer.importLights = importer.addCollider = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.optimizeGameObjects = false;
                importer.SaveAndReimport();
                if (file == "Idle.fbx")
                {
                    var settings = importer.defaultClipAnimations;
                    foreach (var clip in settings) { clip.loopTime = true; clip.lockRootPositionXZ = true; }
                    importer.clipAnimations = settings;
                    importer.SaveAndReimport();
                }
            }
            var idle = AssetDatabase.LoadAllAssetsAtPath(Art + "/Idle.fbx").OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__"));
            var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(Art + "/Run.anim");
            var runSettings = AnimationUtility.GetAnimationClipSettings(run);
            runSettings.loopTime = true; runSettings.loopBlendPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(run, runSettings);
            EditorUtility.SetDirty(run);
            // Author a short humanoid swipe. The downloaded pack only includes locomotion.
            var attack = new AnimationClip { name = "InfectedSwipe", frameRate = 30 };
            Curve(attack, "Spine Front-Back", .05f, .22f, .4f);
            Curve(attack, "Chest Left-Right", -.1f, -.25f, .3f);
            Curve(attack, "Right Arm Down-Up", -.4f, .15f, -.05f);
            Curve(attack, "Right Arm Front-Back", .2f, -.6f, .8f);
            Curve(attack, "Right Forearm Stretch", .1f, -.65f, .25f);
            Curve(attack, "Left Arm Down-Up", -.55f, -.3f, -.4f);
            Curve(attack, "Left Forearm Stretch", -.1f, -.4f, -.3f);
            Curve(attack, "Left Upper Leg Front-Back", .05f, .08f, .1f);
            Curve(attack, "Right Upper Leg Front-Back", -.05f, -.08f, -.1f);
            string attackPath = Art + "/InfectedSwipe.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(attackPath);
            if (existing == null) AssetDatabase.CreateAsset(attack, attackPath);
            else { EditorUtility.CopySerialized(attack, existing); UnityEngine.Object.DestroyImmediate(attack); attack = existing; }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output + ".controller");
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(Output + ".controller");
            var machine = controller.layers[0].stateMachine;
            SetState(machine, "Idle", idle); SetState(machine, "Run", run); SetState(machine, "Attack", attack);
            machine.defaultState = machine.states.First(s => s.state.name == "Idle").state;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "/InfectedSurvivor.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, Art + "/InfectedSurvivor.mat");
            }
            material.shader = Shader.Find("Standard");
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/InfectedSurvivor.png");
            material.color = new Color(.82f, .87f, .79f); material.SetFloat("_Glossiness", .08f);
            EditorUtility.SetDirty(material);
            var root = new GameObject("InfectedSurvivor");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/InfectedSurvivor.fbx"));
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new Exception("Invalid infected survivor humanoid avatar");
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                foreach (var renderer in renderers)
                {
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    renderer.updateWhenOffscreen = true;
                }
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                model.transform.localScale *= 1.82f / bounds.size.y;
                model.transform.localPosition = Vector3.up * (-bounds.min.y * 1.82f / bounds.size.y);
                PrefabUtility.SaveAsPrefabAsset(root, Output + ".prefab");
                Debug.Log("INFECTED_SURVIVOR_BUILD_PASS renderers=" + renderers.Length + " originalHeight=" + bounds.size.y + " humanoid=" + animator.avatar.isHuman);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Validate();
        }

        static void SetState(AnimatorStateMachine machine, string name, AnimationClip clip)
        {
            var state = machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name);
            state.motion = clip;
        }
        static void Curve(AnimationClip clip, string muscle, float rest, float windup, float strike)
        {
            if (!HumanTrait.MuscleName.Contains(muscle)) throw new Exception("Unknown humanoid muscle: " + muscle);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle),
                new AnimationCurve(new Keyframe(0, rest), new Keyframe(.18f, windup), new Keyframe(.36f, strike), new Keyframe(.64f, rest)));
        }
        public static void Validate()
        {
            var prefabs = Resources.LoadAll<GameObject>("Monsters");
            if (prefabs.Length != 4 || !prefabs.Any(p => p.name == "InfectedSurvivor")) throw new Exception("Expected four monster variants");
            var instance = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Monsters/InfectedSurvivor"));
            try
            {
                var animator = instance.GetComponentInChildren<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                foreach (string state in new[] { "Idle", "Run", "Attack" })
                {
                    animator.Play(state, 0, 0); animator.Update(0);
                    Vector3 before = hand.position;
                    animator.Update(.32f);
                    float movement = Vector3.Distance(before, hand.position);
                    if (!animator.GetCurrentAnimatorStateInfo(0).IsName(state) || movement < .001f)
                        throw new Exception("Animation failed: " + state + " movement=" + movement);
                    Debug.Log("INFECTED_ANIMATION_PASS " + state + " handMovement=" + movement);
                }
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                    if (renderer.sharedMaterials.Any(m => m == null || m.mainTexture == null || m.shader.name != "Standard"))
                        throw new Exception("Missing infected survivor Standard material/texture");
                Debug.Log("INFECTED_SURVIVOR_VALIDATION_PASS variants=" + prefabs.Length);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        public static void RenderPreview()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("Monsters/InfectedSurvivor"));
            var animator = model.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind(); animator.Play("Idle", 0, 0); animator.Update(1f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(2.2f, 1.4f, 3.6f);
            camera.transform.LookAt(new Vector3(0, .95f, 0));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.09f, .11f, .13f); camera.fieldOfView = 32;
            var light = new GameObject("Key").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(40, -145, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.6f, .6f, .6f); RenderSettings.fog = false;
            var rt = new RenderTexture(800, 1000, 24);
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var image = new Texture2D(800, 1000, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 800, 1000), 0, 0); image.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../../../CharacterLab/CodersanMonster"));
            File.WriteAllBytes(Path.Combine(folder, "InfectedSurvivor_preview.png"), image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("INFECTED_PREVIEW_RENDERED " + folder);
        }
    }
}
