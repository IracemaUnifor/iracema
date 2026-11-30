using UnityEditor;
using UnityEngine;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Na primeira importação de uma música (musica_* ou ambiente_* em Resources/Iracema/Audio),
    /// configura streaming + Vorbis: faixas longas não ficam inteiras na memória nem travam o carregamento.
    /// Depois disso, o que for ajustado à mão no Inspector é mantido.
    /// </summary>
    class MusicImporter : AssetPostprocessor
    {
        const string Folder = "Resources/Iracema/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetImporter.importSettingsMissing) return;
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains(Folder)) return;

            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!file.StartsWith("musica_") && !file.StartsWith("ambiente_")) return;

            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
