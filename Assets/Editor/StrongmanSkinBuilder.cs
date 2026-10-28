using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class StrongmanSkinBuilder
    {
        public const string Art = "Assets/Art/Characters/Strongman";
        public const string ModelPath = Art + "/Strongman_Game.fbx";
        public const string PrefabPath = "Assets/Resources/Characters/Strongman.prefab";
        public static readonly string[] Motions = { "Idle", "Walk", "Run", "Air", "Knife_Action" };

        [MenuItem("Forest Survival/Skins/Build Strongman")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new Exception("Strongman FBX is missing. Run CharacterLab/Strongman/prepare_game.py first.");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importCameras = importer.importLights = importer.addCollider = false;
            importer.optimizeGameObjects = false;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.indexFormat = ModelImporterIndexFormat.Auto;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = !clip.name.Contains("Knife");
                clip.lockRootRotation = clip.lockRootPositionXZ = clip.lockRootHeightY = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            var motions = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            string controllerPath = Art + "/Strongman.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (string name in Motions)
            {
                var motion = motions.SingleOrDefault(a => a.name.EndsWith("_" + name, StringComparison.Ordinal));
                if (motion == null) throw new Exception("Missing Strongman animation: " + name);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? machine.AddState(name);
                state.motion = motion;
                if (name == "Idle") machine.defaultState = state;
            }
            var baseColor = Texture("BaseColor", true, false);
            var normal = Texture("Normal", false, true);
            var metallic = Texture("MetallicSmoothness", false, false);
            string materialPath = Art + "/Strongman.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.color = Color.white;
            material.mainTexture = baseColor;
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap", metallic);
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetFloat("_GlossMapScale", .25f);
            EditorUtility.SetDirty(material);
            var root = new GameObject("Strongman");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponentInChildren<Animator>() ?? model.AddComponent<Animator>();
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    renderer.updateWhenOffscreen = true;
                    renderer.quality = SkinQuality.Bone4;
                    renderer.localBounds = new Bounds(new Vector3(0, .9f, 0), new Vector3(3, 3, 3));
                }
                root.AddComponent<SurvivorVisualMotion>();
                var fit = root.AddComponent<SurvivorEquipmentFit>();
                fit.rifleOffset = new Vector3(.05f, .15f, .22f);
                fit.pistolOffset = new Vector3(.11f, .14f, .20f);
                fit.toolOffset = new Vector3(0, -.12f, .25f);
                fit.elbowWidth = 1.2f;
                fit.crouchDrop = .35f;
                fit.keepGripOutsideBody = true;
                fit.thirdPersonCameraOffset = new Vector3(.4f, .25f, 0);
                fit.shoulderForwardAngle = 10;
                fit.upwardAimCameraShift = 1.8f;
                fit.worldWeaponScale = 1.25f;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                string skinPath = "Assets/Resources/Skins/Strongman.asset";
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkin>(skinPath);
                if (skin == null) { skin = ScriptableObject.CreateInstance<CharacterSkin>(); AssetDatabase.CreateAsset(skin, skinPath); }
                skin.id = "strongman";
                skin.displayName = "LỰC SĨ";
                skin.description = "Cặp kính quen thuộc, cơ bắp cuồn cuộn và áo lông trắng.\nSẵn sàng bước vào khu rừng Huyết Mộc.";
                skin.modelPrefab = prefab;
                skin.order = 20;
                EditorUtility.SetDirty(skin);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                Directory.CreateDirectory("Assets/Resources/StrongmanArms");
                var armsMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/StrongmanArms/Surface.mat");
                if (armsMaterial == null)
                    AssetDatabase.CreateAsset(new Material(material), "Assets/Resources/StrongmanArms/Surface.mat");
                else { armsMaterial.CopyPropertiesFromMaterial(material); EditorUtility.SetDirty(armsMaterial); }
                var hands = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/StrongmanArms/Hands.mat");
                if (hands == null) { hands = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(hands, "Assets/Resources/StrongmanArms/Hands.mat"); }
                hands.color = new Color(.76f, .58f, .53f);
                hands.SetFloat("_Glossiness", .16f); hands.SetFloat("_Metallic", 0); EditorUtility.SetDirty(hands);
                AssetDatabase.SaveAssets();
                Debug.Log("STRONGMAN_BUILD_PASS clips=" + motions.Length);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Texture2D Texture(string name, bool srgb, bool normal)
        {
            string path = Art + "/Textures/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new Exception("Missing Strongman texture " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = name == "MetallicSmoothness" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void BuildAndValidate()
        {
            Build();
            StrongmanSkinValidation.Run();
        }
    }
}
