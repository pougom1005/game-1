using UnityEditor;
using UnityEngine;

/// Resources/Art 의 그림을 항상 도트가 뭉개지지 않게 불러온다.
public class ArtImport : AssetPostprocessor
{
    public override uint GetVersion() => 2; // 설정을 바꾸면 올려서 모든 그림을 다시 불러오게 한다.

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("_Game/Resources/Art/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.filterMode = assetPath.Contains("fx_light") || assetPath.Contains("fx_smear") ? FilterMode.Bilinear : FilterMode.Point; // 빛은 부드럽게 퍼진다.
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.npotScale = TextureImporterNPOTScale.None;
        t.mipmapEnabled = false;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.maxTextureSize = 4096;
    }
}
