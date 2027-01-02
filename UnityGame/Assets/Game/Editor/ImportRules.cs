using UnityEditor;
namespace PMW
{
    /// How Unity should treat the textures the tools in tools/unity write.
    public class ImportRules : AssetPostprocessor
    {
        /// Music and voices stay packed in memory and are unpacked as they play: a minute of music is 1 MB that way instead of 20.
        void OnPreprocessAudio() { if (!assetPath.Contains("Resources/Music/") && !assetPath.Contains("Resources/Voice/")) return; var a = (AudioImporter)assetImporter; var q = a.defaultSampleSettings; q.loadType = UnityEngine.AudioClipLoadType.CompressedInMemory; q.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis; q.quality = .7f; a.defaultSampleSettings = q; }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Assets/Game/Resources/")) return;
            var t = (TextureImporter)assetImporter; var data = assetPath.Contains("_nor_gl") || assetPath.EndsWith("_wear.png") || assetPath.EndsWith("_h.png") || assetPath.Contains("road_decals") || (assetPath.Contains("/car_") || assetPath.Contains("/traffic_") || assetPath.Contains("/far_"));
            t.sRGBTexture = !data; t.anisoLevel = 16; t.filterMode = UnityEngine.FilterMode.Trilinear; t.mipMapBias = -.5f; t.mipmapEnabled = true;   // match Art.Tex: sharp at grazing angles, detail held a mip further out
            t.maxTextureSize = assetPath.Contains("shops") ? 8192 : assetPath.Contains("sky_") ? 4096 : 2048;
            if (assetPath.Contains("leaves") || assetPath.Contains("branches")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; }
            if (assetPath.Contains("/UI/") || assetPath.Contains("/Title/")) { t.alphaIsTransparency = true; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None; }
            if (assetPath.Contains("/card_")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
            if (assetPath.Contains("/World/")) { t.maxTextureSize = 4096; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = UnityEngine.TextureWrapMode.Clamp; }
            if (assetPath.Contains("sky_")) t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.textureCompression = assetPath.Contains("_glow") && !assetPath.Contains("shops") && !t.DoesSourceTextureHaveAlpha() ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;      // a glow is soft and dark: half the size does
        }
    }
}
