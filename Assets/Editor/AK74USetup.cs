using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class AK74USetup
    {
        const string Art = "Assets/Art/AK74U";
        public static void BuildAndValidate() { Build(); AK74UValidation.Run(); }
        [MenuItem("Forest Survival/Rebuild AK74U")]
        public static void Build()
        {
            Directory.CreateDirectory(Art + "/Materials");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in AssetDatabase.FindAssets("t:Texture", new[] { Art }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.maxTextureSize = 2048;
                importer.textureType = path.Contains("Normal") || path.Contains("NRM") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = path.Contains("Diffuse") || path.Contains("Color");
                importer.SaveAndReimport();
            }
            foreach (string name in new[] { "AK74UWorld", "AK74UView" })
            {
                string path = Art + "/" + name + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importCameras = false; importer.importLights = false; importer.addCollider = false;
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.importAnimation = name == "AK74UView";
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
                var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var root = model;
                if (name == "AK74UWorld")
                {
                    root = new GameObject(name);
                    model.transform.SetParent(root.transform, false);
                }
                root.name = name;
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => MakeMaterial(m.name)).ToArray();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                if (name == "AK74UWorld")
                {
                    Transform tip = new GameObject("Muzzle").transform; tip.SetParent(root.transform, false);
                    tip.localPosition = new Vector3(.004f, .077f, .479f);
                }
                else
                {
                    foreach (var anim in root.GetComponentsInChildren<Animation>()) UnityEngine.Object.DestroyImmediate(anim);
                    var view = root.AddComponent<AK74UView>();
                    var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
                    Debug.Log("AK_CLIPS " + string.Join(", ", clips.Select(c => c.name + ":" + c.length)));
                    view.idle = clips.First(c => c.name.EndsWith("IDLE"));
                    view.shoot = clips.First(c => c.name.EndsWith("SHOOT"));
                    view.reload = clips.First(c => c.name.EndsWith("RELOAD1"));
                    view.ResetPose();
                    Transform bone = root.GetComponentsInChildren<Transform>().First(t => t.name == "Bone");
                    Transform wrist = root.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("RightHand"));
                    var tip = new GameObject("Muzzle").transform; tip.SetParent(bone, false);
                    tip.position = wrist.position + root.transform.TransformVector(new Vector3(.004f, .077f, .479f));
                    view.muzzle = tip;
                    Debug.Log("AK_VIEW wrist=" + wrist.position + " bone=" + bone.position + " muzzle=" + tip.position);
                    root.transform.localPosition = Vector3.zero;
                }
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Equipment/" + name + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets(); Debug.Log("AK74U_BUILD_PASS");
        }

        static Material MakeMaterial(string source)
        {
            string name = source.Replace(" (Instance)", "");
            string path = Art + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            string prefix = name.Contains("Magazine") ? "Magazine" : name.Contains("Krinkov") ? "Krinkov" : name.Contains("body1") ? "Ch08_1002" : "Ch08_1001";
            bool skin = prefix.StartsWith("Ch08");
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + prefix + (skin ? "_Diffuse.png" : "_Color.png"));
            string normal = prefix == "Krinkov" ? "Krinkov_NRM_Fix.jpg" : prefix + (skin ? "_Normal.png" : "_NRM.png");
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/" + normal));
            material.EnableKeyword("_NORMALMAP"); material.SetFloat("_Metallic", skin ? 0 : .65f); material.SetFloat("_Glossiness", .3f);
            material.color = Color.white; EditorUtility.SetDirty(material); return material;
        }
    }
}
