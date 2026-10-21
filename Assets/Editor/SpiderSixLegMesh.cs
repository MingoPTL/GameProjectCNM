using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival.Editor
{
    // Rebuild from the untouched four main legs and replace the incomplete rear pair.
    // Duplicated triangles retain source UVs and skin weights, remapped to rear joints.
    public static class SpiderSixLegMesh
    {
        static Quaternion Turn(int side)=>Quaternion.Euler(0,side==0?-25:25,0);
        static Vector3 Place(Vector3 p,int side)=>Turn(side)*p+Vector3.back*.65f;
        public static void PrepareJoints(Vector3[] joints)
        {
            for(int side=0;side<2;side++)for(int k=0;k<4;k++)joints[28+side*4+k]=Place(joints[20+side*4+k],side);
        }
        static float Weight(BoneWeight w,int start,int end)
        {
            return (w.boneIndex0>=start&&w.boneIndex0<end?w.weight0:0)+(w.boneIndex1>=start&&w.boneIndex1<end?w.weight1:0)+
                (w.boneIndex2>=start&&w.boneIndex2<end?w.weight2:0)+(w.boneIndex3>=start&&w.boneIndex3<end?w.weight3:0);
        }
        static int Map(int bone,int side)=>bone>=20+side*4&&bone<24+side*4?bone+8:bone<12?bone:1;
        static BoneWeight Remap(BoneWeight w,int side)
        {w.boneIndex0=Map(w.boneIndex0,side);w.boneIndex1=Map(w.boneIndex1,side);w.boneIndex2=Map(w.boneIndex2,side);w.boneIndex3=Map(w.boneIndex3,side);return w;}
        public static Mesh Build(Mesh source)
        {
            var p=source.vertices;var n=source.normals;var uv=source.uv;var w=source.boneWeights;var tri=source.triangles;
            var positions=new List<Vector3>();var normals=new List<Vector3>();var texcoords=new List<Vector2>();var weights=new List<BoneWeight>();var indices=new List<int>();
            for(int pass=-1;pass<2;pass++)
            {
                var map=new Dictionary<int,int>();
                for(int t=0;t<tri.Length;t+=3)
                {
                    float score=0;for(int k=0;k<3;k++)score+=pass<0?Weight(w[tri[t+k]],28,36):Weight(w[tri[t+k]],20+pass*4,24+pass*4);
                    if(pass<0?score>.6f:score<1.1f)continue;
                    for(int k=0;k<3;k++)
                    {
                        int old=tri[t+k];
                        if(!map.TryGetValue(old,out int added))
                        {added=positions.Count;map.Add(old,added);positions.Add(pass<0?p[old]:Place(p[old],pass));normals.Add(pass<0?n[old]:Turn(pass)*n[old]);texcoords.Add(uv[old]);weights.Add(pass<0?w[old]:Remap(w[old],pass));}
                        indices.Add(added);
                    }
                }
            }
            var result=new Mesh{indexFormat=IndexFormat.UInt32};result.SetVertices(positions);result.SetNormals(normals);result.SetUVs(0,texcoords);result.boneWeights=weights.ToArray();result.SetTriangles(indices,0);result.RecalculateBounds();return result;
        }
    }
}
