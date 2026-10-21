using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class ToxicBallValidation
    {
        static int checks;
        static void Check(bool condition,string message){if(!condition)throw new Exception("TOXIC_FAIL: "+message);checks++;}
        [MenuItem("Forest Survival/Toxic Ball/Validate Projectile and Pool (Play Mode)")]
        public static void Run()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play ToxicBallLab first.");
            checks=0;float scale=Time.timeScale;Time.timeScale=1;
            var root=new GameObject("Toxic validation fixtures");root.transform.position=new Vector3(50,0,0);var origin=root.transform.position;
            var spawned=new List<GameObject>();
            try
            {
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(root.transform,false);floor.transform.localPosition=new Vector3(0,-.2f,0);floor.transform.localScale=new Vector3(12,.4f,16);
                var dummy=new GameObject("Compound target");dummy.transform.SetParent(root.transform,false);dummy.transform.localPosition=new Vector3(0,1,3);
                var collider=dummy.AddComponent<CapsuleCollider>();collider.height=2;collider.radius=.35f;dummy.AddComponent<AcidSusceptible>();var target=dummy.AddComponent<ToxicLabTarget>();target.enabled=false;
                var child=new GameObject("Second collider");child.transform.SetParent(dummy.transform,false);child.AddComponent<SphereCollider>().radius=.3f;
                var owner=new GameObject("Caster");owner.transform.SetParent(root.transform,false);owner.transform.localPosition=new Vector3(0,1,-3);owner.AddComponent<SphereCollider>().radius=.5f;
                Physics.SyncTransforms();
                var prefab=Resources.Load<ToxicBallController>("ToxicBall/ToxicBall");Check(prefab!=null&&prefab.poolPrefab!=null&&prefab.impactPrefab!=null,"prefab references");
                var ball=UnityEngine.Object.Instantiate(prefab,owner.transform.position,Quaternion.identity);spawned.Add(ball.gameObject);ball.enabled=false;ball.speed=300;ball.Initialize(owner.transform,Vector3.forward);ball.Tick(.1f);
                Check(ball.Spent,"fast projectile hits thin target");Check(Mathf.Abs(target.health-82)<.001f,"one direct hit ignoring owner");Check(ball.SpawnedPool!=null,"ground pool below target");
                var pool=ball.SpawnedPool;spawned.Add(pool.gameObject);pool.enabled=false;
                Check(Mathf.Abs(pool.transform.position.y-.025f)<.01f,"pool on ground");Check(pool.surface.sharedMesh.triangles.Length>0,"conformed visible pool mesh");
                typeof(ToxicBallController).GetMethod("OnTriggerEnter",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(ball,new object[]{collider});Check(target.damageEvents==1,"duplicate callback ignored");
                pool.Tick(.49f);Check(target.damageEvents==1,"no DoT before interval");pool.Tick(.01f);
                Check(Mathf.Abs(target.health-78)<.001f&&target.damageEvents==2,"one DoT tick for compound target");
                target.transform.position=origin+new Vector3(5,1,3);Physics.SyncTransforms();pool.Tick(.5f);Check(target.health==78,"leaving pool stops damage");
                target.transform.position=origin+new Vector3(0,3,3);Physics.SyncTransforms();pool.Tick(.5f);Check(target.health==78,"airborne target not hurt");
                Time.timeScale=0;float age=pool.Age;pool.Tick(1);Check(pool.Age==age,"pool pause freezes clock");Time.timeScale=1;
                pool.Tick(100);Check(pool.Expired&&pool.TickCount==12,"lifetime clamped and final tick counted");
                target.ResetHealth();target.transform.position=origin+new Vector3(0,1,3);var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform,false);wall.transform.localPosition=new Vector3(0,1,0);wall.transform.localScale=new Vector3(3,2,.04f);Physics.SyncTransforms();
                var wallBall=UnityEngine.Object.Instantiate(prefab,origin+new Vector3(0,1,-2),Quaternion.identity);spawned.Add(wallBall.gameObject);wallBall.enabled=false;wallBall.speed=400;wallBall.Initialize(null,Vector3.forward);wallBall.Tick(.1f);
                Check(wallBall.Spent&&target.health==100,"thin wall stops fast projectile");Check(wallBall.SpawnedPool!=null,"wall impact projects pool onto floor");spawned.Add(wallBall.SpawnedPool.gameObject);wallBall.SpawnedPool.enabled=false;
                target.transform.position=origin+new Vector3(0,1,.55f);Physics.SyncTransforms();wallBall.SpawnedPool.Tick(.5f);Check(target.health==100,"DoT blocked by wall");
                var highWall=GameObject.CreatePrimitive(PrimitiveType.Cube);highWall.transform.SetParent(root.transform,false);highWall.transform.localPosition=new Vector3(16,30,0);highWall.transform.localScale=new Vector3(3,2,.04f);Physics.SyncTransforms();
                var high=UnityEngine.Object.Instantiate(prefab,origin+new Vector3(16,30,-2),Quaternion.identity);spawned.Add(high.gameObject);high.enabled=false;high.speed=100;high.Initialize(null,Vector3.forward);high.Tick(.1f);Check(high.Spent&&high.SpawnedPool==null,"no floating pool when ground absent");
                var expiry=UnityEngine.Object.Instantiate(prefab,origin+new Vector3(16,10,0),Quaternion.identity);spawned.Add(expiry.gameObject);expiry.enabled=false;expiry.speed=10;expiry.airDrag=0;expiry.maxLifetime=.1f;expiry.Initialize(null,Vector3.forward);expiry.Tick(1);
                Check(expiry.Spent&&expiry.SpawnedPool==null&&Mathf.Abs(expiry.transform.position.z-1)<.001f,"expiry has no explosion/pool or extra travel");
                var preview=UnityEngine.Object.Instantiate(prefab,owner.transform.position,Quaternion.identity);spawned.Add(preview.gameObject);preview.enabled=false;preview.SetPreview(true);preview.Tick(10);Check(!preview.Spent&&preview.Age==0,"showcase does not collide or expire");
                var charged=UnityEngine.Object.Instantiate(prefab,origin+new Vector3(20,10,0),Quaternion.identity);spawned.Add(charged.gameObject);charged.enabled=false;charged.BeginCharge(owner.transform);Vector3 chargePoint=charged.transform.position;
                charged.Tick(1);Check(charged.IsCharging&&charged.ChargeProgress>.49f&&charged.ChargeProgress<.51f&&!charged.GetComponent<Collider>().enabled,"charge clock and collision disabled");
                var liquid=charged.liquidVisual;Check(liquid!=null&&liquid.water.GetComponent<Renderer>().sharedMaterial.shader.name=="Bloodwood/Toxic/Transparent Acid","separate transparent water surface");
                var restBounds=liquid.water.sharedMesh.bounds;Check(Mathf.Abs(restBounds.size.z-restBounds.size.x)<.01f&&liquid.Stretch==0,"charge remains spherical");
                Time.timeScale=0;charged.Tick(1);Check(charged.ChargeProgress<.51f,"charge pauses");Time.timeScale=1;
                charged.Tick(10);Check(charged.IsCharging&&charged.Age==0&&charged.transform.position==chargePoint&&!charged.Spent,"hold charge does not move expire or auto-release");
                double restVolume=Volume(liquid.water.sharedMesh);charged.speed=10;charged.hitMask=0;charged.Release(Vector3.forward);
                Check(liquid.Stretch==0&&charged.GetComponent<Collider>().enabled&&!charged.IsCharging,"release starts from a sphere with collision enabled");
                for(int i=0;i<50;i++)charged.Tick(.02f);
                Check(charged.Velocity.magnitude<10&&charged.Velocity.magnitude>8,"air drag reduces speed");
                float expected=Mathf.Log(1+charged.airDrag*10)/charged.airDrag;
                Check(Mathf.Abs(charged.transform.position.z-expected)<.003f,"drag displacement matches analytic integration");
                Check(liquid.Stretch>.6f&&liquid.water.sharedMesh.bounds.size.z>liquid.water.sharedMesh.bounds.size.x*1.7f,"flight stretches after acceleration");
                Check(Math.Abs(Volume(liquid.water.sharedMesh)/restVolume-1)<.03,"deformation preserves volume within three percent");
                for(int i=0;i<100;i++)liquid.Simulate(.02f,Vector3.zero,false,1);Check(liquid.Stretch<.001f,"surface tension restores sphere when motion stops");
                var coarse=UnityEngine.Object.Instantiate(prefab,origin+new Vector3(24,10,0),Quaternion.identity);spawned.Add(coarse.gameObject);coarse.enabled=false;coarse.speed=10;coarse.hitMask=0;coarse.Release(Vector3.forward);for(int i=0;i<10;i++)coarse.Tick(.1f);
                Check(Mathf.Abs(coarse.transform.position.z-charged.transform.position.z)<.003f&&Vector3.Distance(coarse.Velocity,charged.Velocity)<.003f,"same flight at ten and fifty simulation ticks per second");
                Debug.Log("TOXIC_VALIDATION_PASS checks="+checks+" direct=18 dot=4/0.5s duration=6s");
            }
            finally
            {
                Time.timeScale=scale;
                foreach(var go in spawned)if(go!=null)UnityEngine.Object.DestroyImmediate(go);
                foreach(var e in UnityEngine.Object.FindObjectsByType<ToxicEffectLifetime>(FindObjectsSortMode.None))if(e.transform.position.x>40)UnityEngine.Object.DestroyImmediate(e.gameObject);
                foreach(var p in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))if(p.transform.parent==null&&p.transform.position.x>40)UnityEngine.Object.DestroyImmediate(p.gameObject);
                foreach(var w in UnityEngine.Object.FindObjectsByType<ToxicSmokeWisps>(FindObjectsSortMode.None))if(w.transform.parent==null&&w.transform.position.x>40)UnityEngine.Object.DestroyImmediate(w.gameObject);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        static double Volume(Mesh mesh)
        {
            var v=mesh.vertices;var t=mesh.triangles;double sum=0;
            for(int i=0;i<t.Length;i+=3)sum+=Vector3.Dot(v[t[i]],Vector3.Cross(v[t[i+1]],v[t[i+2]]))/6.0;
            return Math.Abs(sum);
        }
        [MenuItem("Forest Survival/Toxic Ball/Capture Lab")]
        public static void Capture()
        {
            var lab=UnityEngine.Object.FindFirstObjectByType<ToxicBallLab>();if(lab==null)throw new InvalidOperationException("Open ToxicBallLab first.");
            Directory.CreateDirectory("Logs/ToxicBall");CaptureCamera(lab.view,"Logs/ToxicBall/mode-"+lab.mode+".png");
        }
        public static void CaptureCamera(Camera cam,string path)
        {
            var rt=new RenderTexture(1280,900,24,RenderTextureFormat.ARGBHalf);var old=cam.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);
            try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
            finally{cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
        }
    }
}
