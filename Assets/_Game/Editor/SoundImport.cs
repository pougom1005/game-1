using System.IO;
using UnityEditor;
using UnityEngine;

/// Resources/Audio 에 넣은 소리의 가져오기 설정. bgm_ 으로 시작하면 음악으로 다룬다.
public class SoundImport : AssetPostprocessor
{
    public override uint GetVersion() => 2;

    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("_Game/Resources/Audio/")) return;
        var a = (AudioImporter)assetImporter;
        bool music = Path.GetFileName(assetPath).StartsWith("bgm_");
        a.forceToMono = false;
        a.loadInBackground = music;
        a.defaultSampleSettings = new AudioImporterSampleSettings
        {
            loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
            compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM,
            quality = .6f,
            sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            preloadAudioData = !music,
        };
    }
}
