using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class EquipmentSetup
    {
        const string Art = "Assets/Art/Equipment";
        public static void BuildAndValidate() { Build(); EquipmentValidation.Run(); }
        [MenuItem("Forest Survival/Rebuild Equipment")]
        public static void Build()
        {
            Directory.CreateDirectory(Art + "/Materials");
            Directory.CreateDirectory("Assets/Resources/Equipment");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string name in new[] { "Pistol", "Flashlight" })
            {
                string path = Art + "/" + name + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
                importer.addCollider = false; importer.globalScale = 1; importer.useFileScale = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
                GameObject root = new GameObject(name);
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                model.transform.SetParent(root.transform, false);
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Material(name, m.name, m.color)).ToArray();
                    // Equipment should not shadow its own lens or obscure a first-person view with arm shadows.
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var tip = new GameObject(name == "Pistol" ? "Muzzle" : "Lens").transform;
                tip.SetParent(root.transform, false);
                tip.localPosition = name == "Pistol" ? new Vector3(0, .04f, .258f) : new Vector3(0, -.037f, .066f);
                foreach (Transform t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Equipment/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            BuildArms();
            AssetDatabase.SaveAssets();
            Debug.Log("EQUIPMENT_IMPORT_PASS");
        }

        static Material Material(string equipment, string name, Color color)
        {
            string path = Art + "/Materials/" + equipment + "_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.color = equipment == "Pistol" ? color : Color.white;
            m.SetFloat("_Glossiness", equipment == "Pistol" ? .32f : .25f);
            m.SetFloat("_Metallic", name.Contains("Metal") ? .7f : 0);
            if (equipment == "Flashlight")
            {
                m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/Flashlight_albedo.jpg");
                string normalPath = Art + "/Textures/Flashlight_normal.png";
                var ti = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath)); m.EnableKeyword("_NORMALMAP");
                if (name.Contains("glass")) { m.color = new Color(.7f, .8f, .75f); m.SetFloat("_Glossiness", .8f); }
            }
            EditorUtility.SetDirty(m); return m;
        }

        static void BuildArms()
        {
            var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Characters/Survivor.prefab"));
            root.name = "First person arms";
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!renderer.name.Contains("Outfit")) { UnityEngine.Object.DestroyImmediate(renderer.gameObject); continue; }
                Mesh source = renderer.sharedMesh;
                Mesh arms = UnityEngine.Object.Instantiate(source); arms.name = "Survivor arms";
                BoneWeight[] weights = source.boneWeights;
                bool[] armBones = renderer.bones.Select(b => b.name.Contains("Arm.") || b.name.StartsWith("Hand.")).ToArray();
                bool[] keep = weights.Select(w => (armBones[w.boneIndex0] ? w.weight0 : 0) + (armBones[w.boneIndex1] ? w.weight1 : 0) +
                    (armBones[w.boneIndex2] ? w.weight2 : 0) + (armBones[w.boneIndex3] ? w.weight3 : 0) > .5f).ToArray();
                int triangleCount = 0;
                for (int s = 0; s < source.subMeshCount; s++)
                {
                    var indices = source.GetTriangles(s); var selected = new List<int>();
                    for (int i = 0; i < indices.Length; i += 3)
                        if (keep[indices[i]] && keep[indices[i+1]] && keep[indices[i+2]]) { selected.Add(indices[i]); selected.Add(indices[i+1]); selected.Add(indices[i+2]); }
                    arms.SetTriangles(selected, s); triangleCount += selected.Count / 3;
                }
                if (triangleCount < 100) throw new InvalidOperationException("Arms extraction failed: " + renderer.name);
                Mesh compact = Compact(arms); UnityEngine.Object.DestroyImmediate(arms); arms = compact;
                string meshPath = Art + "/SurvivorArms.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existing == null) AssetDatabase.CreateAsset(arms, meshPath);
                else { EditorUtility.CopySerialized(arms, existing); UnityEngine.Object.DestroyImmediate(arms); arms = existing; }
                renderer.sharedMesh = arms; renderer.enabled = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Debug.Log("ARMS_EXTRACT_PASS triangles=" + triangleCount);
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Arm.") || t.name.Contains("Hand.")) Debug.Log("RIG " + t.name + " " + t.position.ToString("F3"));
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Equipment/FirstPersonArms.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        static Mesh Compact(Mesh source)
        {
            int[] used = source.triangles.Distinct().OrderBy(i => i).ToArray();
            var mapping = used.Select((old, index) => new { old, index }).ToDictionary(p => p.old, p => p.index);
            Vector3[] vertices = source.vertices, normals = source.normals;
            Vector4[] tangents = source.tangents; Vector2[] uv = source.uv; BoneWeight[] weights = source.boneWeights;
            var result = new Mesh { name = "Survivor arms", vertices = used.Select(i => vertices[i]).ToArray(),
                normals = used.Select(i => normals[i]).ToArray(), uv = used.Select(i => uv[i]).ToArray(),
                boneWeights = used.Select(i => weights[i]).ToArray(), bindposes = source.bindposes, subMeshCount = source.subMeshCount };
            if (tangents.Length == vertices.Length) result.tangents = used.Select(i => tangents[i]).ToArray();
            for (int s = 0; s < source.subMeshCount; s++) result.SetTriangles(source.GetTriangles(s).Select(i => mapping[i]).ToArray(), s);
            var delta = new Vector3[vertices.Length]; var dn = new Vector3[vertices.Length]; var dt = new Vector3[vertices.Length];
            for (int b = 0; b < source.blendShapeCount; b++)
                for (int f = 0; f < source.GetBlendShapeFrameCount(b); f++)
                {
                    source.GetBlendShapeFrameVertices(b, f, delta, dn, dt);
                    result.AddBlendShapeFrame(source.GetBlendShapeName(b), source.GetBlendShapeFrameWeight(b, f),
                        used.Select(i => delta[i]).ToArray(), used.Select(i => dn[i]).ToArray(), used.Select(i => dt[i]).ToArray());
                }
            result.RecalculateBounds(); return result;
        }
    }
}
