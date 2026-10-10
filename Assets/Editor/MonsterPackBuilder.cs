using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class MonsterPackBuilder
    {
        const string Art = "Assets/Art/Monsters";
        const string Output = "Assets/Resources/Monsters";
        static readonly string[] Names = { "BloodsacCrawler", "MycoCrawler", "GiantMutant" };

        [MenuItem("Forest Survival/Rebuild Monsters")]
        public static void Build()
        {
            Directory.CreateDirectory(Art + "/Materials");
            Directory.CreateDirectory(Output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string name in Names) BuildOne(name);
            InfectedSurvivorBuilder.Build();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MONSTER_BUILD_COMPLETE: 4 textured animated enemy prefabs.");
        }

        static void BuildOne(string name)
        {
            string modelPath = Art + "/Models/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer == null) throw new Exception("Missing monster model: " + modelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var clipSettings = importer.defaultClipAnimations;
            foreach (var clip in clipSettings)
                clip.loopTime = clip.name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    clip.name.IndexOf("run", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    clip.name.IndexOf("walk", StringComparison.OrdinalIgnoreCase) >= 0;
            importer.clipAnimations = clipSettings;
            importer.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (clips.Length == 0) throw new Exception("No animations in " + modelPath);
            AnimationClip idle = Find(clips, "idle") ?? clips[0];
            AnimationClip run = Find(clips, "run") ?? Find(clips, "walk") ?? idle;
            AnimationClip attack = Find(clips, "attack") ?? Find(clips, "punch") ?? Find(clips, "slam") ?? run;
            string controllerPath = Output + "/" + name + ".controller";
            AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            machine.AddState("Idle").motion = idle;
            machine.AddState("Run").motion = run;
            machine.AddState("Attack").motion = attack;
            machine.defaultState = machine.states.First(s => s.state.name == "Idle").state;

            var root = new GameObject(name);
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                instance.transform.SetParent(visual, false);
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) throw new Exception("No renderer in " + modelPath);
                var material = MaterialFor(name);
                foreach (Renderer renderer in renderers)
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (longest < .01f) throw new Exception("Invalid model bounds: " + name);
                visual.localScale = Vector3.one * (2.2f / longest);
                // Place the lowest mesh point on the terrain while the controller stays at ground level.
                visual.localPosition = Vector3.up * (-bounds.min.y * visual.localScale.y);
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/" + name + ".prefab");
                Debug.Log("MONSTER_READY " + name + " idle=" + idle.name + " run=" + run.name + " attack=" + attack.name);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static AnimationClip Find(AnimationClip[] clips, string term) => clips.FirstOrDefault(c =>
            c.name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);

        static Material MaterialFor(string name)
        {
            string path = Art + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            string prefix = name == "GiantMutant" ? "GiantMutant_Image_0" : name + "_PSX_BaseColor";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + prefix + ".png");
            if (texture == null) throw new Exception("Missing monster texture: " + prefix);
            material.mainTexture = texture;
            material.color = Color.white;
            material.SetFloat("_Glossiness", .08f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
