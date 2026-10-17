using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class VenomSkinBuilder
    {
        const string Art = "Assets/Art/Characters/Venom";
        [MenuItem("Forest Survival/Skins/Build Venom")]
        public static void Build()
        {
            string path = Art + "/Venom_Game.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic; importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = false;
            importer.optimizeGameObjects = false; importer.isReadable = true;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.loopTime = true; clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true; }
            importer.clipAnimations = clips; importer.SaveAndReimport();
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var motions = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(a => !a.name.StartsWith("__preview__")).ToArray();
            string controllerPath = Art + "/Venom.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (string name in new[] { "Idle", "Walk", "Run", "Air" })
            {
                var motion = motions.FirstOrDefault(a => a.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
                if (motion == null) throw new Exception("Missing Venom motion: " + name);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? machine.AddState(name);
                state.motion = motion; if (name == "Idle") machine.defaultState = state;
            }
            Material body = Material("Body", "venom body texture.jpg", .15f, .6f);
            Material mouth = Material("Mouth", "venom mouth tounge teath texture.jpg", 0, .35f);
            var root = new GameObject("Venom");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(imported); model.transform.SetParent(root.transform, false);
                var animator = model.GetComponentInChildren<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => renderer.name.Contains("Body") ? body : mouth).ToArray();
                    renderer.updateWhenOffscreen = true;
                }
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
                root.AddComponent<SurvivorVisualMotion>();
                Directory.CreateDirectory("Assets/Resources/Characters"); Directory.CreateDirectory("Assets/Resources/Skins");
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Characters/Venom.prefab");
                string skinPath = "Assets/Resources/Skins/Venom.asset";
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkin>(skinPath);
                if (skin == null) { skin = ScriptableObject.CreateInstance<CharacterSkin>(); AssetDatabase.CreateAsset(skin, skinPath); }
                skin.id = "venom"; skin.displayName = "VENOM"; skin.description = "Sắc đen symbiote, đôi mắt trắng và nụ cười đầy răng nanh.\nMột diện mạo mới cho người sống sót.";
                skin.modelPrefab = prefab; skin.order = 10; EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssets(); Debug.Log("VENOM_SKIN_BUILD_PASS motions=" + motions.Length + " renderers=" + model.GetComponentsInChildren<SkinnedMeshRenderer>().Length);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        static Material Material(string name, string texture, float metallic, float gloss)
        {
            string path = Art + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + texture);
            if (material.mainTexture == null) throw new Exception("Missing Venom texture: " + texture);
            material.SetFloat("_Metallic", metallic); material.SetFloat("_Glossiness", gloss); EditorUtility.SetDirty(material); return material;
        }
    }
}
