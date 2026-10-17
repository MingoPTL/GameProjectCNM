using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public sealed class FireballDamageProbe : MonoBehaviour, IDamageable
    {
        public int hits; public float total;
        public void TakeDamage(float damage, Vector3 point) { hits++; total += damage; }
    }

    public static class FireballValidation
    {
        static readonly List<GameObject> objects = new List<GameObject>();
        static readonly Vector3 Origin = new Vector3(1000, 500, 1000);
        static int checks;
        static void Check(bool ok,string label) { if(!ok) throw new Exception("FIREBALL FAIL: "+label); checks++; }
        static GameObject Box(string name,float z,float thickness=.2f)
        {
            var go=new GameObject(name);objects.Add(go);go.layer=31;go.transform.position=Origin+Vector3.forward*z;
            go.AddComponent<BoxCollider>().size=new Vector3(2,2,thickness);return go;
        }
        static FireballController Ball(float speed=100)
        {
            var go=new GameObject("Fireball test");objects.Add(go);go.layer=31;go.transform.position=Origin;
            var ball=go.AddComponent<FireballController>();ball.speed=speed;ball.respectGamePause=false;ball.hitMask=1<<31;
            go.GetComponent<SphereCollider>().radius=.1f;ball.Initialize(null,Vector3.forward);return ball;
        }
        static void Clear() { foreach(var o in objects) if(o!=null) UnityEngine.Object.DestroyImmediate(o);objects.Clear();Physics.SyncTransforms(); }

        [MenuItem("Forest Survival/Fireball/Validate Controller (Play Mode)")]
        public static void Run()
        {
            if(!Application.isPlaying)throw new Exception("Enter Play Mode first.");
            checks=0;float originalTimeScale=Time.timeScale;Time.timeScale=1;
            try
            {
                var target=Box("Target",3).AddComponent<FireballDamageProbe>();var ball=Ball();Physics.SyncTransforms();ball.Tick(.1f);
                Check(ball.Spent && target.hits==1 && target.total==35,"swept high-speed hit and damage");
                ball.Tick(.1f);typeof(FireballController).GetMethod("OnTriggerEnter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ball,new object[]{target.GetComponent<Collider>()});
                Check(target.hits==1,"callback plus sweep does not double damage");Clear();

                target=Box("Behind wall",4).AddComponent<FireballDamageProbe>();Box("Thin wall",2,.025f);ball=Ball(500);Physics.SyncTransforms();ball.Tick(.1f);
                Check(ball.Spent && target.hits==0 && ball.transform.position.z<Origin.z+2,"nearest thin wall blocks target");Clear();

                var owner=Box("Caster",0).AddComponent<FireballDamageProbe>();target=Box("Enemy",3).AddComponent<FireballDamageProbe>();ball=Ball();ball.Initialize(owner.transform,Vector3.forward);Physics.SyncTransforms();ball.Tick(.1f);
                Check(owner.hits==0 && target.hits==1,"owner ignored even at spawn overlap");Clear();

                target=Box("Overlap",0).AddComponent<FireballDamageProbe>();ball=Ball();Physics.SyncTransforms();ball.Tick(.02f);
                Check(ball.Spent && target.hits==1,"spawn inside target resolves");Clear();

                target=Box("Parent target",3).AddComponent<FireballDamageProbe>();UnityEngine.Object.DestroyImmediate(target.GetComponent<Collider>());
                var child=Box("Child collider",3);child.transform.SetParent(target.transform,true);ball=Ball();Physics.SyncTransforms();ball.Tick(.1f);
                Check(target.hits==1,"IDamageable resolved on collider parent");Clear();

                var trigger=Box("Pickup",2);trigger.GetComponent<Collider>().isTrigger=true;target=Box("Enemy",4).AddComponent<FireballDamageProbe>();ball=Ball();Physics.SyncTransforms();ball.Tick(.1f);
                Check(target.hits==1,"decorative triggers ignored by default");Clear();

                target=Box("Trigger enemy",2).AddComponent<FireballDamageProbe>();target.GetComponent<Collider>().isTrigger=true;ball=Ball();ball.hitTriggers=true;Physics.SyncTransforms();ball.Tick(.1f);
                Check(target.hits==1,"opt-in trigger hitbox");Clear();

                target=Box("Masked enemy",2).AddComponent<FireballDamageProbe>();ball=Ball();ball.hitMask=0;Physics.SyncTransforms();ball.Tick(.1f);
                Check(!ball.Spent && target.hits==0,"layer mask respected");Clear();

                ball=Ball(10);ball.maxLifetime=.05f;Physics.SyncTransforms();ball.Tick(1);
                Check(ball.Spent && Mathf.Abs(ball.transform.position.z-Origin.z-.5f)<.001f,"lifetime clamps travel, no phantom explosion");Clear();

                ball=Ball();Time.timeScale=0;ball.Tick(.1f);Check(ball.Age==0 && ball.transform.position==Origin,"pause stops lifetime and flight");Time.timeScale=1;Clear();

                target=Box("Nearest among 40",1).AddComponent<FireballDamageProbe>();for(int i=0;i<40;i++)Box("Buffer obstacle",2+i*.2f);
                ball=Ball(500);Physics.SyncTransforms();ball.Tick(.1f);Check(target.hits==1,"saturated cast buffer still chooses nearest");Clear();

                var source=new GameObject("Test impact");objects.Add(source);source.transform.position=Origin+Vector3.up*100;
                target=Box("Impact target",2).AddComponent<FireballDamageProbe>();ball=Ball();ball.impactPrefab=source;Physics.SyncTransforms();ball.Tick(.1f);
                var clone=GameObject.Find("Test impact(Clone)");if(clone!=null)objects.Add(clone);
                Check(clone!=null && clone.transform.position.z<Origin.z+2,"impact prefab spawned on contact surface");Clear();

                var prefab=Resources.Load<GameObject>("Fireball/Fireball");Check(prefab!=null && prefab.GetComponent<FireballController>().impactPrefab!=null,"prefab and impact linked");
                Check(prefab.GetComponentsInChildren<ParticleSystem>(true).Length==5,"flame body, trail, smoke, sparks, heat present");
                Check(prefab.GetComponentInChildren<Light>().shadows==LightShadows.Soft,"dynamic soft shadows enabled");
                foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))Check(r.sharedMaterial!=null && r.sharedMaterial.shader.isSupported,"supported material: "+r.name);
                Debug.Log("FIREBALL_CONTROLLER_PASS checks="+checks);
            }
            finally { Clear();Time.timeScale=originalTimeScale; }
        }
    }
}
