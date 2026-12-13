#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// v0.32: import settings for the CellCog model textures. Their texture atlases are cut into many small pieces,
// so the default settings blur them and bleed pieces into each other (dark specks, smeared cars).
// Sharper mip maps (Kaiser), anisotropic filtering and high quality compression keep them crisp.
class ModelImport : AssetPostprocessor
{
    public override uint GetVersion() => 2;

    // v0.44: the characters carry a skeleton now (docs/tools/rig). Keep every bone, the hand "Grip" ones too (they hold
    // no mesh, and the default "Strip Bones" would drop them), and import no animation: Limbs.cs moves the bones in code.
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("Resources/Models/")) return;
        var m = (ModelImporter)assetImporter;
        m.optimizeBones = false;
        m.importAnimation = false;
    }

    void OnPreprocessTexture()
    {
        if (assetPath.Contains("Resources/Icons/"))
        {
            // v0.36 item icons: drawn by the HUD, see-through edges, no blurry mip levels
            var ic = (TextureImporter)assetImporter;
            ic.textureType = TextureImporterType.GUI;
            ic.alphaIsTransparency = true;
            ic.mipmapEnabled = false;
            ic.filterMode = FilterMode.Bilinear;
            ic.textureCompression = TextureImporterCompression.CompressedHQ;
            ic.wrapMode = TextureWrapMode.Clamp;
            return;
        }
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
