using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class SurvivorModelSetup
    {
        const string Art = "Assets/Art/Characters/Survivor";
        const string ModelPath = Art + "/Survivor_v01.fbx";
        const string PrefabPath = "Assets/Resources/Characters/Survivor.prefab";

        [MenuItem("Forest Survival/Rebuild Survivor Model Prefab")]
        public static void Build()
        {
            SoldierModelSetup.Build();
        }

        public static void BuildLegacy()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing survivor FBX.");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.globalScale = 1;
            importer.useFileScale = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            foreach (string name in new[] { "head_albedo", "outfit_albedo" })
            {
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(Art + "/Textures/" + name + ".png");
                textureImporter.textureType = TextureImporterType.Default;
                textureImporter.sRGBTexture = true;
                textureImporter.maxTextureSize = 2048;
                textureImporter.mipmapEnabled = true;
                textureImporter.textureCompression = TextureImporterCompression.Compressed;
                textureImporter.SaveAndReimport();
            }
            Directory.CreateDirectory(Art + "/Materials");
            Directory.CreateDirectory("Assets/Resources/Characters");
            AssetDatabase.Refresh();
            Material head = MakeMaterial("Head", "head_albedo", Color.white, .25f);
            Material cloth = MakeMaterial("Clothing", "outfit_albedo", Color.white, .12f);
            Material skin = MakeMaterial("Arms", "outfit_albedo", Color.white, .25f);
            Material leather = MakeMaterial("Leather", "outfit_albedo", Color.white, .28f);
            Material metal = MakeMaterial("Hardware", "outfit_albedo", Color.white, .6f, .7f);
            Material hair = MakeMaterial("Hair", null, new Color(.025f, .028f, .032f), .18f);

            GameObject root = new GameObject("Survivor visual");
            try
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
                model.transform.SetParent(root.transform, false);
                // Export marker records the Blender character's actual forward axis.
                Transform forward = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "CharacterForward");
                if (forward == null) throw new InvalidOperationException("FBX orientation marker missing.");
                Vector3 direction = model.transform.InverseTransformPoint(forward.position);
                model.transform.localRotation = Quaternion.FromToRotation(direction.normalized, Vector3.forward);
                forward.gameObject.SetActive(false);
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length != 3) throw new InvalidOperationException("Expected 3 character renderers, got " + renderers.Length);
                foreach (Renderer renderer in renderers)
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        string name = materials[i] != null ? materials[i].name : "";
                        materials[i] = renderer.name.Contains("Head") ? head : renderer.name.Contains("Hair") ? hair
                            : name.Contains("Hardware") ? metal : name.Contains("Skin") ? skin
                            : name.Contains("leather") || name.Contains("rubber") ? leather : cloth;
                    }
                    renderer.sharedMaterials = materials;
                    if (renderer is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                }
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                if (bounds.size.y < 1.6f || bounds.size.y > 2f) throw new InvalidOperationException("Unexpected model height: " + bounds.size.y);
                // The source origin is at the soles. Skinned bounds include padding,
                // so using their minimum as a foot position would make the model float.
                model.transform.localPosition = Vector3.zero;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
                foreach (Animator animator in root.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null) throw new InvalidOperationException("Could not save character prefab.");
                AssetDatabase.SaveAssets();
                Debug.Log("SURVIVOR_IMPORT_PASS height=" + bounds.size.y + " renderers=" + renderers.Length + " facing=" + direction);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            CreatePreviewScene();
            ValidateVisibility();
        }

        static void ValidateVisibility()
        {
            var test = new GameObject("Survivor import check");
            try
            {
                Survivor player = test.AddComponent<Survivor>();
                GameObject visual = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), test.transform);
                player.SetBody(visual);
                Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
                var setVisible = typeof(Survivor).GetMethod("SetBodyVisible", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                setVisible.Invoke(player, new object[] { false });
                if (renderers.Any(r => r.enabled)) throw new InvalidOperationException("First-person body visibility failed.");
                setVisible.Invoke(player, new object[] { true });
                if (renderers.Any(r => !r.enabled)) throw new InvalidOperationException("Third-person body visibility failed.");
                if (visual.GetComponentsInChildren<Transform>(true).Any(t => t.gameObject.layer != 2)) throw new InvalidOperationException("Character raycast layer mismatch.");
                if (visual.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Visual prefab must not add colliders.");
                Debug.Log("SURVIVOR_VISIBILITY_PASS: 3 renderers toggle, ignore-raycast layers, no extra colliders.");
            }
            finally { UnityEngine.Object.DestroyImmediate(test); }
        }

        static Material MakeMaterial(string name, string texture, Color color, float smoothness, float metallic = 0)
        {
            string path = Art + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Standard");
            material.color = color;
            material.mainTexture = texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + texture + ".png");
            if (texture != null && material.mainTexture == null) throw new InvalidOperationException("Texture missing: " + texture);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void CreatePreviewScene()
        {
            const string path = "Assets/Scenes/SurvivorPreview.unity";
            // Keep a user's edits if they have already customized this preview scene.
            if (File.Exists(path)) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
                Camera camera = new GameObject("Character preview camera").AddComponent<Camera>();
                camera.transform.position = new Vector3(1.5f, 1.55f, 3.5f);
                camera.transform.LookAt(new Vector3(0, .95f, 0));
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.1f, .13f, .14f);
                camera.fieldOfView = 35;
                camera.gameObject.AddComponent<AudioListener>();
                Light light = new GameObject("Soft key").AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.15f;
                light.transform.rotation = Quaternion.Euler(35, -145, 0);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
                RenderSettings.fog = false;
                EditorSceneManager.SaveScene(scene, path);
            }
            finally
            {
                if (previous.Any(s => s.isLoaded) && previous.Any(s => s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.OpenScene("Assets/Scenes/ForestPrototype.unity");
            }
        }
    }
}
