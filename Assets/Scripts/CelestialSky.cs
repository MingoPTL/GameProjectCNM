using UnityEngine;

namespace ForestSurvival
{
    public sealed class CelestialSky : MonoBehaviour
    {
        Material sky, previousSky;
        Light keyLight;

        public void Initialize(Camera camera, Light light)
        {
            previousSky = RenderSettings.skybox;
            sky = new Material(Resources.Load<Shader>("Nature/CelestialSky"));
            sky.name = "Moving sun and moon";
            RenderSettings.skybox = sky;
            camera.clearFlags = CameraClearFlags.Skybox;
            keyLight = light;
        }

        public void SetTime(float elapsed, float dayDuration, float nightDuration, float nightBlend)
        {
            if (sky == null) return;
            float angle = elapsed < dayDuration
                ? Mathf.Lerp(35, 180, Mathf.Clamp01(elapsed / dayDuration))
                : Mathf.Lerp(180, 360, Mathf.Clamp01((elapsed - dayDuration) / nightDuration));
            float radians = angle * Mathf.Deg2Rad;
            Vector3 sunDirection = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), Mathf.Cos(radians) * .35f).normalized;
            Vector3 moonDirection = -sunDirection;
            sky.SetVector("_SunDirection", sunDirection);
            sky.SetVector("_MoonDirection", moonDirection);
            sky.SetFloat("_Night", nightBlend);
            sky.SetFloat("_CloudTime", elapsed);
            sky.SetColor("_Horizon", RenderSettings.fogColor);
            sky.SetColor("_Zenith", Color.Lerp(new Color(.16f, .37f, .65f), new Color(.006f, .01f, .035f), nightBlend));
            Vector3 lightDirection = nightBlend < .5f ? sunDirection : moonDirection;
            keyLight.transform.rotation = Quaternion.LookRotation(-lightDirection, Vector3.forward);
            keyLight.color = Color.Lerp(new Color(1f, .9f, .72f), new Color(.55f, .67f, 1f), nightBlend);
        }

        void OnDestroy()
        {
            if (RenderSettings.skybox == sky) RenderSettings.skybox = previousSky;
            if (sky != null) Destroy(sky);
        }
    }
}
