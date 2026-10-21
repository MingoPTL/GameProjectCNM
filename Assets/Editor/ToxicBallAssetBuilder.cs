using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class ToxicBallAssetBuilder
    {
        public const string Art="Assets/Art/ToxicBall",Output="Assets/Resources/ToxicBall",ScenePath="Assets/Scenes/ToxicBallLab.unity";
        [MenuItem("Forest Survival/Toxic Ball/Build Assets and Lab")]
        public static void Build()
        {
            if(Application.isPlaying)throw new System.InvalidOperationException("Stop Play Mode first.");
            Directory.CreateDirectory(Art);Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                Material core=Mat("Core","Bloodwood/Toxic/Core"),vines=Mat("Vines","Bloodwood/Toxic/Rotten Vines"),haze=Mat("Haze","Bloodwood/Toxic/Vapour Distortion"),pool=Mat("Pool","Bloodwood/Toxic/Acid Pool");
                core.SetColor("_Hot",new Color(2.88f,4.2f,1.32f));core.SetColor("_Cold",new Color(.6f,1.32f,.192f));core.SetFloat("_Flow",.45f);
                vines.SetColor("_Color",new Color(.25f,.32f,.10f));
                var noise=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Fireball/HeatNoise.png");haze.SetTexture("_NoiseTex",noise);pool.SetTexture("_NoiseTex",noise);
                var water=Mat("Water","Bloodwood/Toxic/Transparent Acid");water.SetTexture("_NoiseTex",noise);water.SetFloat("_Cloudiness",.5f);water.SetFloat("_Refraction",.0156f);
                var wisps=Mat("SmokeFilaments","Bloodwood/Toxic/Smoke Filaments");wisps.SetTexture("_NoiseTex",noise);
                var cloud=CloudTexture();
                var vapor=ParticleMat("Vapor","Smoke",new Color(.60f,.69f,.60f,.88f),false);vapor.mainTexture=cloud;
                var acid=ParticleMat("Acid","Spark",new Color(.85f,1.35f,.45f,.65f),true);
                var mist=ParticleMat("Mist","Smoke",new Color(.065f,.10f,.08f,.88f),false);mist.mainTexture=cloud;
                var droplets=Mat("LiquidDrops","Bloodwood/Toxic/Core");droplets.SetColor("_Hot",new Color(.5f,.95f,.18f));droplets.SetColor("_Cold",new Color(.2f,.45f,.065f));droplets.SetFloat("_Flow",.55f);
                var cage=SaveMesh(VineMesh(),"VineCage");var disc=SaveMesh(DiscMesh(),"AcidDisc");var liquid=SaveMesh(LiquidMesh(),"AcidRestSphere");
                var poolObject=MakePool(pool,acid,mist,disc);var poolPrefab=PrefabUtility.SaveAsPrefabAsset(poolObject,Output+"/AcidPool.prefab");Object.DestroyImmediate(poolObject);
                var impact=MakeImpact(droplets,vapor,haze);var impactPrefab=PrefabUtility.SaveAsPrefabAsset(impact,Output+"/AcidExplosion.prefab");Object.DestroyImmediate(impact);
                var ball=MakeBall(core,vines,droplets,vapor,mist,haze,cage,liquid,water,wisps);var control=ball.GetComponent<ToxicBallController>();control.impactPrefab=impactPrefab;control.poolPrefab=poolPrefab.GetComponent<AcidPool>();
                var ballPrefab=PrefabUtility.SaveAsPrefabAsset(ball,Output+"/ToxicBall.prefab");Object.DestroyImmediate(ball);
                MakeLab(ballPrefab);EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();Debug.Log("TOXIC_ASSETS_PASS: rotating thorn cage, boiling core, smoke, drops, distortion, impact, ground pool, dedicated lab");
            }
            finally{EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
        }
        [MenuItem("Forest Survival/Toxic Ball/Open Lab")]
        public static void Open()=>EditorSceneManager.OpenScene(ScenePath);
        static Material Mat(string name,string shader)
        {
            var s=Shader.Find(shader);if(s==null||!s.isSupported)throw new System.Exception("Missing shader "+shader);
            string path=Art+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(s);AssetDatabase.CreateAsset(m,path);}else m.shader=s;EditorUtility.SetDirty(m);return m;
        }
        static Material ParticleMat(string name,string texture,Color tint,bool additive)
        {
            var m=Mat(name,"ForestSurvival/Fireball/Particle");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Fireball/"+texture+".png");m.SetColor("_Tint",tint);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)(additive?BlendMode.One:BlendMode.OneMinusSrcAlpha));return m;
        }
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            mesh.name=name;string path=Art+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            existing.Clear();existing.vertices=mesh.vertices;existing.normals=mesh.normals;existing.uv=mesh.uv;existing.triangles=mesh.triangles;existing.RecalculateBounds();EditorUtility.SetDirty(existing);Object.DestroyImmediate(mesh);return existing;
        }
        static Mesh VineMesh()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            const int steps=72,sides=7;
            for(int strand=0;strand<11;strand++)
            {
                Quaternion rot=Quaternion.Euler(strand*37+17,strand*71,strand*23);int start=v.Count;
                for(int k=0;k<=steps;k++)
                {
                    float t=k/(float)steps*Mathf.PI*2;
                    Vector3 radial=rot*new Vector3(Mathf.Cos(t),Mathf.Sin(t),Mathf.Sin(t*3+strand)*.12f);radial.Normalize();
                    Vector3 tangent=rot*new Vector3(-Mathf.Sin(t),Mathf.Cos(t),0);Vector3 side=Vector3.Cross(radial,tangent).normalized;
                    float radius=.43f+.022f*Mathf.Sin(t*5+strand);Vector3 center=radial*radius;
                    for(int s=0;s<sides;s++)
                    {
                        float angle=s/(float)sides*Mathf.PI*2;float thickness=(.011f+(strand%3)*.003f)*(1+.25f*Mathf.Sin(t*13));
                        v.Add(VineTaper(center+(radial*Mathf.Cos(angle)+side*Mathf.Sin(angle))*thickness));uv.Add(new Vector2(s/(float)sides,k/(float)steps*5));
                        if(k<steps){int a=start+k*sides+s,b=start+k*sides+(s+1)%sides,c=a+sides,d=b+sides;tri.AddRange(new[]{a,c,b,b,c,d});}
                    }
                }
                for(int thorn=0;thorn<9;thorn++)
                {
                    float t=(thorn+.23f*strand)/9*Mathf.PI*2;Vector3 radial=(rot*new Vector3(Mathf.Cos(t),Mathf.Sin(t),Mathf.Sin(t*3+strand)*.12f)).normalized;
                    Vector3 tangent=rot*new Vector3(-Mathf.Sin(t),Mathf.Cos(t),0),side=Vector3.Cross(radial,tangent).normalized;Vector3 center=radial*(.43f+.022f*Mathf.Sin(t*5+strand));
                    int b=v.Count;v.Add(VineTaper(center+radial*(.04f+.015f*(thorn%3))+tangent*.04f));uv.Add(Vector2.one);
                    for(int s=0;s<6;s++){float a=s/6f*Mathf.PI*2;v.Add(VineTaper(center+(tangent*Mathf.Cos(a)+side*Mathf.Sin(a))*.017f));uv.Add(new Vector2(s/6f,0));}
                    for(int s=0;s<6;s++)tri.AddRange(new[]{b,b+1+s,b+1+(s+1)%6});
                }
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static Vector3 VineTaper(Vector3 p)
        {
            // The cage encloses the round head; liquid pulls free behind it.
            float back=Mathf.Clamp01(-p.z/.46f);p.z-=back*back*.18f;p.x*=1.18f;p.y*=1.18f;return p;
        }
        static Mesh LiquidMesh()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();const int rings=32,sides=48;
            for(int r=0;r<=rings;r++)
            {
                float theta=r/(float)rings*Mathf.PI,c=Mathf.Cos(theta);
                float z=.46f*c,radius=.46f*Mathf.Sin(theta);
                for(int s=0;s<=sides;s++)
                {
                    float a=s/(float)sides*Mathf.PI*2;
                    v.Add(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,z));uv.Add(new Vector2(s/(float)sides,r/(float)rings));
                    if(r<rings&&s<sides){int i=r*(sides+1)+s;tri.AddRange(new[]{i,i+sides+1,i+1,i+1,i+sides+1,i+sides+2});}
                }
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static Texture2D CloudTexture()
        {
            const int size=256;var t=new Texture2D(size,size,TextureFormat.RGBA32,false);var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size*2-1,w=(y+.5f)/size*2-1;
                float low=Mathf.PerlinNoise(u*2.7f+7,w*2.7f+9),detail=Mathf.PerlinNoise(u*8+13,w*8+3)*.65f+Mathf.PerlinNoise(u*18+5,w*18+6)*.35f;
                float edge=Mathf.Clamp01((1-Mathf.Sqrt(u*u+w*w)+(low-.5f)*.35f)*3);
                float density=Mathf.SmoothStep(.13f,.85f,low*.65f+detail*.35f)*edge;
                float shade=.48f+detail*.36f+low*.3f;pixels[x+y*size]=new Color(shade,shade,shade,density*.95f);
            }
            t.SetPixels32(pixels);t.Apply();string path=Art+"/ToxicCloud.png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Mesh SplashCrown()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();const int segments=96,rows=5;
            for(int r=0;r<rows;r++)for(int s=0;s<=segments;s++)
            {
                float t=r/(float)(rows-1),a=s/(float)segments*Mathf.PI*2;
                float spike=.38f+Mathf.Sin(a*13+Mathf.Sin(a*7))*.10f+Mathf.Sin(a*7)*.06f;
                float radius=.3f+t*.38f;v.Add(new Vector3(Mathf.Cos(a)*radius,t*spike,Mathf.Sin(a)*radius));uv.Add(new Vector2(s/(float)segments,t));
                if(r<rows-1&&s<segments){int i=r*(segments+1)+s;tri.AddRange(new[]{i,i+1,i+segments+1,i+1,i+segments+2,i+segments+1});}
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static AudioClip SplashSound()
        {
            const int rate=22050,count=22050;var random=new System.Random(621);float low=0;string path=Art+"/AcidSplat.wav";
            using(var stream=File.Create(path))using(var w=new BinaryWriter(stream))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)rate,n=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,n,.18f);
                    float thud=Mathf.Sin(2*Mathf.PI*(72*t-22*t*t))*Mathf.Exp(-t*16)*.65f;
                    float wet=low*Mathf.Exp(-t*5)*(.55f+.45f*Mathf.Sin(t*85+Mathf.Sin(t*27)*2));
                    float splash=n*Mathf.Exp(-t*26)*.2f;float attack=Mathf.Clamp01(t/.003f);
                    w.Write((short)(Mathf.Clamp((thud+wet+splash)*attack,-1,1)*27000));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Mesh DiscMesh()
        {
            var v=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{Vector2.one*.5f};var tri=new List<int>();const int segments=64,rings=7;
            for(int r=1;r<=rings;r++)for(int s=0;s<segments;s++){float a=s/(float)segments*Mathf.PI*2;var p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(r/(float)rings);v.Add(p);uv.Add(new Vector2(p.x,p.z)*.5f+Vector2.one*.5f);}
            for(int s=0;s<segments;s++)tri.AddRange(new[]{0,1+(s+1)%segments,1+s});
            for(int r=1;r<rings;r++)for(int s=0;s<segments;s++){int a=1+(r-1)*segments+s,b=1+(r-1)*segments+(s+1)%segments,c=a+segments,d=b+segments;tri.AddRange(new[]{a,b,c,b,d,c});}
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        static Light Glow(GameObject root,float intensity,float range,bool shadows)
        {
            var go=new GameObject("Toxic light");go.transform.SetParent(root.transform,false);var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(.52f,1,.09f);l.intensity=intensity;l.range=range;l.shadows=shadows?LightShadows.Soft:LightShadows.None;l.shadowBias=.035f;l.shadowNormalBias=.1f;return l;
        }
        static ParticleSystem Particles(GameObject parent,string name,Material mat,float rate,float life,float size,bool world)
        {
            var go=new GameObject(name);go.transform.SetParent(parent.transform,false);var p=go.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=p.main;m.duration=2;m.loop=true;m.playOnAwake=true;m.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);m.startSize=new ParticleSystem.MinMaxCurve(size*.65f,size);m.startSpeed=0;m.maxParticles=384;m.simulationSpace=world?ParticleSystemSimulationSpace.World:ParticleSystemSimulationSpace.Local;m.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var e=p.emission;e.rateOverTime=rate;var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.25f;
            var rend=go.GetComponent<ParticleSystemRenderer>();rend.sharedMaterial=mat;rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;rend.sortMode=ParticleSystemSortMode.Distance;
            var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.35f,.65f,.2f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.12f),new GradientAlphaKey(.45f,.55f),new GradientAlphaKey(0,1)});color.color=gradient;
            var sizeLife=p.sizeOverLifetime;sizeLife.enabled=true;sizeLife.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(.2f,1),new Keyframe(1,.05f)));
            var rotation=p.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-.8f,.8f);return p;
        }
        static void Drift(ParticleSystem p,Vector3 direction,float turbulence)
        {
            var velocity=p.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.x=direction.x;velocity.y=direction.y;velocity.z=direction.z;
            var noise=p.noise;noise.enabled=true;noise.strength=turbulence;noise.frequency=1.4f;noise.scrollSpeed=.5f;
        }
        static void DropPhysics(ParticleSystem p,float gravity)
        {
            var m=p.main;m.gravityModifier=gravity;var col=p.collision;col.enabled=true;col.type=ParticleSystemCollisionType.World;col.mode=ParticleSystemCollisionMode.Collision3D;col.quality=ParticleSystemCollisionQuality.Low;col.bounce=0;col.lifetimeLoss=1;
            var r=p.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=2.5f;r.velocityScale=.07f;
        }
        static void LiquidDrops(ParticleSystem p,float gravity)
        {
            DropPhysics(p,gravity);var r=p.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Mesh;
            r.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");r.alignment=ParticleSystemRenderSpace.Velocity;
            var m=p.main;m.startSize3D=true;m.startSizeX=new ParticleSystem.MinMaxCurve(.018f,.045f);m.startSizeY=new ParticleSystem.MinMaxCurve(.018f,.045f);m.startSizeZ=new ParticleSystem.MinMaxCurve(.03f,.085f);
            var color=p.colorOverLifetime;color.enabled=false;
        }
        static void SmokeMotion(ParticleSystem p,float radius)
        {
            var shape=p.shape;shape.radius=radius;
            var size=p.sizeOverLifetime;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.3f,1),new Keyframe(1,1.45f)));
            var color=p.colorOverLifetime;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.76f,.87f,.73f),0),new GradientColorKey(new Color(.70f,.74f,.72f),.45f),new GradientColorKey(new Color(.42f,.47f,.45f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.08f),new GradientAlphaKey(.6f,.4f),new GradientAlphaKey(0,1)});color.color=gradient;
        }
        static void Burst(ParticleSystem p,int count,float speed)
        {
            var m=p.main;m.loop=false;m.duration=.1f;m.startSpeed=new ParticleSystem.MinMaxCurve(speed*.5f,speed);var e=p.emission;e.rateOverTime=0;e.SetBursts(new[]{new ParticleSystem.Burst(0,(short)count)});var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.12f;
        }
        static GameObject MakeBall(Material core,Material vines,Material acid,Material vapor,Material mist,Material haze,Mesh cage,Mesh liquid,Material water,Material wispMaterial)
        {
            var root=new GameObject("ToxicBall");var collider=root.AddComponent<SphereCollider>();collider.radius=.40f;collider.isTrigger=true;var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var control=root.AddComponent<ToxicBallController>();control.toxicLight=Glow(root,2.4f,6,true);
            var sphere=new GameObject("Core");sphere.transform.SetParent(root.transform,false);sphere.transform.localScale=Vector3.one*.308f;sphere.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");sphere.AddComponent<MeshRenderer>().sharedMaterial=core;sphere.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;control.core=sphere.transform;
            var acidSurface=new GameObject("Transparent acid shell");acidSurface.transform.SetParent(root.transform,false);var filter=acidSurface.AddComponent<MeshFilter>();filter.sharedMesh=liquid;acidSurface.AddComponent<MeshRenderer>().sharedMaterial=water;acidSurface.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var shell=new GameObject("Rotting Vine Cage");shell.transform.SetParent(root.transform,false);shell.AddComponent<MeshFilter>().sharedMesh=cage;shell.AddComponent<MeshRenderer>().sharedMaterial=vines;control.vineCage=shell.transform;
            var smoke=Particles(root,"Noxious Smoke",vapor,32,1.8f,1.05f,true);smoke.transform.localPosition=Vector3.back*.2f;Drift(smoke,new Vector3(0,.12f,-2.2f),.38f);SmokeMotion(smoke,.46f);
            var outer=Particles(root,"Grey vapor wake",mist,32,2.1f,1.5f,true);outer.transform.localPosition=Vector3.back*.3f;Drift(outer,new Vector3(0,.15f,-2.1f),.45f);SmokeMotion(outer,.5f);
            var aura=Particles(root,"Enveloping black green mist",mist,12,1.1f,.75f,false);SmokeMotion(aura,.54f);var aShape=aura.shape;aShape.radiusThickness=.12f;Drift(aura,new Vector3(0,.08f,0),.15f);
            var wispObject=new GameObject("Coiling smoke strands");wispObject.transform.SetParent(root.transform,false);wispObject.AddComponent<MeshFilter>();var wr=wispObject.AddComponent<MeshRenderer>();wr.sharedMaterial=wispMaterial;wr.shadowCastingMode=ShadowCastingMode.Off;var wisp=wispObject.AddComponent<ToxicSmokeWisps>();
            var drops=Particles(root,"Acid Droplets",acid,27,1.15f,.08f,true);drops.transform.localPosition=Vector3.back*.35f;var dm=drops.main;dm.startSpeed=new ParticleSystem.MinMaxCurve(.35f,1.3f);Drift(drops,new Vector3(0,.1f,-1.8f),.06f);LiquidDrops(drops,.65f);
            var distortion=Particles(root,"Toxic Haze",haze,7,.8f,1.7f,true);distortion.transform.localPosition=Vector3.back*.6f;Drift(distortion,new Vector3(0,.15f,-1.8f),.12f);
            var visual=root.AddComponent<ToxicLiquidVisual>();visual.water=filter;visual.innerCore=sphere.transform;visual.cage=shell.transform;visual.wisps=wisp;visual.flightParticles=new[]{smoke,outer,drops,distortion};control.liquidVisual=visual;
            return root;
        }
        static GameObject MakeImpact(Material acid,Material vapor,Material haze)
        {
            var root=new GameObject("AcidExplosion");var drops=Particles(root,"Acid splash",acid,0,1.25f,.09f,true);Burst(drops,110,7.5f);LiquidDrops(drops,1);
            var shape=drops.shape;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.rotation=new Vector3(-90,0,0);
            var mist=Particles(root,"Noxious burst",vapor,0,1.8f,1.8f,true);Burst(mist,30,3.5f);Drift(mist,new Vector3(0,.4f,0),.55f);SmokeMotion(mist,.15f);
            var distortion=Particles(root,"Vapor shock",haze,0,.5f,2.5f,true);Burst(distortion,3,.3f);
            var lifetime=root.AddComponent<ToxicEffectLifetime>();lifetime.flash=Glow(root,4.5f,8,false);
            var crown=new GameObject("Liquid splash crown");crown.transform.SetParent(root.transform,false);crown.transform.localScale=Vector3.one*.01f;
            crown.AddComponent<MeshFilter>().sharedMesh=SaveMesh(SplashCrown(),"SplashCrown");lifetime.crownRenderer=crown.AddComponent<MeshRenderer>();lifetime.crownRenderer.sharedMaterial=Mat("Splash","Bloodwood/Toxic/Liquid Splash");lifetime.liquidCrown=crown.transform;
            var sound=root.AddComponent<AudioSource>();sound.clip=SplashSound();sound.playOnAwake=true;sound.spatialBlend=1;sound.minDistance=4;sound.maxDistance=30;sound.volume=.65f;
            return root;
        }
        static GameObject MakePool(Material surface,Material acid,Material mist,Mesh disc)
        {
            var root=new GameObject("AcidPool");var pool=root.AddComponent<AcidPool>();
            var go=new GameObject("Conforming acid surface");go.transform.SetParent(root.transform,false);pool.surface=go.AddComponent<MeshFilter>();pool.surface.sharedMesh=disc;pool.surfaceRenderer=go.AddComponent<MeshRenderer>();pool.surfaceRenderer.sharedMaterial=surface;pool.surfaceRenderer.shadowCastingMode=ShadowCastingMode.Off;
            var bubbles=Particles(root,"Acid bubbles",acid,18,.55f,.12f,false);var shape=bubbles.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=1.5f;shape.rotation=new Vector3(90,0,0);Drift(bubbles,new Vector3(0,.25f,0),.05f);
            var steam=Particles(root,"Ground fumes",mist,10,1.4f,1.15f,false);shape=steam.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=1.4f;shape.rotation=new Vector3(90,0,0);Drift(steam,new Vector3(0,.35f,0),.1f);
            pool.glow=Glow(root,.65f,4,false);pool.glow.transform.localPosition=Vector3.up*.3f;return root;
        }
        static void Cube(string name,Vector3 position,Vector3 scale,Material material)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;}
        static void MakeLab(GameObject prefab)
        {
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.08f,.10f,.085f);RenderSettings.fog=false;RenderSettings.skybox=null;
            var stone=Mat("Stone","Standard");stone.color=new Color(.13f,.15f,.14f);stone.SetFloat("_Glossiness",.42f);
            Cube("Ground",new Vector3(0,-.15f,2),new Vector3(18,.3f,25),stone);Cube("Impact wall",new Vector3(0,2,9),new Vector3(9,4,.3f),stone);
            for(int side=-1;side<=1;side+=2)Cube("Back wall pillar",new Vector3(side*6,1.8f,10),new Vector3(.6f,3.6f,.7f),stone);
            var key=new GameObject("Neutral moon light").AddComponent<Light>();key.type=LightType.Directional;key.intensity=.4f;key.color=new Color(.65f,.75f,.9f);key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(40,-35,0);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.allowHDR=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.045f,.055f,.05f);camera.fieldOfView=44;camera.nearClipPlane=.05f;camera.farClipPlane=70;camera.gameObject.AddComponent<AudioListener>();
            var bloom=camera.gameObject.AddComponent<FireballBloom>();bloom.material=Mat("Bloom","Hidden/ForestSurvival/FireballBloom");bloom.intensity=.45f;bloom.threshold=1.35f;
            camera.transform.position=new Vector3(2.5f,2.6f,3.3f);camera.transform.LookAt(new Vector3(0,1.6f,0));
            var muzzle=new GameObject("Projectile muzzle").transform;muzzle.position=new Vector3(0,1.5f,-5);
            var dummy=GameObject.CreatePrimitive(PrimitiveType.Capsule);dummy.name="Acid test target";dummy.transform.position=new Vector3(2,.9f,4);dummy.transform.localScale=new Vector3(.7f,.9f,.7f);dummy.GetComponent<Renderer>().sharedMaterial=Mat("Target","Standard");dummy.AddComponent<AcidSusceptible>();var target=dummy.AddComponent<ToxicLabTarget>();
            var demo=new GameObject("Toxic lab controls").AddComponent<ToxicBallLab>();demo.prefab=prefab.GetComponent<ToxicBallController>();demo.muzzle=muzzle;demo.view=camera;demo.target=target;
        }
    }
}
