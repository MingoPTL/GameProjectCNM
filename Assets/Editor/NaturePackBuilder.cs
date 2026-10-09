using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival.Editor
{
    // Rebuild is optional: generated materials/prefabs/billboards are committed for teammates.
    public static class NaturePackBuilder
    {
        const string Art = "Assets/Art/PolyHaven";
        const string Output = "Assets/Resources/Nature";

        public static void Build()
        {
            if (Application.isBatchMode) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(Art + "/Materials");
            Directory.CreateDirectory(Art + "/Billboards");
            foreach (string folder in new[] { "", "/Trees", "/Rocks", "/Grass" }) Directory.CreateDirectory(Output + folder);
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Art + "/Textures"))
            {
                if (path.EndsWith(".meta")) continue;
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.maxTextureSize = 1024; importer.mipmapEnabled = true; importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.textureType = path.Contains("_nor_gl_") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !path.Contains("_alpha_") && !path.Contains("_nor_gl_");
                importer.SaveAndReimport();
            }
            foreach (string path in Directory.GetFiles(Art + "/Models", "*.fbx"))
            {
                ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.isReadable = true; importer.importAnimation = false;
                importer.importBlendShapes = false; importer.importCameras = false; importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.SaveAndReimport();
                MakePrefab(path.Replace('\\', '/'));
            }
            SaveCopy(MaterialFor("forrest_ground_01"), Output + "/Ground.mat");
            SaveCopy(MaterialFor("mountainside"), Output + "/MountainGround.mat");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("NATURE_BUILD_COMPLETE: 11 prefabs, 1K textures and tree billboards.");
        }

        static void SaveCopy(Material source, string path)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) AssetDatabase.CreateAsset(new Material(source), path);
            else EditorUtility.CopySerialized(source, existing);
        }

        static Texture2D Texture(string prefix, string suffix)
        {
            string path = Directory.GetFiles(Art + "/Textures", prefix + "_" + suffix + "_1k.*")
                .FirstOrDefault(p => !p.EndsWith(".meta"));
            return path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace('\\', '/'));
        }

        static Material MaterialFor(string name)
        {
            if (name.Contains("dead_branches")) name = name.Replace("dead_branches", "bark");
            string path = Art + "/Materials/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Texture2D color = Texture(name, "diff"), alpha = Texture(name, "alpha"), normal = Texture(name, "nor_gl");
            if (color == null) throw new InvalidOperationException("Missing colour texture for " + name);
            mat = new Material(Shader.Find(alpha != null ? "ForestSurvival/Foliage" : "Standard"));
            mat.name = name; mat.mainTexture = color; mat.enableInstancing = true;
            mat.SetFloat("_Glossiness", .08f);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (alpha != null) { mat.SetTexture("_AlphaTex", alpha); mat.SetFloat("_Cutoff", .4f); }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void MakePrefab(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            bool tree = new[] { "Pine", "Fir", "YoungPine", "YoungFir" }.Contains(name);
            bool grass = name.StartsWith("Grass"), fern = name == "Fern";
            GameObject root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            root.name = name;
            try
            {
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in renderers)
                {
                    r.sharedMaterials = r.sharedMaterials.Select(m => MaterialFor(m == null || m.name == "Default-Material" ? "pine_sapling_medium_bark" : m.name)).ToArray();
                    r.shadowCastingMode = grass || fern ? ShadowCastingMode.Off : ShadowCastingMode.On;
                }
                Renderer near = renderers.Single(r => r.name == "LOD0"), far = renderers.Single(r => r.name == "LOD1");
                Bounds bounds = near.bounds;
                LODGroup group = root.GetComponent<LODGroup>();
                if (group == null) group = root.AddComponent<LODGroup>();
                group.enabled = false;
                if (tree)
                {
                    Renderer[] cards = Billboard(root, near, far, bounds);
                    group.SetLODs(new[] { new LOD(.25f, new[] { near }), new LOD(.10f, new[] { far }), new LOD(.012f, cards) });
                    CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
                    collider.radius = Mathf.Max(.07f, bounds.size.y * .018f);
                    collider.height = bounds.size.y * .55f;
                    collider.center = new Vector3(0, bounds.min.y + collider.height / 2, 0);
                    // Use the lowest trunk vertices to match the collider to off-centre scanned trees.
                    MeshFilter filter = near.GetComponent<MeshFilter>();
                    Vector3[] feet = filter.sharedMesh.vertices.Select(v => root.transform.InverseTransformPoint(filter.transform.TransformPoint(v)))
                        .Where(v => v.y < bounds.min.y + bounds.size.y * .025f).ToArray();
                    if (feet.Length > 0)
                        collider.center += new Vector3((feet.Min(v => v.x) + feet.Max(v => v.x)) / 2, 0, (feet.Min(v => v.z) + feet.Max(v => v.z)) / 2);
                }
                else
                {
                    group.SetLODs(new[] { new LOD(grass || fern ? .025f : .08f, new[] { near }), new LOD(grass ? .009f : fern ? .009f : .004f, new[] { far }) });
                    if (!grass && !fern)
                    {
                        MeshCollider collider = far.gameObject.AddComponent<MeshCollider>();
                        collider.sharedMesh = far.GetComponent<MeshFilter>().sharedMesh;
                    }
                }
                group.RecalculateBounds(); group.size = bounds.size.y;
                group.localReferencePoint = root.transform.InverseTransformPoint(bounds.center);
                group.enabled = true;
                string folder = tree ? "/Trees" : name.StartsWith("Rock") ? "/Rocks" : grass ? "/Grass" : "";
                PrefabUtility.SaveAsPrefabAsset(root, Output + folder + "/" + name + ".prefab");
                Debug.Log("NATURE_PREFAB " + name + " bounds=" + bounds.size);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Renderer[] Billboard(GameObject root, Renderer near, Renderer far, Bounds bounds)
        {
            var result = new Renderer[2];
            far.enabled = false;
            Camera camera = new GameObject("Billboard bake camera").AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.orthographicSize = Mathf.Max(bounds.size.y / 2, Mathf.Max(bounds.size.x, bounds.size.z)) * 1.08f;
            camera.aspect = .5f; camera.nearClipPlane = .01f; camera.farClipPlane = 200;
            Color ambient = RenderSettings.ambientLight;
            AmbientMode ambientMode = RenderSettings.ambientMode;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white;
            RenderTexture target = new RenderTexture(512, 1024, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    Quaternion rotation = Quaternion.Euler(0, i * 90, 0);
                    camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * 60, rotation);
                    camera.Render();
                    RenderTexture previous = RenderTexture.active; RenderTexture.active = target;
                    Texture2D image = new Texture2D(512, 1024, TextureFormat.RGBA32, false);
                    image.ReadPixels(new Rect(0, 0, 512, 1024), 0, 0); image.Apply();
                    string texturePath = Art + "/Billboards/" + root.name + i + ".png";
                    File.WriteAllBytes(texturePath, image.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(image);
                    RenderTexture.active = previous; AssetDatabase.ImportAsset(texturePath);
                    TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                    importer.alphaIsTransparency = true; importer.mipmapEnabled = true;
                    importer.textureCompression = TextureImporterCompression.Compressed; importer.SaveAndReimport();
                    Material mat = new Material(Shader.Find("ForestSurvival/Foliage"));
                    mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath); mat.enableInstancing = true;
                    string matPath = Art + "/Billboards/" + root.name + i + ".mat";
                    SaveCopy(mat, matPath); UnityEngine.Object.DestroyImmediate(mat);
                    GameObject card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    UnityEngine.Object.DestroyImmediate(card.GetComponent<Collider>());
                    card.name = "Distant canopy " + i; card.transform.SetParent(root.transform, false);
                    card.transform.position = bounds.center; card.transform.rotation = rotation;
                    card.transform.localScale = new Vector3(camera.orthographicSize, camera.orthographicSize * 2, 1);
                    result[i] = card.GetComponent<Renderer>(); result[i].sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    result[i].shadowCastingMode = ShadowCastingMode.Off;
                    result[i].enabled = false;
                }
            }
            finally
            {
                camera.targetTexture = null; UnityEngine.Object.DestroyImmediate(camera.gameObject);
                target.Release(); UnityEngine.Object.DestroyImmediate(target);
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient;
                near.enabled = true; far.enabled = true;
            }
            foreach (Renderer r in result) r.enabled = true;
            return result;
        }
    }
}
