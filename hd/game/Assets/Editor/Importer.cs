using UnityEditor; using UnityEngine;
/// <summary>Right import settings for every art file, so the first import is already correct.</summary>
class Importer : AssetPostprocessor
{
    public override uint GetVersion() => 9;
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter; string p = assetPath; if (!p.StartsWith("Assets/Art/") && !p.StartsWith("Assets/UI/")) return; string f = System.IO.Path.GetFileNameWithoutExtension(p);
        if (p.Contains("/Sky/")) { t.textureShape = TextureImporterShape.TextureCube; t.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; t.sRGBTexture = false; t.mipmapEnabled = true; var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; s.seamlessCubemap = true; t.SetTextureSettings(s); t.maxTextureSize = 1024; Plat(t, 1024, TextureImporterFormat.ASTC_HDR_6x6); return; }
        if (p.StartsWith("Assets/UI/")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; if (f == "panel" || f == "line" || f == "shadow") t.spriteBorder = Vector4.one * 26; if (f == "btn") t.spriteBorder = new Vector4(30, 34, 30, 30); t.spritePixelsPerUnit = 100; t.mipmapEnabled = p.Contains("/icons/") || p.Contains("/maps/") || f == "wordmark"; t.alphaIsTransparency = true; bool big = f.StartsWith("loading"); t.maxTextureSize = big ? 4096 : 1024; Plat(t, big ? 4096 : 1024, big ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5); return; }
        bool nrm = f.EndsWith("_n") || f.EndsWith("_nor"), mask = f.EndsWith("_mask"), cut = f == "PineLeaf_a" || f == "JungleLeaf_a" || f == "Palm_a" || f == "Trees_a", hero = f.StartsWith("penguin_"), fx = f.StartsWith("Fx");
        t.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !nrm && !mask && f != "Foam_a" && f != "Cracks_a"; t.alphaIsTransparency = cut || fx; t.mipmapEnabled = true; t.anisoLevel = f.EndsWith("T_a") || f.EndsWith("T_n") ? 4 : 1; t.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.maxTextureSize = hero ? 2048 : 1024; t.streamingMipmaps = false;
        if (cut) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; t.wrapMode = TextureWrapMode.Clamp; } Plat(t, t.maxTextureSize, hero || cut ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6);
    }
    static void Plat(TextureImporter t, int size, TextureImporterFormat f) => t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = size, format = f, compressionQuality = 50 });
    void OnPreprocessModel()
    {
        var m = (ModelImporter)assetImporter; if (!assetPath.StartsWith("Assets/Art/Models/")) return; bool peng = assetPath.EndsWith("penguin.fbx"); m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; m.useFileScale = true; m.globalScale = 1; m.importCameras = m.importLights = false; m.importBlendShapes = false; m.importTangents = ModelImporterTangents.None; m.importNormals = ModelImporterNormals.Import; m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = !peng; m.meshOptimizationFlags = MeshOptimizationFlags.Everything; m.optimizeMeshPolygons = m.optimizeMeshVertices = true;
        if (peng) { m.animationType = ModelImporterAnimationType.Legacy; m.importAnimation = true; m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; m.animationRotationError = .3f; m.animationPositionError = .3f; m.animationScaleError = .3f; m.skinWeights = ModelImporterSkinWeights.Standard; } else { m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; }
    }
    /// <summary>Feathers must be the last part of the mesh: Unity draws the extra fur layers on the last part.</summary>
    void OnPostprocessModel(GameObject g)
    {
        // the penguin on the statue has no baked shade values, so give it the neutral ones
        foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.name.StartsWith("Statue") && f.sharedMesh) { var c = f.sharedMesh.colors; for (int i = 0; i < c.Length; i++) if (c[i].g < .02f) c[i] = new Color(0, 1, .5f, 1); f.sharedMesh.colors = c; }
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var ms = r.sharedMaterials; if (ms.Length != 2 || !ms[0] || !ms[0].name.StartsWith("PenguinFeathers")) continue; var m = r.sharedMesh; var a = m.GetTriangles(0); var b = m.GetTriangles(1); m.SetTriangles(b, 0); m.SetTriangles(a, 1); r.sharedMaterials = new[] { ms[1], ms[0] }; }
    }
    void OnPreprocessAudio() { var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("Music"); s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .6f : .7f; a.defaultSampleSettings = s; a.forceToMono = !music; }
}
