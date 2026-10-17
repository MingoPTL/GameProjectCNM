using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class BossRigUpgrade
    {
        public const int BoneCount=58;
        static readonly string[] Names={"Chest","LeftClavicle","RightClavicle","Abdomen","LeftForearmTwist","RightForearmTwist",
            "LeftUpperArmTwist","RightUpperArmTwist","LeftThighTwist","RightThighTwist","LeftClawBase","LeftClawTip","RightClawBase","RightClawTip",
            "LeftToes","RightToes","LeftAntler","RightAntler","LeftSkullPendant","RightSkullPendant",
            "Lumbar","UpperChest","LeftScapula","RightScapula","LeftDeltoid","RightDeltoid","LeftElbowVolume","RightElbowVolume",
            "LeftWristRoll","RightWristRoll","LeftHipSocket","RightHipSocket","LeftKneeVolume","RightKneeVolume",
            "LeftCalf","RightCalf","LeftAnkle","RightAnkle","LeftWaist","RightWaist"};
        static readonly int[] Parents={1,18,18,0,7,10,6,9,12,15,8,28,11,30,14,17,3,3,3,3,21,18,19,20,6,9,6,9,7,10,0,0,12,15,13,16,13,16,0,0};
        static readonly Vector3[] Points={new Vector3(0,.54f,-.055f),new Vector3(.10f,.54f,-.055f),new Vector3(-.10f,.54f,-.055f),new Vector3(0,.405f,-.07f),
            new Vector3(.265f,.32f,.04f),new Vector3(-.265f,.32f,.04f),new Vector3(.205f,.475f,-.035f),new Vector3(-.205f,.475f,-.035f),
            new Vector3(.1f,.23f,0),new Vector3(-.1f,.23f,0),new Vector3(.28f,.225f,-.025f),new Vector3(.28f,.208f,-.03f),new Vector3(-.28f,.225f,-.025f),new Vector3(-.28f,.208f,-.03f),
            new Vector3(.095f,.035f,.04f),new Vector3(-.095f,.035f,.04f),new Vector3(.13f,.76f,0),new Vector3(-.13f,.76f,0),new Vector3(.21f,.69f,.10f),new Vector3(-.21f,.69f,.10f),
            new Vector3(0,.445f,-.06f),new Vector3(0,.575f,-.03f),new Vector3(.135f,.545f,-.06f),new Vector3(-.135f,.545f,-.06f),
            new Vector3(.18f,.52f,-.05f),new Vector3(-.18f,.52f,-.05f),new Vector3(.25f,.40f,-.015f),new Vector3(-.25f,.40f,-.015f),
            new Vector3(.278f,.26f,-.025f),new Vector3(-.278f,.26f,-.025f),new Vector3(.07f,.36f,-.08f),new Vector3(-.07f,.36f,-.08f),
            new Vector3(.12f,.175f,.08f),new Vector3(-.12f,.175f,.08f),new Vector3(.107f,.105f,.03f),new Vector3(-.107f,.105f,.03f),
            new Vector3(.095f,.045f,-.015f),new Vector3(-.095f,.045f,-.015f),new Vector3(.075f,.385f,-.08f),new Vector3(-.075f,.385f,-.08f)};
        public static void Extend(CreatureRig rig)
        {
            if(rig.bones.Length>=BoneCount)return;
            var bones=rig.bones.ToList();
            for(int i=bones.Count-18;i<Names.Length;i++)
            {
                var b=new GameObject(Names[i]).transform;b.SetParent(bones[Parents[i]],false);
                b.position=rig.transform.TransformPoint(Points[i]*rig.height);bones.Add(b);
            }
            bones[1].SetParent(bones[38],true);bones[2].SetParent(bones[39],true);
            bones[19].SetParent(bones[39],true);bones[20].SetParent(bones[39],true);
            bones[6].SetParent(bones[40],true);bones[9].SetParent(bones[41],true);
            bones[12].SetParent(bones[48],true);bones[15].SetParent(bones[49],true);
            // Match auxiliary pivots to the anatomical landmarks of this mesh.
            foreach(var pair in new[]{new[]{44,7},new[]{45,10},new[]{46,8},new[]{47,11},new[]{48,12},new[]{49,15},new[]{50,13},new[]{51,16},new[]{54,14},new[]{55,17}})
            {
                Vector3 joint=bones[pair[1]].position;
                bones[pair[0]].position=joint;bones[pair[1]].position=joint;
            }
            rig.bones=bones.ToArray();rig.CaptureRest();
        }
        static float S(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        public static BoneWeight Remap(BoneWeight source,Vector3 p)
        {
            var weights=new Dictionary<int,float>();
            int[] ids={source.boneIndex0,source.boneIndex1,source.boneIndex2,source.boneIndex3};float[] values={source.weight0,source.weight1,source.weight2,source.weight3};
            for(int i=0;i<4;i++)
            {
                int id=ids[i];float w=values[i];if(w<=0)continue;
                // Arms use only upper arm, forearm and hand. Retain the legacy
                // transform slots for compatibility, but no twist/volume skin weights.
                if(id>=6 && id<=11){Add(weights,id,w);continue;}
                // Adjacent axial joints only. Mixing distant spine pivots and then
                // dropping to the four strongest weights creates folds at the waist.
                if(id==0 || id==1)
                {
                    int[] axial={0,21,38,1,18,39};
                    float[] levels={.36f,.405f,.445f,.49f,.54f,.575f};
                    int segment=0;
                    while(segment<levels.Length-2 && p.y>levels[segment+1])segment++;
                    float blend=S(levels[segment],levels[segment+1],p.y);
                    Add(weights,axial[segment],w*(1-blend));Add(weights,axial[segment+1],w*blend);
                    continue;
                }
                // Continuous spatial falloffs: hard y-band switches produced visible
                // creases when the shoulders and knees were bent through large angles.
                var helpers=new Dictionary<int,float>();
                if(id==0)Add(helpers,p.x>=0?56:57,.28f*S(.34f,.40f,p.y));
                if(id==1)
                {
                    Add(helpers,21,.46f*Bell(p.y,.39f,.09f));
                    Add(helpers,38,.36f*Bell(p.y,.445f,.07f));
                    Add(helpers,18,.40f*Bell(p.y,.54f,.075f));
                    Add(helpers,39,.26f*Bell(p.y,.575f,.06f));
                }
                if(id==12 || id==15)
                {
                    bool left=id==12;
                    Add(helpers,left?48:49,.20f*Bell(p.y,.36f,.045f));
                    Add(helpers,left?26:27,.20f*Bell(p.y,.23f,.05f));
                    Add(helpers,left?50:51,.40f*Bell(p.y,.205f,.05f));
                }
                if(id==13 || id==16)
                {
                    bool left=id==13;
                    Add(helpers,left?50:51,.40f*Bell(p.y,.205f,.04f));
                    Add(helpers,left?52:53,.20f*Bell(p.y,.105f,.05f));
                    Add(helpers,left?54:55,.25f*Bell(p.y,.045f,.04f));
                }
                if(id==14 || id==17)Add(helpers,id==14?32:33,.85f*S(-.02f,.07f,p.z));
                if(id==2 || id==3)
                {
                    float antler=.95f*S(.74f,.80f,p.y);
                    Add(helpers,p.x>0?34:35,antler);
                    Add(helpers,p.x>0?36:37,.8f*S(.12f,.20f,Mathf.Abs(p.x))*S(.025f,.08f,p.z)*S(.52f,.60f,p.y)*(1-S(.68f,.73f,p.y))*(1-antler));
                }
                float sum=helpers.Sum(pair=>pair.Value),factor=sum>.95f?.95f/sum:1;
                Add(weights,id,w*(1-sum*factor));
                foreach(var pair in helpers)Add(weights,pair.Key,w*pair.Value*factor);
            }
            var sorted=weights.OrderByDescending(x=>x.Value).Take(4).ToArray();float total=sorted.Sum(x=>x.Value);
            int[] n=new int[4];float[] v=new float[4];for(int i=0;i<sorted.Length;i++){n[i]=sorted[i].Key;v[i]=sorted[i].Value/total;}
            return new BoneWeight{boneIndex0=n[0],boneIndex1=n[1],boneIndex2=n[2],boneIndex3=n[3],weight0=v[0],weight1=v[1],weight2=v[2],weight3=v[3]};
        }
        public static void AddFistShape(Mesh mesh,float height)
        {
            var source=mesh.vertices;var delta=new Vector3[source.Length];
            for(int i=0;i<source.Length;i++)
            {
                Vector3 p=source[i]/height;
                // Keep the wrist and proximal palm rigid; curl only the distal fingers.
                float curl=S(.245f,.275f,Mathf.Abs(p.x))*(1-S(.285f,.325f,p.y));
                Vector3 closed=new Vector3(Mathf.Sign(p.x)*.30f+(p.x-Mathf.Sign(p.x)*.30f)*.85f,
                    .292f+(p.y-.285f)*.20f,p.z*.6f+.006f);
                delta[i]=(closed-p)*height*curl;
            }
            mesh.AddBlendShapeFrame("ClenchFists",100,delta,null,null);
        }
        static float Bell(float value,float center,float width)
        {return 1-S(0,width,Mathf.Abs(value-center));}
        static void Add(Dictionary<int,float> weights,int index,float value)
        {
            if(!weights.ContainsKey(index))weights[index]=0;weights[index]+=value;
        }
        [MenuItem("Forest Survival/Wendigo/Upgrade Boss to 58 Bone Rig")]
        public static void Upgrade()
        {
            // Always derive weights from the source mesh; never remap already remapped weights.
            CreatureAssetBuilder.RebuildBoss();
        }
    }
}
