using UnityEditor;
using UnityEngine;

namespace SukiCrush.EditorTools
{
    /// <summary>Lagu di Resources/Audio/BGM otomatis di-stream supaya hemat memori dan tidak tersendat saat pindah scene.</summary>
    public class BgmImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/BGM/")) return;
            var importer = (AudioImporter)assetImporter;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.5f;
            importer.defaultSampleSettings = s;
        }
    }
}
