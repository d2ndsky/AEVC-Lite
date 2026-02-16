using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.SpeechSynthesis;
using Windows.Media.Playback;
using Windows.Media.Core;
using System.Collections.Generic;

namespace AEVC.Core.Services
{
    public class TtsService
    {
        private SpeechSynthesizer _synthesizer;
        private MediaPlayer _player;
        private PiperService _piperService;
        private double _rate = 1.0;
        private static readonly System.Threading.SemaphoreSlim _speakLock = new System.Threading.SemaphoreSlim(1, 1);
        private int _pid = System.Diagnostics.Process.GetCurrentProcess().Id;
        
        public bool UseNeuralVoice { get; set; } = true;

        public int Rate
        {
            get => (int)((_rate - 1.0) * 10);
            set 
            { 
                _rate = 1.0 + (value / 10.0);
                if (_rate < 0.5) _rate = 0.5;
                _piperService?.SetRate(value); // Update Piper Rate
            }
        }

        public TtsService()
        {
            try
            {
                _piperService = new PiperService(); // Initialize Piper
                _synthesizer = new SpeechSynthesizer();
                _player = new MediaPlayer();
                
                // Set best Spanish voice
                var bestVoice = SpeechSynthesizer.AllVoices
                    .FirstOrDefault(v => v.Language.Contains("es-ES", StringComparison.OrdinalIgnoreCase))
                    ?? SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language.Contains("es", StringComparison.OrdinalIgnoreCase));

                if (bestVoice != null)
                {
                    _synthesizer.Voice = bestVoice;
                }
                
                Logger.Log($"[TTS] Instance Created. PID: {_pid}, Hash: {GetHashCode()}");
            }
            catch (Exception ex)
            {
                Logger.Log($"[TTS] EXCEPTION during init: {ex.Message}");
            }
        }

        public string CurrentVoiceId { get; private set; }

        public List<Models.VoiceInfo> GetAvailableVoices()
        {
            var list = new List<Models.VoiceInfo>();

            // 1. Piper Voices
            if (_piperService != null)
            {
                list.AddRange(_piperService.GetAvailableVoices());
            }

            // 2. Windows Voices
            var winVoices = SpeechSynthesizer.AllVoices;
            foreach (var v in winVoices)
            {
                list.Add(new Models.VoiceInfo
                {
                    Id = "winrt:" + v.Id,
                    Name = v.DisplayName,
                    Engine = "Windows",
                    Language = v.Language,
                    Tag = v
                });
            }

            return list;
        }

        public void SetVoice(string voiceId)
        {
            CurrentVoiceId = voiceId;
            if (string.IsNullOrEmpty(voiceId)) return;

            if (voiceId.StartsWith("piper:"))
            {
                UseNeuralVoice = true;
                var voices = _piperService.GetAvailableVoices();
                var selected = voices.FirstOrDefault(v => v.Id == voiceId);
                if (selected != null)
                {
                    _piperService.SetModel(selected.Tag as string);
                }
            }
            else if (voiceId.StartsWith("winrt:"))
            {
                UseNeuralVoice = false;
                var winId = voiceId.Substring(6); // Remove prefix
                var voice = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Id == winId);
                if (voice != null)
                {
                    _synthesizer.Voice = voice;
                }
            }
        }

        public void Stop()
        {
            try
            {
                _player?.Pause();
                _piperService?.Stop();
            }
            catch { }
        }

        public async void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            
            await _speakLock.WaitAsync();
            try 
            {
                Stop(); // Always stop previous speech before a new one
                
                // Extra safety: check if we REALLY should be using Piper
                bool actuallyUsePiper = UseNeuralVoice && _piperService != null && _piperService.IsAvailable;

                if (actuallyUsePiper)
                {
                    Logger.Log($"[TTS][PID:{_pid}] Sequence PIPER: {text}");
                    await _piperService.SpeakAsync(text);
                }
                else
                {
                    Logger.Log($"[TTS][PID:{_pid}] Sequence WINDOWS: {text}");
                    var stream = await _synthesizer.SynthesizeTextToStreamAsync(text);
                    _player.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
                    _player.PlaybackSession.PlaybackRate = _rate;
                    _player.Play();
                }
            }
            catch (Exception ex) 
            { 
                Logger.Log($"[TTS] PLAYBACK ERROR: {ex.Message}");
            }
            finally
            {
                _speakLock.Release();
            }
        }
    }
}
