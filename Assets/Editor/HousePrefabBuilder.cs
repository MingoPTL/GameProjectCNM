using UnityEditor;
using UnityEngine;
using System.IO;

namespace ForestSurvival
{
    public static class HousePrefabBuilder
    {
        const string MeshFolder = "Assets/Art/House/Mesh";
        const string TextureFolder = "Assets/Art/House/Textures";
        const string MaterialFolder = "Assets/Art/House/Materials";
        const string PrefabPath = "Assets/Resources/House/ConcreteHouse.prefab";

        [MenuItem("Forest Survival/Build House Prefab")]
        public static void Build()
        {
            // Ensure output directories exist.
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            // Load LOD0 FBX.
            GameObject lod0 = AssetDatabase.LoadAssetAtPath<GameObject>(MeshFolder + "/LOD0_concrete_house_004.fbx");
            if (lod0 == null)
            {
                Debug.LogError("HousePrefabBuilder: LOD0 FBX not found at " + MeshFolder);
                return;
            }

            // Configure importer for LOD0.
            ConfigureImporter(MeshFolder + "/LOD0_concrete_house_004.fbx");

            // Build materials.
            Material concreteMat = BuildMaterial("House_Concrete",
                LoadTex("concrete/concrete_bc.jpg"),
                LoadTex("concrete/concrete_n.jpg"),
                LoadTex("concrete/concrete_roughness.jpg"));

            Material roofMat = BuildMaterial("House_Roof",
                LoadTex("roof/roof_bc.png"),
                LoadTex("roof/roof_n.png"),
                LoadTex("roof/roof_roughness.png"));

            Material woodMat = BuildMaterial("House_Wood",
                LoadTex("tiled_redwood/T_tiled_redwood_bc.png"),
                LoadTex("tiled_redwood/T_tiled_redwood_n.png"),
                LoadTex("tiled_redwood/T_tiled_redwood_r.png"));

            // Instantiate and assign materials.
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(lod0);
            instance.name = "ConcreteHouse";

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                string objName = renderer.gameObject.name.ToLowerInvariant();
                for (int i = 0; i < materials.Length; i++)
                {
                    if (objName == "circle.043" || objName == "circle.044")
                        materials[i] = roofMat;
                    else if (objName.StartsWith("cube"))
                        materials[i] = concreteMat;
                    else
                        materials[i] = woodMat;
                }
                renderer.sharedMaterials = materials;
            }

            // Add mesh colliders for walls/floors.
            foreach (MeshFilter mf in instance.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.convex = false;
                }
            }

            // Save prefab.
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);
            AssetDatabase.SaveAssets();
            Debug.Log("House prefab saved to " + PrefabPath);
        }

        static void ConfigureImporter(string path)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;
            importer.globalScale = 1;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();
        }

        static Texture2D LoadTex(string relativePath)
        {
            string full = TextureFolder + "/" + relativePath;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(full);
            if (tex == null)
                Debug.LogWarning("HousePrefabBuilder: texture not found: " + full);
            return tex;
        }

        static Material BuildMaterial(string name, Texture2D albedo, Texture2D normal, Texture2D roughness)
        {
            string matPath = MaterialFolder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null) return existing;

            Material mat = new Material(Shader.Find("Standard"));
            mat.name = name;
            if (albedo != null) mat.mainTexture = albedo;
            if (normal != null)
            {
                // Ensure texture is imported as Normal map.
                string normalPath = AssetDatabase.GetAssetPath(normal);
                TextureImporter ti = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                    normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                }
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (roughness != null)
            {
                // Standard shader uses Metallic/Smoothness; invert roughness for smoothness.
                mat.SetTexture("_MetallicGlossMap", roughness);
                mat.SetFloat("_Glossiness", 0.35f);
                mat.SetFloat("_Metallic", 0f);
            }
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }
    }
}
