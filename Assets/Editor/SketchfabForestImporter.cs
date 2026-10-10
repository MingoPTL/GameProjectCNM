using UnityEditor;

namespace ForestSurvival.Editor
{
    public sealed class SketchfabForestImporter : AssetPostprocessor
    {
        const string Root = "Assets/Resources/ForestRoad/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root + "Models/")) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "Textures/")) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = assetPath.Contains("SceneGround") ? 4096 : 2048;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.anisoLevel = 16;
            importer.filterMode = UnityEngine.FilterMode.Trilinear;
            if (assetPath.EndsWith("Normal.png")) importer.textureType = TextureImporterType.NormalMap;
            importer.mipmapEnabled = true;
            importer.textureCompression = assetPath.Contains("SceneGround") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            importer.alphaIsTransparency = assetPath.EndsWith("VegetationAtlas.png");
        }
    }
}
