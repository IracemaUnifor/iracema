using UnityEditor;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Imagens colocadas em Resources/Iracema/Intro entram como Sprite em pixel art
    /// (filtro Bilinear, sem compressão), prontas para a IntroCutscene carregar pelo nome.
    /// </summary>
    public class IntroArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Iracema/Intro/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = UnityEngine.FilterMode.Bilinear; // artes em alta resolução são redimensionadas na tela
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
        }
    }
}
