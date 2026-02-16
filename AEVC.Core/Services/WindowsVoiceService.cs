using System;
using System.Speech.Recognition;
using System.Globalization;

namespace AEVC.Core.Services
{
    public class WindowsVoiceService : IVoiceRecognitionService
    {
        private SpeechRecognitionEngine? _engine;
        private bool _isRunning;

        public event EventHandler<string>? OnPhraseRecognized;
        public event EventHandler<string>? OnPartialPhraseRecognized;
        public event EventHandler<int>? OnAudioLevelChanged;

        public float Gain { get; set; } = 1.0f; // Not used by Windows Speech directly in this impl

        public bool Initialize(string modelPath)
        {
            try
            {
                // Try to find Spanish culture
                var culture = new CultureInfo("es-ES");
                _engine = new SpeechRecognitionEngine(culture);

                // Load default dictation grammar
                _engine.LoadGrammar(new DictationGrammar());

                _engine.SpeechRecognized += (s, e) =>
                {
                    if (e.Result != null && !string.IsNullOrWhiteSpace(e.Result.Text))
                    {
                        OnPhraseRecognized?.Invoke(this, e.Result.Text);
                    }
                };

                _engine.SpeechHypothesized += (s, e) =>
                {
                    if (e.Result != null && !string.IsNullOrWhiteSpace(e.Result.Text))
                    {
                        OnPartialPhraseRecognized?.Invoke(this, e.Result.Text);
                    }
                };

                _engine.AudioStateChanged += (s, e) => {
                    // level feedback not as direct as Vosk but we could map it
                };

                return true;
            }
            catch (Exception ex)
            {
                Logger.Log($"[WindowsVoice] Initialization Error: {ex.Message}");
                // Fallback to default engine if es-ES fails?
                try {
                    _engine = new SpeechRecognitionEngine();
                    _engine.LoadGrammar(new DictationGrammar());
                    return true;
                } catch { return false; }
            }
        }

        public void Start(int deviceIndex = 0)
        {
            if (_engine == null || _isRunning) return;

            try
            {
                _engine.SetInputToDefaultAudioDevice();
                _engine.RecognizeAsync(RecognizeMode.Multiple);
                _isRunning = true;
                Logger.Log("[WindowsVoice] Started using Default Audio Device.");
            }
            catch (Exception ex)
            {
                Logger.Log($"[WindowsVoice] Start Error: {ex.Message}");
            }
        }

        public void Stop()
        {
            if (!_isRunning) return;
            _engine?.RecognizeAsyncStop();
            _isRunning = false;
        }
    }
}
