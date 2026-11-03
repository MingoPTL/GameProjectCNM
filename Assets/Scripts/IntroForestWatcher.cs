using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // A cinematic-only copy: no AI, collisions, combat lighting or boss HUD.
    public sealed class IntroForestWatcher : MonoBehaviour
    {
        readonly List<Object> owned=new List<Object>();
        readonly List<Transform> mist=new List<Transform>();
        readonly List<Transform> breathPuffs=new List<Transform>();
        MaterialPropertyBlock properties;
        Transform head,body; Quaternion bodyRest;
        Transform leftArm,rightArm;Quaternion leftRest,rightRest;
        AudioSource breathing;
        bool audioActive;
        public bool BreathAudioActive=>audioActive;
        public int MistLayerCount=>mist.Count;
        public const float BreathPeriod=4.8f;
        Transform eyeAnchor; Material eyeMaterial;
        public Vector3 EyePosition=>eyeAnchor.position;
        public int EyeCount {get;private set;}
        public void Build(GameObject prefab,Vector3 ground,Vector3 observer)
        {
            properties=new MaterialPropertyBlock();
            transform.position=ground;
            var shell=new GameObject("Inert antlered creature");shell.transform.SetParent(transform,false);shell.SetActive(false);
            var model=Instantiate(prefab,shell.transform,false);
            foreach(var b in model.GetComponentsInChildren<MonoBehaviour>(true))b.enabled=false;
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var a in model.GetComponentsInChildren<Animator>(true))a.enabled=false;
            foreach(var l in model.GetComponentsInChildren<Light>(true))l.enabled=false;
            foreach(var ps in model.GetComponentsInChildren<ParticleSystem>(true))ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var rig=model.GetComponentInChildren<CreatureRig>(true);
            model.transform.localScale=Vector3.one*(10f/Mathf.Max(.1f,rig.height));
            model.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(observer-ground,Vector3.up));
            head=rig.bones[(int)CreatureBone.Head];body=rig.bones[(int)CreatureBone.Spine];bodyRest=body.localRotation;
            leftArm=rig.bones[(int)CreatureBone.LeftArm];rightArm=rig.bones[(int)CreatureBone.RightArm];
            leftRest=leftArm.localRotation;rightRest=rightArm.localRotation;
            var skin=new Material(Shader.Find("Standard")){name="Watcher cold silhouette",color=new Color(.075f,.09f,.10f)};
            skin.SetFloat("_Glossiness",.12f);owned.Add(skin);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=skin;r.sharedMaterials=mats;
                r.shadowCastingMode=ShadowCastingMode.Off;r.gameObject.layer=31;
            }
            shell.SetActive(true);
            head.rotation=Quaternion.LookRotation(observer-head.position);
            eyeAnchor=new GameObject("Eyes attached to skull").transform;eyeAnchor.SetParent(head,false);
            eyeAnchor.localPosition=Vector3.zero;
            eyeMaterial=new Material(Shader.Find("Standard")){name="Small ember pupils",color=new Color(.55f,.003f,.001f)};
            eyeMaterial.EnableKeyword("_EMISSION");eyeMaterial.SetColor("_EmissionColor",new Color(2.3f,.008f,.002f));owned.Add(eyeMaterial);
            foreach(float side in new[]{-1f,1f})
            {
                var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);eye.name="Small red eye";eye.transform.SetParent(eyeAnchor,false);
                eye.transform.localPosition=SkullSurface(model,side*.14f,.09f);eye.transform.localScale=new Vector3(.048f,.036f,.035f);
                eye.GetComponent<Collider>().enabled=false;Destroy(eye.GetComponent<Collider>());eye.GetComponent<Renderer>().sharedMaterial=eyeMaterial;EyeCount++;
            }
            // A dim moon rim exposes antlers without a red glow spilling over trees.
            var rim=new GameObject("Moonlit antler rim");rim.transform.SetParent(transform,false);
            rim.transform.position=head.position+(ground-observer).normalized*3+Vector3.up*3;
            var light=rim.AddComponent<Light>();light.color=new Color(.32f,.48f,.65f);light.range=16;light.intensity=2.1f;light.cullingMask=1<<31;
            var mistMat=new Material(Resources.Load<Shader>("Intro/ForestMist"));owned.Add(mistMat);
            for(int i=0;i<7;i++)
            {
                var sheet=GameObject.CreatePrimitive(PrimitiveType.Quad);sheet.name="Drifting forest mist";sheet.transform.SetParent(transform,false);
                sheet.GetComponent<Collider>().enabled=false;Destroy(sheet.GetComponent<Collider>());
                sheet.GetComponent<Renderer>().sharedMaterial=mistMat;sheet.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                mist.Add(sheet.transform);
            }
            for(int i=0;i<9;i++)
            {
                var puff=GameObject.CreatePrimitive(PrimitiveType.Quad);puff.name="Cold exhaled breath";puff.transform.SetParent(transform,false);
                puff.GetComponent<Collider>().enabled=false;Destroy(puff.GetComponent<Collider>());
                puff.GetComponent<Renderer>().sharedMaterial=mistMat;puff.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                breathPuffs.Add(puff.transform);
            }
            breathing=gameObject.AddComponent<AudioSource>();breathing.playOnAwake=false;breathing.spatialBlend=0;
            breathing.clip=Resources.Load<AudioClip>("Intro/Sound/WatcherBreathing");breathing.volume=0;
            Sample(64,observer);
        }
        Vector3 SkullSurface(GameObject model,float x,float y)
        {
            // The rig head pivot is inside the skull. Project each small eye onto
            // the actual posed face instead of burying it at a guessed offset.
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh=new Mesh();skin.BakeMesh(mesh);
            var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i]=head.InverseTransformPoint(skin.transform.TransformPoint(v[i]));
            var tri=mesh.triangles;float front=-10;
            for(int i=0;i<tri.Length;i+=3)
            {
                var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
                float d=(b.y-c.y)*(a.x-c.x)+(c.x-b.x)*(a.y-c.y);if(Mathf.Abs(d)<.000001f)continue;
                float u=((b.y-c.y)*(x-c.x)+(c.x-b.x)*(y-c.y))/d;
                float w=((c.y-a.y)*(x-c.x)+(a.x-c.x)*(y-c.y))/d;float k=1-u-w;
                if(u<0||w<0||k<0)continue;
                float z=u*a.z+w*b.z+k*c.z;if(z<1.1f)front=Mathf.Max(front,z);
            }
            Destroy(mesh);return new Vector3(x,y,(front>-5?front:.35f)+.018f);
        }
        public void Sample(float t,Vector3 observer)
        {
            float inhale=Mathf.Sin((t-64)*Mathf.PI*2/BreathPeriod);
            float sway=Mathf.Sin(t*.55f);
            // Rotate around authored joints only; feet remain planted and bone lengths unchanged.
            body.localRotation=bodyRest*Quaternion.Euler(inhale*2.2f,sway*1.8f,Mathf.Sin(t*.43f)*1.4f);
            leftArm.localRotation=leftRest*Quaternion.Euler(inhale*.9f,0,sway*1.8f);
            rightArm.localRotation=rightRest*Quaternion.Euler(-inhale*.8f,0,sway*1.5f);
            head.rotation=Quaternion.LookRotation(observer-head.position)*Quaternion.Euler(inhale*.7f,0,Mathf.Sin(t*.48f)*1.1f);
            for(int i=0;i<mist.Count;i++)
            {
                var toward=Vector3.ProjectOnPlane(observer-transform.position,Vector3.up).normalized;
                mist[i].position=transform.position+toward*(i-3)*3.8f+Vector3.up*(2.6f+i*.45f)+Vector3.Cross(toward,Vector3.up)*Mathf.Sin(t*.09f+i)*3;
                mist[i].rotation=Quaternion.LookRotation(mist[i].position-observer);
                mist[i].localScale=new Vector3(32,9,1);
                properties.SetFloat("_MistTime",t+i*7);properties.SetFloat("_Opacity",.85f);
                properties.SetColor("_TintColor",new Color(.19f,.24f,.27f));
                mist[i].GetComponent<Renderer>().SetPropertyBlock(properties);
            }
            for(int i=0;i<breathPuffs.Count;i++)
            {
                float since=t-64-i*.14f,age=Mathf.Repeat(since,BreathPeriod);
                bool visible=since>=0&&age<2.65f&&t<82.65f;
                var puff=breathPuffs[i];puff.gameObject.SetActive(visible);if(!visible)continue;
                float life=age/2.65f;
                Vector3 mouth=head.TransformPoint(new Vector3(0,-.13f,.42f));
                puff.position=mouth+head.forward*(age*.9f)+Vector3.up*(age*.32f)+head.right*Mathf.Sin(i*2.1f+age)*age*.12f;
                puff.rotation=Quaternion.LookRotation(puff.position-observer);
                puff.localScale=new Vector3(1.1f,1,1)*Mathf.Lerp(.35f,2.5f,life);
                properties.SetFloat("_MistTime",t*1.3f+i*11);
                properties.SetFloat("_Opacity",Mathf.Sin(Mathf.PI*life)*1.5f);
                properties.SetColor("_TintColor",new Color(.46f,.52f,.55f));
                puff.GetComponent<Renderer>().SetPropertyBlock(properties);
            }
        }
        public void SyncAudio(float t,bool speaking)
        {
            bool active=t>=61&&t<85&&gameObject.activeInHierarchy&&breathing.clip!=null;
            if(!active){if(audioActive)breathing.Stop();audioActive=false;return;}
            float position=t-61;
            if(!audioActive||Mathf.Abs(breathing.time-position)>.35f)
            {breathing.time=Mathf.Min(position,breathing.clip.length-.01f);breathing.Play();}
            audioActive=true;
            float fade=Mathf.SmoothStep(0,1,(t-61)/2)*Mathf.SmoothStep(0,1,(85-t)/1.5f);
            breathing.volume=fade*(speaking?.24f:.40f);
        }
        public void SetFocused(bool focused){if(breathing!=null){if(focused)breathing.UnPause();else breathing.Pause();}}
        void OnDisable(){if(breathing!=null)breathing.Stop();audioActive=false;}
        void OnDestroy(){foreach(var item in owned)if(item!=null)Destroy(item);}
    }
}
