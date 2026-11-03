using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    /// <summary>Dedicated cinematic fire; independent of all boss/combat prefabs.</summary>
    public sealed class IntroFireball : MonoBehaviour
    {
        Material volume;Mesh mesh;
        public void Build()
        {
            var shader=Resources.Load<Shader>("Intro/CinematicFireVolume");
            volume=new Material(shader){name="Intro volumetric flame"};
            var proxy=GameObject.CreatePrimitive(PrimitiveType.Cube);proxy.name="Turbulent fire volume";proxy.transform.SetParent(transform,false);
            var collider=proxy.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            mesh=Instantiate(proxy.GetComponent<MeshFilter>().sharedMesh);mesh.name="Fire volume bounds";
            var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++)vertices[i]=new Vector3(vertices[i].x*2.2f,vertices[i].y*2.2f,vertices[i].z*5.9f-1.85f);
            mesh.vertices=vertices;mesh.RecalculateBounds();proxy.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=proxy.GetComponent<MeshRenderer>();renderer.sharedMaterial=volume;renderer.shadowCastingMode=ShadowCastingMode.Off;
            var prefab=Resources.Load<GameObject>("Fireball/Fireball");
            foreach(var source in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if(source.name!="Smoke Trail"&&source.name!="Sparks")continue;
                var ps=Instantiate(source,transform);ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.transform.localPosition=Vector3.back*.7f;ps.transform.localRotation=Quaternion.identity;
                var main=ps.main;main.useUnscaledTime=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                bool smoke=source.name=="Smoke Trail";
                main.startLifetime=smoke?.65f:.3f;main.startSize=smoke?.32f:.018f;main.startSpeed=smoke?.1f:1.5f;
                main.startColor=smoke?new Color(.23f,.19f,.17f,.32f):new Color(1,.5f,.07f,.8f);
                var emission=ps.emission;emission.rateOverTime=smoke?32:90;
                var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.x=0;velocity.y=.15f;velocity.z=-2.5f;
                ps.Play();
            }
            var light=gameObject.AddComponent<Light>();light.color=new Color(1,.3f,.045f);light.range=16;light.intensity=4;
        }
        public void SetAge(float seconds){if(volume!=null)volume.SetFloat("_FlightTime",seconds);}
        void OnDestroy(){if(volume!=null)Destroy(volume);if(mesh!=null)Destroy(mesh);}
    }
}
