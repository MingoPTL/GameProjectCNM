using System.Collections.Generic;
using UnityEngine;

namespace ForestSurvival
{
    // Overrides only the supplied arm surfaces; source assets and weapon surfaces stay shared.
    public sealed class FirstPersonArmStyle : System.IDisposable
    {
        sealed class Surface
        {
            public Renderer renderer;
            public Material[] original, venom;
        }
        readonly List<Surface> surfaces = new List<Surface>();
        readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        bool enabled;
        public FirstPersonArmStyle(IEnumerable<Renderer> renderers)
        {
            foreach (var renderer in renderers)
                surfaces.Add(new Surface { renderer = renderer, original = renderer.sharedMaterials });
        }
        public void SetVenom(bool value)
        {
            if (enabled == value) return;
            enabled = value;
            foreach (var surface in surfaces)
            {
                if (surface.renderer == null) continue;
                if (value && surface.venom == null)
                {
                    surface.venom = new Material[surface.original.Length];
                    for (int i = 0; i < surface.original.Length; i++)
                    {
                        var original = surface.original[i];
                        if (original == null) continue;
                        if (!materials.TryGetValue(original, out var material))
                        {
                            material = new Material(original) { name = original.name + " (Venom arms)" };
                            material.color = new Color(.022f, .028f, .033f, 1);
                            material.SetFloat("_Metallic", .06f);
                            material.SetFloat("_Glossiness", .55f);
                            material.SetFloat("_SpecularHighlights", 1);
                            material.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
                            material.DisableKeyword("_METALLICGLOSSMAP");
                            materials.Add(original, material);
                        }
                        surface.venom[i] = material;
                    }
                }
                surface.renderer.sharedMaterials = value ? surface.venom : surface.original;
            }
        }
        public void Dispose()
        {
            SetVenom(false);
            foreach (var material in materials.Values)
                if (material != null) { if (Application.isPlaying) Object.Destroy(material); else Object.DestroyImmediate(material); }
            materials.Clear();
        }
    }
}
