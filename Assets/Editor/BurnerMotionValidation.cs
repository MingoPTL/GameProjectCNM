using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class BurnerMotionValidation
    {
        const float Step = 1f / 12;
        static void Require(bool pass, string message) { if (!pass) throw new Exception(message); }
        public static void Capture()
        {
            BurnerPackValidation.Run();
            Scene scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Motion audit"); SceneManager.MoveGameObjectToScene(root, scene);
            var previous = ForestRound.Active; var ambient = RenderSettings.ambientLight; bool fog = RenderSettings.fog;
            var random = UnityEngine.Random.state;
            BurnerEquipment equipment = null;
            try
            {
                var contextObject = new GameObject("Context"); contextObject.transform.SetParent(root.transform); contextObject.SetActive(false);
                ForestRound.Active = contextObject.AddComponent<ForestRound>();
                var actor = new GameObject("Actor"); actor.transform.SetParent(root.transform); var player = actor.AddComponent<Survivor>();
                ForestRound.Active.player = player; player.hasGun = player.hasRifle = player.hasKnife = true;
                var cameraObject = new GameObject("Camera"); cameraObject.transform.SetParent(root.transform);
                var camera = cameraObject.AddComponent<Camera>(); player.view = camera; camera.enabled = false; camera.scene = scene;
                camera.fieldOfView = 70; camera.nearClipPlane = .025f; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.12f,.15f,.18f);
                var light = new GameObject("Light").AddComponent<Light>(); light.transform.SetParent(root.transform);
                light.type = LightType.Directional; light.intensity = 1; light.transform.rotation = Quaternion.Euler(35,-40,0);
                RenderSettings.ambientLight = new Color(.5f,.5f,.5f); RenderSettings.fog = false;
                equipment = new BurnerEquipment(player);
                player.Inventory.TryAdd(SupplyKind.Ammo, 96);
                UnityEngine.Random.InitState(1701);
                foreach (bool rifle in new[] { true, false })
                {
                    string key = rifle ? "AKM" : "Beretta";
                    player.SelectWeapon(rifle);
                    // Sample across many former idle wrap boundaries at gameplay frame rate.
                    Vector3 last = Vector3.zero;
                    for (int i = 0; i < 360; i++)
                    {
                        equipment.Tick(1f/60); equipment.Pose(0,true,false,0);
                        Vector3 now = equipment.MuzzlePosition;
                        if (i > 20) Require(Vector3.Distance(last,now)<.0001f,key+" idle has a discontinuity");
                        last = now;
                    }
                    for (int i=0;i<36;i++)
                    {
                        float aim = Mathf.Clamp01((i-6)/12f); camera.fieldOfView = Mathf.Lerp(70,58,aim);
                        equipment.Tick(Step); equipment.Pose(aim,true,false,0);
                        Save(camera,key+"_aim",i);
                    }
                    camera.fieldOfView=70;
                    for (int variant=0;variant<2;variant++)
                    {
                        for (int attempt=0;attempt<100;attempt++)
                        { player.SelectWeapon(rifle); player.BeginReload(); if(player.ReloadVariant==variant)break; }
                        Require(player.ReloadVariant==variant,"reload variant selection");
                        var data = BurnerModel.GetDefinition(key); var range = variant==0?data.reload1:data.reload2;
                        Require(Mathf.Abs(player.ReloadDuration-(range[1]-range[0])/30f)<.001f,"reload must use source speed");
                        int originalMagazine=player.Magazine; float elapsed=0; int frame=0;
                        while(player.Reloading)
                        {
                            Require(player.Magazine==originalMagazine,"ammunition granted before animation finishes");
                            equipment.Tick(Step); equipment.Pose(0,true,true,player.ReloadProgress);
                            Save(camera,key+"_reload"+(variant+1),frame++);
                            player.TickReload(Step); elapsed+=Step;
                        }
                        Require(elapsed>=player.ReloadDuration && elapsed<player.ReloadDuration+Step+.001f,"reload elapsed time");
                        Require(player.Magazine>originalMagazine,"reload did not grant ammunition");
                        for(int i=0;i<8;i++) { equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,key+"_reload"+(variant+1),frame++); }
                        // Empty this magazine for the next variant without firing or mutating the other gun.
                        player.LoadMagazine(-player.Magazine);
                    }
                }
                player.SelectKnife();
                Require(player.KnifeFlourishing && player.KnifeOpening,"equipping knife must play opening flourish");
                player.BeginKnifeAttack();Require(!player.KnifeAttacking,"draw flourish must finish before combat");
                CaptureKnife(player,equipment,camera,"Knife_open");
                Require(player.KnifeEquipped && !player.KnifeFlourishing,"draw ends in combat-ready state");
                var hit = typeof(Survivor).GetField("pendingKnifeHit",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                for(int variant=0;variant<2;variant++)
                {
                    hit.SetValue(player,false);
                    player.BeginKnifeAttack();
                    Require(player.KnifeAttacking && !player.KnifeFlourishing,"ready knife can attack");
                    Require(player.KnifeAttackVariant==variant,"authored attacks alternate");
                    Require(Mathf.Abs(player.KnifeDuration-(variant==0?34:26)/25f/2)<.001f,"knife attacks use double source speed");
                    int frame=0;Vector3 start=Vector3.zero;float displacement=0;
                    while(player.KnifeAttacking)
                    {
                        equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,"Knife_source_attack"+(variant+1),frame);
                        var model=camera.transform.Find("ButterflyKnifeView").GetComponent<BurnerModel>();
                        if(frame==0)start=model.RightHand.position;
                        displacement=Mathf.Max(displacement,Vector3.Distance(start,model.RightHand.position));
                        if(player.KnifeAttackProgress<player.KnifeHitProgress)Require(!(bool)hit.GetValue(player),"knife damage cannot precede strike");
                        player.TickActions(Step);frame++;
                    }
                    Require((bool)hit.GetValue(player),"authored strike must trigger damage");
                    Require(displacement>.12f,"attack must move the authored hand, not just rotate the view root");
                    for(int i=0;i<8;i++){equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,"Knife_source_attack"+(variant+1),frame++);player.TickActions(Step);}
                }
                player.SelectKnife();
                Require(player.KnifeStowing && player.KnifeEquipped && player.KnifeFlourishing,"second 3 keeps knife visible for stow animation");
                player.BeginKnifeAttack();Require(!player.KnifeAttacking,"cannot attack during stow");
                player.TickActions(.1f);float stowProgress=player.KnifeFlourishProgress;
                player.SelectKnife();Require(player.KnifeFlourishProgress==stowProgress,"repeated 3 must not restart stow");
                CaptureKnife(player,equipment,camera,"Knife_stow");
                Require(!player.KnifeEquipped && !player.GunEquipped && !player.KnifeStowing,"stow completes in unarmed state");
                player.SelectWeapon(true);Require(!player.KnifeFlourishing,"weapon switch must cancel flourish");
                player.health=50; player.Inventory.TryAdd(SupplyKind.Food,1);player.UseFood();
                for(int i=0;player.Healing;i++)
                { equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,"Syringe",i);player.TickActions(Step); }
                Debug.Log("BURNER_MOTION_PASS: continuous idle; source-speed reloads and delayed ammunition; ADS; knife draw/combat/stow/unarmed flow; syringe sequence. 12 FPS captures in Logs/BurnerMotion.");
            }
            finally
            {
                if(equipment!=null)equipment.Dispose();
                ForestRound.Active=previous;UnityEngine.Random.state=random;RenderSettings.ambientLight=ambient;RenderSettings.fog=fog;
                UnityEngine.Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        static void CaptureKnife(Survivor player,BurnerEquipment equipment,Camera camera,string name)
        {
            int frame=0;
            while(player.KnifeFlourishing)
            { equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,name,frame++);player.TickActions(Step); }
            for(int i=0;i<8;i++){equipment.Tick(Step);equipment.Pose(0,true,false,0);Save(camera,name,frame++);}
        }
        static void Save(Camera camera,string sequence,int frame)
        {
            var snapshots=new List<GameObject>();var activeSkins=new List<SkinnedMeshRenderer>();
            foreach(var skin in camera.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!skin.enabled)continue;
                var mesh=new Mesh();skin.BakeMesh(mesh);
                var snapshot=new GameObject("Snapshot");snapshot.transform.SetParent(skin.transform,false);
                snapshot.AddComponent<MeshFilter>().sharedMesh=mesh;snapshot.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                snapshots.Add(snapshot);activeSkins.Add(skin);skin.enabled=false;
            }
            var target=new RenderTexture(640,360,24);var old=RenderTexture.active;
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            var image=new Texture2D(640,360,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();
            string folder="Logs/BurnerMotion/"+sequence;Directory.CreateDirectory(folder);File.WriteAllBytes(folder+"/"+frame.ToString("D4")+".png",image.EncodeToPNG());
            RenderTexture.active=old;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
            foreach(var snapshot in snapshots){UnityEngine.Object.DestroyImmediate(snapshot.GetComponent<MeshFilter>().sharedMesh);UnityEngine.Object.DestroyImmediate(snapshot);}
            foreach(var skin in activeSkins)skin.enabled=true;
        }
    }
}
