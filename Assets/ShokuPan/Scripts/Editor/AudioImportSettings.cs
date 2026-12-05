using UnityEditor;
using UnityEngine;

namespace ShokuPan.EditorTools
{
    /// <summary>
    /// La música (Assets/ShokuPan/Audio/Music) se importa pensando en el teléfono: comprimida en
    /// Vorbis y leída del disco mientras suena (streaming), así las pistas de dos minutos no ocupan
    /// memoria. Solo la primera vez que entra un archivo: después manda su .meta.
    /// </summary>
    public class AudioImportSettings : AssetPostprocessor
    {
        public const string MusicFolder = "Assets/ShokuPan/Audio/Music";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicFolder + "/")) return;
            var importer = (AudioImporter)assetImporter;
            if (!importer.importSettingsMissing) return;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            importer.defaultSampleSettings = settings;
        }
    }
}
