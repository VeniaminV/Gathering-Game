#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// v0.31: import settings for the CellCog model textures. Their texture atlases are cut into many small pieces,
// so the default settings blur them and bleed pieces into each other (dark specks, smeared cars).
// Sharper mip maps (Kaiser), anisotropic filtering and high quality compression keep them crisp.
class ModelImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Resources/Models/Textures/")) return;
        var t = (TextureImporter)assetImporter;
        t.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        t.anisoLevel = 4;
        t.filterMode = FilterMode.Trilinear;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.sRGBTexture = true;
    }
}
#endif
