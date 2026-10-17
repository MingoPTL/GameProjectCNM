using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    // Bake each sampled pose before rendering; GPU skinning can otherwise show the
    // preceding frame when an editor tool changes several poses in one invocation.
    public static class BossPoseCapture
    {
        [MenuItem("Forest Survival/Wendigo/Capture Slam Poses (Practice Play Mode)")]
        public static void Run()
        {
            var round=ForestRound.Active;
            var arena=round!=null?round.GetComponent<BossPracticeArena>():null;
            if(!Application.isPlaying || arena==null || arena.Boss==null)throw new Exception("Enter BossNaiPractice Play Mode first.");
            round.Menu.Resume();round.player.SetInventory(false);
            round.enabled=false;round.Menu.enabled=false;round.player.enabled=false;arena.enabled=false;arena.Boss.enabled=false;Time.timeScale=0;
            arena.StageAttack(true);arena.Boss.enabled=false;
            foreach(var effect in UnityEngine.Object.FindObjectsByType<BossSmashImpact>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(effect.gameObject);
            foreach(var crack in UnityEngine.Object.FindObjectsByType<BossGroundCrack>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(crack.gameObject);
            var boss=arena.Boss;var rig=boss.GetComponentInChildren<CreatureRig>();var origin=boss.transform.position;
            var camera=round.player.view;Directory.CreateDirectory("Logs/Wendigo/TwinSmash");
            ForestEnemy.State[] states={ForestEnemy.State.DashWarning,ForestEnemy.State.Dash,ForestEnemy.State.Dash,ForestEnemy.State.GroundSmash};
            float[] phases={.75f,.50f,.84f,CreatureRig.SmashContactPhase};
            string[] names={"windup","apex","descent","landing"};
            for(int i=0;i<states.Length;i++)
            {
                float lift=states[i]==ForestEnemy.State.Dash?4*round.NightDirector.Config.leapHeight*phases[i]*(1-phases[i]):0;
                boss.transform.position=origin+Vector3.up*lift;
                rig.SmashGroundTarget=origin+boss.transform.rotation*new Vector3(0,0,1.2f)*boss.BossScale;
                rig.SmashGroundTarget=new Vector3(rig.SmashGroundTarget.x,round.Landscape.Height(rig.SmashGroundTarget.x,rig.SmashGroundTarget.z)+.025f,rig.SmashGroundTarget.z);
                rig.Sample(0,states[i],phases[i],0,0);
                foreach(var aura in rig.GetComponentsInChildren<BossFistAura>())
                {
                    float power=i==0?.75f:i<3?1:0;aura.SetPower(power,i>0 && i<3?2.5f:1);
                    if(power>0){aura.wisps.Simulate(.4f,true,true);aura.sparks.Simulate(.4f,true,true);}
                }
                foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var block=new MaterialPropertyBlock();skin.GetPropertyBlock(block);
                    block.SetFloat("_LavaPower",1);block.SetVector("_HeadPosition",rig.bones[3].position);skin.SetPropertyBlock(block);
                }
                camera.transform.position=boss.transform.TransformPoint(new Vector3(-7.4f,3.5f,8.0f));
                camera.transform.LookAt(boss.transform.position+Vector3.up*2.35f);camera.fieldOfView=43;
                Capture(rig,camera,"Logs/Wendigo/TwinSmash/"+names[i]+".png");
            }
            boss.transform.position=origin;round.player.SetInventory(true);
            Debug.Log("BOSS_POSES_CAPTURED: stop/play after inspection.");
        }
        public static void Capture(CreatureRig rig,Camera camera,string path)
        {
            var renderers=rig.GetComponentsInChildren<SkinnedMeshRenderer>();
            var objects=new List<GameObject>();var meshes=new List<Mesh>();var enabled=new List<bool>();
            var target=new RenderTexture(1280,900,24);var previous=camera.targetTexture;var active=RenderTexture.active;
            var pixels=new Texture2D(1280,900,TextureFormat.RGB24,false);
            try
            {
                foreach(var skin in renderers)
                {
                    enabled.Add(skin.enabled);skin.enabled=false;
                    if(objects.Count>0)continue; // One LOD only, no double surface.
                    var mesh=new Mesh();skin.BakeMesh(mesh,true);meshes.Add(mesh);
                    var go=new GameObject("Baked pose capture");go.transform.SetParent(skin.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=skin.sharedMaterials;
                    var block=new MaterialPropertyBlock();skin.GetPropertyBlock(block);renderer.SetPropertyBlock(block);
                    objects.Add(go);
                }
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1280,900),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=previous;RenderTexture.active=active;
                for(int i=0;i<renderers.Length;i++)renderers[i].enabled=enabled[i];
                foreach(var go in objects)UnityEngine.Object.DestroyImmediate(go);
                foreach(var mesh in meshes)UnityEngine.Object.DestroyImmediate(mesh);
                UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
