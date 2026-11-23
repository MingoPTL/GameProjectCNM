using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class LabSpecimenBuilder
    {
        const string Folder = "Assets/Resources/BiologicalLab/Specimens";

        [MenuItem("Forest Survival/B-17/Rebuild specimen exhibits")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Resources/BiologicalLab", "Specimens");
            Extract("AntlerCrown", "Creatures/BossNai", "Head", "Jaw", "Neck", "LeftAntler", "RightAntler", "LeftSkullPendant", "RightSkullPendant");
            Extract("SpiderLimb", "SpiderBoss/BossNhen", "FrontR_Femur", "FrontR_Tibia", "FrontR_Tip");
            Extract("WolfHead", "Creatures/Soi", "Head", "Jaw", "Neck");
            AssetDatabase.SaveAssets();
        }

        static void Extract(string id, string source, params string[] boneNames)
        {
            var skin = Resources.Load<GameObject>(source).GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r => r.name == "Skin LOD1");
            var mesh = skin.sharedMesh;
            var selected = skin.bones.Select(b => boneNames.Contains(b.name)).ToArray();
            var sourcePositions = mesh.vertices;
            var sourceNormals = mesh.normals;
            var sourceUvs = mesh.uv;
            var sourceTangents = mesh.tangents;
            var weights = mesh.boneWeights;
            var keep = weights.Select(w =>
                (selected[w.boneIndex0] ? w.weight0 : 0) + (selected[w.boneIndex1] ? w.weight1 : 0) +
                (selected[w.boneIndex2] ? w.weight2 : 0) + (selected[w.boneIndex3] ? w.weight3 : 0) >= .5f).ToArray();
            var remap = new Dictionary<int,int>();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var tangents = new List<Vector4>();
            var indices = new List<int>();
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!keep[triangles[i]] || !keep[triangles[i+1]] || !keep[triangles[i+2]]) continue;
                for (int j=0; j<3; j++)
                {
                    int original = triangles[i+j];
                    if (!remap.TryGetValue(original, out int index))
                    {
                        remap[original] = index = vertices.Count;
                        vertices.Add(sourcePositions[original]); normals.Add(sourceNormals[original]); uv.Add(sourceUvs[original]);
                        if (sourceTangents.Length > 0) tangents.Add(sourceTangents[original]);
                    }
                    indices.Add(index);
                }
            }
            if (vertices.Count == 0) throw new InvalidOperationException("Empty exhibit: " + id);
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var v in vertices) bounds.Encapsulate(v);
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            for (int i=0; i<vertices.Count; i++) vertices[i]=(vertices[i]-bounds.center)/size;
            var result = new Mesh {name=id};
            result.SetVertices(vertices); result.SetNormals(normals); result.SetUVs(0,uv);
            result.SetTriangles(indices,0);
            if(tangents.Count>0) result.SetTangents(tangents); else result.RecalculateTangents();
            string path = Folder + "/" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){EditorUtility.CopySerialized(result,existing);UnityEngine.Object.DestroyImmediate(result);result=existing;}
            else AssetDatabase.CreateAsset(result,path);
            var display = new GameObject(id);
            try
            {
                display.AddComponent<MeshFilter>().sharedMesh=result;
                display.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
                PrefabUtility.SaveAsPrefabAsset(display,Folder+"/"+id+".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(display); }
            Debug.Log("B17 specimen " + id + ": " + indices.Count/3 + " triangles");
        }
    }
}
