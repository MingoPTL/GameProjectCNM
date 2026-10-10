using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class SoldierModelSetup
    {
        const string Art = "Assets/Art/Characters/Soldier";
        const string Model = Art + "/Soldier_Personalized.fbx";
        const string Prefab = "Assets/Resources/Characters/Survivor.prefab";
        [MenuItem("Forest Survival/Rebuild Personalized Soldier")]
        public static void Build()
        {
            Directory.CreateDirectory(Art + "/Materials");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            if (importer == null) throw new Exception("Missing personalized soldier FBX");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importCameras = importer.importLights = importer.addCollider = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var settings = importer.defaultClipAnimations;
            foreach (var clip in settings)
            {
                clip.loopTime = !clip.name.Contains("Knife");
                clip.lockRootRotation = clip.lockRootPositionXZ = clip.lockRootHeightY = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionXZ = clip.keepOriginalPositionY = true;
            }
            importer.clipAnimations = settings; importer.SaveAndReimport();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "/Soldier.controller")
                ?? AnimatorController.CreateAnimatorControllerAtPath(Art + "/Soldier.controller");
            var machine = controller.layers[0].stateMachine;
            foreach (string name in new[] { "Idle", "Walk", "Run", "Air", "Knife_Action" })
            {
                var clip = clips.FirstOrDefault(c => c.name.EndsWith(name, StringComparison.OrdinalIgnoreCase));
                if (clip == null) throw new Exception("Missing soldier animation " + name);
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name);
                state.motion = clip;
                if (name == "Idle") machine.defaultState = state;
            }
            var cloth = Material("Soldier", "soldier", Color.white);
            var face = Material("Face", "head_albedo", Color.white);
            var hair = Material("Hair", null, new Color(.025f,.028f,.032f));
            var neck = Material("Neck", null, new Color(.46f,.275f,.175f));
            var collar = Material("Collar", null, new Color(.043f,.052f,.037f));
            var root = new GameObject("Personalized Soldier");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
                model.transform.SetParent(root.transform, false);
                var marker = model.GetComponentsInChildren<Transform>().First(t => t.name == "CharacterForward");
                Vector3 forward = model.transform.InverseTransformPoint(marker.position);
                model.transform.localRotation = Quaternion.FromToRotation(forward.normalized, Vector3.forward);
                model.transform.localScale = Vector3.one * .96f;
                marker.gameObject.SetActive(false);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    Material mat = renderer.name.Contains("Head") ? face : renderer.name.Contains("Hair") ? hair
                        : renderer.name.Contains("Neck") ? neck : renderer.name.StartsWith("Field_") ? collar : cloth;
                    renderer.sharedMaterials = Enumerable.Repeat(mat, renderer.sharedMaterials.Length).ToArray();
                    if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                }
                var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                root.AddComponent<SurvivorVisualMotion>();
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                Debug.Log("SOLDIER_REPLACED_PLAYER_PASS clips=" + clips.Length + " forward=" + forward);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

        }
        static Material Material(string name, string texture, Color color)
        {
            string path = Art + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find("Standard"); mat.color = color;
            mat.mainTexture = texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + texture + ".png");
            if (texture != null && mat.mainTexture == null) throw new Exception("Missing texture " + texture);
            mat.SetFloat("_Glossiness", .12f); EditorUtility.SetDirty(mat); return mat;
        }
    }
}

