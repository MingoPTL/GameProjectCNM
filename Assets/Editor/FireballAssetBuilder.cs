using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class FireballAssetBuilder
    {
        const string Art="Assets/Art/Fireball";
        const string Prefabs="Assets/Resources/Fireball";

        [MenuItem("Forest Survival/Fireball/Build Procedural Assets and Lab")]
        public static void Build()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode before building assets.");
            if (SceneManager.GetSceneByPath("Assets/Scenes/FireballLab.unity").isLoaded)
                throw new System.InvalidOperationException("Open ForestPrototype (close FireballLab) before rebuilding the lab assets.");
            Directory.CreateDirectory(Art); Directory.CreateDirectory(Prefabs);
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var flame=Texture("FlameFlipbook",1024,true,false,(x,y)=>
                {
                    int tileX=x/128,tileY=y/128;
                    float t=(tileX+(7-tileY)*8)/64f*Mathf.PI*2;
                    float u=(x%128+.5f)/128f*2-1,v=(y%128+.5f)/128f*2-1;
                    float a=Mathf.Atan2(v,u),r=Mathf.Sqrt(u*u+v*v);
                    float n=Fbm(u*3+Mathf.Cos(t)*.8f,v*3+Mathf.Sin(t)*.8f);
                    float curl=Mathf.Sin(a*7+r*12-t*2)*.045f;
                    float density=Mathf.Clamp01((.84f-r+curl+(n-.5f)*.6f)*3.5f);
                    float heat=Mathf.Clamp01(density*.7f+n*.55f-.12f);
                    Color c=Color.Lerp(new Color(.9f,.08f,.004f),new Color(1,.62f,.04f),heat);
                    c=Color.Lerp(c,new Color(1,.96f,.66f),Mathf.Pow(heat,4));
                    c.a=density*Mathf.SmoothStep(0,.9f,density)*Mathf.Clamp01((1-r)*8)
                        *(.18f+.82f*Mathf.Pow(Mathf.Clamp01((n-.22f)*1.7f),1.5f));
                    return c;
                });
                var smoke=Texture("Smoke",256,true,false,(x,y)=>
                {
                    float u=(x+.5f)/256f*2-1,v=(y+.5f)/256f*2-1;
                    float n=Fbm(u*4+7,v*4+2),r=Mathf.Sqrt(u*u+v*v);
                    float alpha=Mathf.Pow(Mathf.Clamp01(1-r),1.5f)*Mathf.SmoothStep(.15f,.8f,n);
                    return new Color(.55f+n*.35f,.55f+n*.35f,.55f+n*.35f,alpha);
                });
                var spark=Texture("Spark",128,true,false,(x,y)=>
                {
                    float u=(x+.5f)/128f*2-1,v=(y+.5f)/128f*2-1;
                    float alpha=Mathf.Pow(Mathf.Clamp01(1-Mathf.Sqrt(u*u+v*v)),3);
                    return new Color(1,1,1,alpha);
                });
                var noise=Texture("HeatNoise",256,false,true,(x,y)=>
                {
                    float u=x/256f,v=y/256f;
                    return new Color(TileNoise(u,v,0),TileNoise(u,v,17),0,1);
                });
                Material core=Material("Core","ForestSurvival/Fireball/Lava Core");
                Material fire=ParticleMaterial("Flame",flame,new Color(2.2f,1.4f,.9f),true);
                Material smokeMat=ParticleMaterial("Smoke",smoke,Color.white,false);
                Material sparks=ParticleMaterial("Sparks",spark,new Color(5,2.8f,.7f),true);
                Material heat=Material("Heat","ForestSurvival/Fireball/Heat BuiltIn"); heat.SetTexture("_NoiseTex",noise);
                Material bloom=Material("Bloom","Hidden/ForestSurvival/FireballBloom");
                var impact=MakeImpact(fire,smokeMat,sparks,heat);
                var impactAsset=PrefabUtility.SaveAsPrefabAsset(impact,Prefabs+"/FireballImpact.prefab");
                Object.DestroyImmediate(impact);
                var ball=MakeBall(core,fire,smokeMat,sparks,heat);
                ball.GetComponent<FireballController>().impactPrefab=impactAsset;
                var ballAsset=PrefabUtility.SaveAsPrefabAsset(ball,Prefabs+"/Fireball.prefab");
                Object.DestroyImmediate(ball);
                var config=AssetDatabase.LoadAssetAtPath<FirstNightConfig>("Assets/Resources/FirstNight.asset");
                if(config!=null){config.fireballPrefab=ballAsset;EditorUtility.SetDirty(config);}
                MakeLab(ballAsset,bloom);
                EditorSceneManager.SaveScene(scene,"Assets/Scenes/FireballLab.unity");
                AssetDatabase.SaveAssets();
                Debug.Log("FIREBALL_ASSETS_PASS: procedural flipbook, smoke, sparks, heat, lava core, two prefabs and FireballLab generated. No EmberGen or third-party art.");
            }
            finally { EditorSceneManager.CloseScene(scene,true); SceneManager.SetActiveScene(previous); }
        }

        static float Fbm(float u,float v) => Mathf.PerlinNoise(u,v)*.57f+Mathf.PerlinNoise(u*2.07f+13,v*2.07f+9)*.28f+Mathf.PerlinNoise(u*4.11f+3,v*4.11f+21)*.15f;
        static float TileNoise(float u,float v,float offset)
        {
            float a=Fbm(u*6+offset,v*6+offset),b=Fbm((u-1)*6+offset,v*6+offset);
            float c=Fbm(u*6+offset,(v-1)*6+offset),d=Fbm((u-1)*6+offset,(v-1)*6+offset);
            return Mathf.Lerp(Mathf.Lerp(a,b,u),Mathf.Lerp(c,d,u),v);
        }
        static Texture2D Texture(string name,int size,bool srgb,bool repeat,System.Func<int,int,Color> pixel)
        {
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false,!srgb); var data=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)data[x+y*size]=pixel(x,y);
            t.SetPixels32(data);t.Apply();string path=Art+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=srgb;importer.alphaIsTransparency=srgb;importer.mipmapEnabled=true;
            importer.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=size;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Material(string name,string shader)
        {
            string path=Art+"/"+name+".mat"; var found=Shader.Find(shader);
            if(found==null || !found.isSupported)throw new System.Exception("Shader unavailable: "+shader);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(found);AssetDatabase.CreateAsset(mat,path);}else mat.shader=found;
            EditorUtility.SetDirty(mat);return mat;
        }
        static Material ParticleMaterial(string name,Texture texture,Color tint,bool additive)
        {
            var m=Material(name,"ForestSurvival/Fireball/Particle");m.mainTexture=texture;m.SetColor("_Tint",tint);
            m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)(additive?BlendMode.One:BlendMode.OneMinusSrcAlpha));return m;
        }
        static ParticleSystem Particles(GameObject parent,string name,Material material,float rate,float life,float size,bool world)
        {
            var go=new GameObject(name);go.transform.SetParent(parent.transform,false);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.duration=2;m.loop=true;m.playOnAwake=true;m.startLifetime=life;m.startSpeed=0;m.startSize=size;
            m.maxParticles=512;m.simulationSpace=world?ParticleSystemSimulationSpace.World:ParticleSystemSimulationSpace.Local;
            m.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var e=ps.emission;e.rateOverTime=rate;
            var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.28f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.sortMode=ParticleSystemSortMode.Distance;
            var color=ps.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.4f,.08f),1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(.55f,.55f),new GradientAlphaKey(0,1)});color.color=gradient;
            var sizeLife=ps.sizeOverLifetime;sizeLife.enabled=true;sizeLife.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.7f),new Keyframe(.2f,1),new Keyframe(1,.1f)));
            return ps;
        }
        static void Flipbook(ParticleSystem ps)
        {
            var sheet=ps.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;
            sheet.animation=ParticleSystemAnimationType.WholeSheet;sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));sheet.cycleCount=1;
        }
        static void Drift(ParticleSystem ps,Vector3 direction,float turbulence)
        {
            var v=ps.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.Local;v.x=direction.x;v.y=direction.y;v.z=direction.z;
            var n=ps.noise;n.enabled=true;n.strength=turbulence;n.frequency=1.5f;n.scrollSpeed=.6f;n.quality=ParticleSystemNoiseQuality.Medium;
        }
        static Light Glow(GameObject parent,float intensity,float range)
        {
            var go=new GameObject("Fire light");go.transform.SetParent(parent.transform,false);var l=go.AddComponent<Light>();
            l.type=LightType.Point;l.color=new Color(1,.36f,.055f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.Soft;l.shadowStrength=.75f;l.shadowBias=.03f;l.shadowNormalBias=.15f;return l;
        }
        static GameObject MakeBall(Material core,Material flame,Material smoke,Material spark,Material heat)
        {
            var root=new GameObject("Fireball");
            var sphere=root.AddComponent<SphereCollider>();sphere.radius=.28f;sphere.isTrigger=true;
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var controller=root.AddComponent<FireballController>();controller.fireLight=Glow(root,3.5f,7);
            var mesh=GameObject.CreatePrimitive(PrimitiveType.Sphere);mesh.name="Lava Core";Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(root.transform,false);mesh.transform.localScale=Vector3.one*.67f;mesh.GetComponent<Renderer>().sharedMaterial=core;
            controller.spinningCore=mesh.transform;
            mesh.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var shell=Particles(root,"Flame Body",flame,25,.42f,.95f,false);Flipbook(shell);Drift(shell,new Vector3(0,.05f,-.35f),.22f);
            var shellMain=shell.main;shellMain.startColor=new Color(1,1,1,.65f);
            var trail=Particles(root,"Flame Trail",flame,100,.38f,.65f,true);trail.transform.localPosition=Vector3.back*.2f;Flipbook(trail);Drift(trail,new Vector3(0,.1f,-1.3f),.22f);
            var tm=trail.main;tm.startColor=new Color(1,1,1,.6f);var ts=trail.shape;ts.radius=.12f;
            var tr=trail.GetComponent<ParticleSystemRenderer>();tr.renderMode=ParticleSystemRenderMode.Stretch;tr.lengthScale=2.8f;tr.velocityScale=.12f;
            var smokePs=Particles(root,"Smoke Trail",smoke,22,.85f,.85f,true);smokePs.transform.localPosition=Vector3.back*.3f;
            var sm=smokePs.main;sm.startColor=new Color(.16f,.17f,.19f,.6f);Drift(smokePs,new Vector3(0,.5f,-.6f),.5f);
            var sc=smokePs.colorOverLifetime;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.18f),new GradientAlphaKey(0,1)});sc.color=g;
            var sl=smokePs.sizeOverLifetime;sl.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.7f),new Keyframe(.25f,1.3f),new Keyframe(1,.35f)));
            var sparks=Particles(root,"Sparks",spark,45,.7f,.065f,true);var sp=sparks.main;sp.startSpeed=new ParticleSystem.MinMaxCurve(1.5f,4);sp.gravityModifier=.45f;
            var sr=sparks.GetComponent<ParticleSystemRenderer>();sr.renderMode=ParticleSystemRenderMode.Stretch;sr.velocityScale=.06f;sr.lengthScale=2.5f;
            var distortion=Particles(root,"Heat Haze",heat,9,.38f,1.6f,true);Drift(distortion,new Vector3(0,.25f,-.6f),.1f);
            return root;
        }
        static void Burst(ParticleSystem ps,int count,float speed)
        {
            var m=ps.main;m.loop=false;m.duration=.1f;m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.5f,speed);
            var e=ps.emission;e.rateOverTime=0;e.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.radius=.12f;
        }
        static GameObject MakeImpact(Material flame,Material smoke,Material spark,Material heat)
        {
            var root=new GameObject("FireballImpact");
            var fire=Particles(root,"Fire Burst",flame,0,.6f,1.4f,true);Flipbook(fire);Burst(fire,18,2.8f);
            var s=Particles(root,"Ash Smoke",smoke,0,1.5f,1.6f,true);Burst(s,12,1.8f);var m=s.main;m.startColor=new Color(.24f,.24f,.26f,.65f);Drift(s,Vector3.up*.8f,.5f);
            var smokeColor=s.colorOverLifetime;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.15f),new GradientAlphaKey(0,1)});smokeColor.color=gradient;
            var sparks=Particles(root,"Impact Sparks",spark,0,.9f,.07f,true);Burst(sparks,65,7);m=sparks.main;m.gravityModifier=.7f;
            var rend=sparks.GetComponent<ParticleSystemRenderer>();rend.renderMode=ParticleSystemRenderMode.Stretch;rend.velocityScale=.07f;rend.lengthScale=3;
            var h=Particles(root,"Heat Pulse",heat,0,.4f,2.5f,true);Burst(h,3,.4f);
            var effect=root.AddComponent<FireballImpact>();effect.flash=Glow(root,6,9);
            return root;
        }
        static void MakeLab(GameObject prefab,Material bloom)
        {
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.05f,.06f,.08f);RenderSettings.fog=false;RenderSettings.skybox=null;
            var floorMat=Material("LabStone","Standard");floorMat.color=new Color(.12f,.14f,.17f);floorMat.SetFloat("_Glossiness",.3f);
            Cube("Ground",new Vector3(0,-.2f,4),new Vector3(24,.4f,30),floorMat);
            Cube("Impact wall",new Vector3(0,2,10),new Vector3(7,4,.35f),floorMat);
            for(int z=0;z<4;z++)for(int x=-1;x<=1;x+=2)Cube("Shadow pillar",new Vector3(x*3.8f,1.5f,z*4-3),new Vector3(.5f,3,.5f),floorMat);
            var key=new GameObject("Moon fill").AddComponent<Light>();key.type=LightType.Directional;key.color=new Color(.4f,.55f,1);key.intensity=.22f;key.transform.rotation=Quaternion.Euler(40,-30,0);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.allowHDR=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.008f,.012f,.018f);
            camera.transform.position=new Vector3(7,3.5f,-4);camera.transform.LookAt(new Vector3(0,1.5f,3));camera.fieldOfView=48;camera.farClipPlane=80;camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<FireballBloom>().material=bloom;
            var muzzle=new GameObject("Muzzle").transform;muzzle.position=new Vector3(0,1.5f,-3);
            var demo=new GameObject("Fireball Demo").AddComponent<FireballDemo>();demo.prefab=prefab.GetComponent<FireballController>();demo.muzzle=muzzle;
        }
        static void Cube(string name,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
}
