using UnityEditor;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Import settings for the clips under Resources/Audio: short effects are decompressed when loaded (no delay
    /// when they play), the music loops stay Vorbis-compressed in memory and load in the background. Like
    /// ArtImportPostprocessor, these rules overwrite hand edits; bump Version after changing one.
    /// </summary>
    public class AudioImportPostprocessor : AssetPostprocessor
    {
        const string AudioFolder = "Assets/TriviaAttack/Resources/Audio";
        const uint Version = 2;

        public override uint GetVersion() => Version;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioFolder + "/")) return;
            bool music = assetPath.Contains("/Music/");

            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = !music;   // the theme song keeps its stereo
            importer.loadInBackground = music;
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.6f;   // Vorbis only
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings;
        }
    }
}
