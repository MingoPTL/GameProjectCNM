using UnityEngine;
using System.Collections.Generic;

namespace ForestSurvival
{
    public sealed class SkinPreview : System.IDisposable
    {
        const int PreviewLayer = 31;
        GameObject root, model;
        Camera camera;
        Light previewLight;
        RenderTexture texture;
        float angle = 160;
        readonly List<SkinnedMeshRenderer> skins = new List<SkinnedMeshRenderer>();
        readonly List<Mesh> snapshots = new List<Mesh>();
        public RenderTexture Texture => texture;
        public SkinPreview()
        {
            root = new GameObject("Wardrobe preview");
            root.transform.position = new Vector3(10000, -10000, 10000);
            camera = new GameObject("Wardrobe camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false); camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.045f, .045f, .05f);
            camera.cullingMask = 1 << PreviewLayer; camera.fieldOfView = 32; camera.nearClipPlane = .05f; camera.farClipPlane = 12;
            texture = new RenderTexture(560, 640, 24); texture.Create(); camera.targetTexture = texture;
            var light = previewLight = new GameObject("Wardrobe light").AddComponent<Light>();
            light.transform.SetParent(root.transform, false); light.transform.localRotation = Quaternion.Euler(30, -35, 0);
            light.type = LightType.Directional; light.intensity = .85f; light.cullingMask = 1 << PreviewLayer;
        }
        public void Show(CharacterSkins.Choice choice)
        {
            ClearSnapshots();
            if (model != null) { model.SetActive(false); Object.Destroy(model); }
            if (choice.Prefab == null) return;
            model = Object.Instantiate(choice.Prefab, root.transform, false);
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = PreviewLayer;
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (MonoBehaviour behaviour in model.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null) { animator.Rebind(); animator.Update(0); animator.speed = 0; }
            // Preview rendering can occur several times in one paused frame. Static snapshots
            // avoid reusing Unity's previous skinned GPU pose after an explicit animation sample.
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh(); skin.BakeMesh(mesh); snapshots.Add(mesh); skins.Add(skin);
                var snapshot = new GameObject("Preview surface"); snapshot.layer = PreviewLayer;
                snapshot.transform.SetParent(skin.transform, false);
                snapshot.AddComponent<MeshFilter>().sharedMesh = mesh;
                snapshot.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                skin.enabled = false;
            }
            Bounds bounds = new Bounds(); bool found = false;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            { if (!found) { bounds = renderer.bounds; found = true; } else bounds.Encapsulate(renderer.bounds); }
            if (!found) return;
            float size = Mathf.Max(bounds.size.y, bounds.size.x / camera.aspect);
            Vector3 focus = bounds.center;
            float distance = Mathf.Max(2, size * .6f / Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad));
            camera.transform.position = focus + new Vector3(0, .07f, -distance);
            camera.transform.LookAt(focus);
            model.transform.localRotation = Quaternion.Euler(0, angle, 0);
            RenderPreview();
        }
        public void Rotate(float degrees)
        {
            angle += degrees;
            if (model == null) return;
            model.transform.localRotation = Quaternion.Euler(0, angle, 0);
            for (int i = 0; i < skins.Count; i++) skins[i].BakeMesh(snapshots[i]);
            RenderPreview();
        }
        void RenderPreview()
        {
            // Scene directional lights also reach the distant portrait. Isolate them during this render.
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var masks = new int[lights.Length];
            var ambientMode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            try
            {
                for (int i = 0; i < lights.Length; i++)
                {
                    masks[i] = lights[i].cullingMask;
                    if (lights[i] != previewLight) lights[i].cullingMask &= ~(1 << PreviewLayer);
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.35f, .35f, .35f);
                camera.Render();
            }
            finally
            {
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].cullingMask = masks[i];
                RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient;
            }
        }
        void ClearSnapshots()
        {
            foreach (var mesh in snapshots) Object.Destroy(mesh);
            snapshots.Clear(); skins.Clear();
        }
        public void Dispose()
        {
            ClearSnapshots();
            if (camera != null) camera.targetTexture = null;
            if (root != null) { root.SetActive(false); Object.Destroy(root); }
            if (texture != null) { texture.Release(); Object.Destroy(texture); }
        }
    }
}
