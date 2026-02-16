using System;

namespace AEVC.Core.Services
{
    public interface IVoiceRecognitionService
    {
        event EventHandler<string>? OnPhraseRecognized;
        event EventHandler<string>? OnPartialPhraseRecognized;
        event EventHandler<int>? OnAudioLevelChanged;

        float Gain { get; set; }
        bool Initialize(string modelPath);
        void Start(int deviceIndex = 0);
        void Stop();
    }
}
