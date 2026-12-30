using UnityEditor;
using UnityEngine;

namespace BanhMi.EditorTools
{
    /// <summary>
    /// Mobile import settings for new clips under Assets/Audio. Only runs on first import,
    /// so settings changed later in the Inspector are respected.
    /// </summary>
    public class AudioImportPostprocessor : AssetPostprocessor
    {
        private const string AudioRoot = "Assets/Audio/";
        private const string MusicRoot = AudioRoot + "Music/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot) || !assetImporter.importSettingsMissing) return;

            bool isMusic = assetPath.StartsWith(MusicRoot);
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = !isMusic;
            importer.loadInBackground = isMusic;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // Music is long: read it from storage while playing. Effects are tiny and must start at once.
            settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            // Vorbis keeps the loop points of the music, unlike AAC. ADPCM costs next to nothing to unpack.
            settings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.5f;
            settings.preloadAudioData = !isMusic;
            importer.defaultSampleSettings = settings;
        }
    }
}
