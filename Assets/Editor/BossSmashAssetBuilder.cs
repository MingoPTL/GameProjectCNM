using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class BossSmashAssetBuilder
    {
        const string Folder="Assets/Resources/BossSmash";
        [MenuItem("Forest Survival/Wendigo/Build Ground Smash VFX")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var ring=Material("ShockFront","Sprites/Default");
            var rock=Material("DirtRock","Standard");rock.color=new Color(.16f,.105f,.065f);rock.SetFloat("_Glossiness",.08f);
            var lava=Material("WendigoLava","ForestSurvival/WendigoLava");
            var creature=Resources.Load<GameObject>("Creatures/BossNai");
            lava.CopyPropertiesFromMaterial(creature.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
            lava.shader=Shader.Find("ForestSurvival/WendigoLava");EditorUtility.SetDirty(lava);
            var smoke=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Fireball/Smoke.mat");
            var sparks=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Fireball/Sparks.mat");
            if(smoke==null || sparks==null)throw new System.Exception("Build the procedural Fireball assets first.");
            var root=new GameObject("Wendigo Ground Impact");
            try
            {
                var fx=root.AddComponent<BossSmashImpact>();fx.ringMaterial=ring;
                fx.dust=Particles(root,"Radial dirt cloud",smoke,1.8f,.8f);
                var main=fx.dust.main;main.startSize=new ParticleSystem.MinMaxCurve(.5f,1.1f);main.startColor=new Color(.37f,.25f,.15f,.65f);
                var size=fx.dust.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.25f),new Keyframe(.4f,1),new Keyframe(1,1.7f)));
                fx.debris=Particles(root,"Spinning earth fragments",rock,2.2f,.12f);
                main=fx.debris.main;main.startSize=new ParticleSystem.MinMaxCurve(.06f,.22f);main.gravityModifier=1;main.startRotation3D=true;
                main.startRotationX=new ParticleSystem.MinMaxCurve(-3,3);main.startRotationY=new ParticleSystem.MinMaxCurve(-3,3);
                var spin=fx.debris.rotationOverLifetime;spin.enabled=true;spin.separateAxes=true;spin.x=3.2f;spin.y=5.4f;spin.z=2.1f;
                var renderer=fx.debris.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;
                renderer.mesh=RockMesh();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                var collision=fx.debris.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.World;collision.mode=ParticleSystemCollisionMode.Collision3D;
                collision.quality=ParticleSystemCollisionQuality.Medium;collision.bounce=.2f;collision.dampen=.55f;collision.collidesWith=~(1<<2);collision.enableDynamicColliders=false;
                fx.embers=Particles(root,"Lava impact flecks",sparks,.65f,.055f);main=fx.embers.main;main.startSpeed=new ParticleSystem.MinMaxCurve(3,7);main.gravityModifier=.8f;
                var shape=fx.embers.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.radius=.2f;shape.rotation=new Vector3(-90,0,0);
                var lamp=new GameObject("Impact flash").AddComponent<Light>();lamp.transform.SetParent(root.transform,false);lamp.transform.localPosition=Vector3.up*.6f;
                lamp.color=new Color(1,.32f,.07f);lamp.range=9;lamp.intensity=10;lamp.shadows=LightShadows.Soft;fx.flash=lamp;
                PrefabUtility.SaveAsPrefabAsset(root,Folder+"/GroundImpact.prefab");AssetDatabase.SaveAssets();
            }
            finally {Object.DestroyImmediate(root);}
            BuildFistAura();
            Debug.Log("WENDIGO_SMASH_ASSETS_READY");
        }
        static void BuildFistAura()
        {
            var root=new GameObject("Fist charge aura");root.transform.localPosition=new Vector3(0,-.08f,.12f);
            try
            {
                var aura=root.AddComponent<BossFistAura>();
                aura.wisps=Particles(root,"Soft rolling aura",AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Fireball/Flame.mat"),.45f,.38f);
                var main=aura.wisps.main;main.loop=true;main.duration=1;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                main.startColor=new Color(1,.55f,.18f,.22f);main.startSpeed=.12f;main.startSize=new ParticleSystem.MinMaxCurve(.18f,.28f);
                var emission=aura.wisps.emission;emission.enabled=true;emission.rateOverTime=30;
                var shape=aura.wisps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.10f;
                var sheet=aura.wisps.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
                aura.sparks=Particles(root,"Inward sparks",AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Fireball/Sparks.mat"),.5f,.035f);
                main=aura.sparks.main;main.loop=true;main.duration=1;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.scalingMode=ParticleSystemScalingMode.Hierarchy;main.startSpeed=-.65f;main.startColor=new Color(1,.65f,.2f,.5f);
                emission=aura.sparks.emission;emission.enabled=true;emission.rateOverTime=22;
                shape=aura.sparks.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.28f;
                aura.glow=new GameObject("Fist ember light").AddComponent<Light>();aura.glow.transform.SetParent(root.transform,false);
                aura.glow.type=LightType.Point;aura.glow.range=2;aura.glow.intensity=0;aura.glow.color=new Color(1,.35f,.05f);
                PrefabUtility.SaveAsPrefabAsset(root,Folder+"/FistCharge.prefab");AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(root);}
        }
        static Material Material(string name,string shader)
        {
            string path=Folder+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(material,path);}return material;
        }
        static Mesh RockMesh()
        {
            string path=Folder+"/FracturedRock.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh!=null)return mesh;
            // Faceted, asymmetric chips instead of smooth spheres.
            Vector3[] corners={new Vector3(.06f,.63f,.04f),new Vector3(-.08f,-.36f,.02f),new Vector3(.57f,.02f,.08f),new Vector3(-.48f,.08f,-.04f),new Vector3(.02f,.06f,.41f),new Vector3(-.09f,-.02f,-.6f)};
            int[] faces={0,4,2,0,3,4,0,5,3,0,2,5,1,2,4,1,4,3,1,3,5,1,5,2};
            var vertices=new Vector3[faces.Length];var triangles=new int[faces.Length];
            for(int i=0;i<faces.Length;i++){vertices[i]=corners[faces[i]];triangles[i]=i;}
            mesh=new Mesh{name="Fractured earth chip"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static ParticleSystem Particles(GameObject root,string name,Material material,float life,float size)
        {
            var go=new GameObject(name);go.transform.SetParent(root.transform,false);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=false;main.duration=.1f;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.7f,life);main.startSize=size;main.startSpeed=0;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=160;main.playOnAwake=false;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
            var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.05f),new GradientAlphaKey(.5f,.55f),new GradientAlphaKey(0,1)});color.color=gradient;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
    }
}
