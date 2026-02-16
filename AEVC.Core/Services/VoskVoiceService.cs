using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Vosk;
using NAudio.Wave;

namespace AEVC.Core.Services
{
    public class VoskVoiceService : IVoiceRecognitionService
    {
        private Model? _model;
        private VoskRecognizer? _recognizer;
        private WaveInEvent? _waveIn;
        private bool _isRunning;

        public event EventHandler<string>? OnPhraseRecognized;
        public event EventHandler<string>? OnPartialPhraseRecognized;
        public event EventHandler<int>? OnAudioLevelChanged;

        public bool Initialize(string modelPath)
        {
            if (!Directory.Exists(modelPath)) return false;

            try
            {
                _model = new Model(modelPath);
                // Creating a recognizer for 16kHz
                _recognizer = new VoskRecognizer(_model, 16000.0f);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static List<string> GetInputDevices()
        {
            var devices = new List<string>();
            for (int n = 0; n < WaveInEvent.DeviceCount; n++)
            {
                var caps = WaveInEvent.GetCapabilities(n);
                devices.Add(caps.ProductName);
            }
            return devices;
        }

        public float Gain { get; set; } = 1.0f;
        
        public void Start(int deviceIndex = 0)
        {
            if (_recognizer == null || _isRunning) return;

            try 
            {
                _isRunning = true;
                
                var caps = WaveInEvent.GetCapabilities(deviceIndex);

                _waveIn = new WaveInEvent
                {
                    DeviceNumber = deviceIndex,
                    WaveFormat = new WaveFormat(16000, 1),
                    BufferMilliseconds = 50 
                };
                
                _waveIn.DataAvailable += (s, e) =>
                {
                    // Apply Gain to the buffer before anything else
                    if (Gain != 1.0f)
                    {
                        for (int i = 0; i < e.BytesRecorded; i += 2)
                        {
                            short sample = (short)((e.Buffer[i + 1] << 8) | e.Buffer[i]);
                            int amplified = (int)(sample * Gain);
                            
                            // Clipping protection
                            if (amplified > 32767) amplified = 32767;
                            else if (amplified < -32768) amplified = -32768;
                            
                            short finalSample = (short)amplified;
                            e.Buffer[i] = (byte)(finalSample & 0xFF);
                            e.Buffer[i + 1] = (byte)((finalSample >> 8) & 0xFF);
                        }
                    }

                    // Calculate RMS level for visual feedback
                    if (e.BytesRecorded > 0)
                    {
                        double sum = 0;
                        for (int i = 0; i < e.BytesRecorded; i += 2)
                        {
                            short sample = (short)((e.Buffer[i + 1] << 8) | e.Buffer[i]);
                            double val = sample / 32768.0;
                            sum += (val * val);
                        }
                        double rms = Math.Sqrt(sum / (e.BytesRecorded / 2));
                        // Scale for visibility
                        int level = (int)(rms * 500); 
                        if (level > 100) level = 100;
                        
                        OnAudioLevelChanged?.Invoke(this, level);
                    }

                    if (_recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
                    {
                        var result = _recognizer.Result();
                        ProcessResult(result);
                    }
                    else
                    {
                        var partial = _recognizer.PartialResult();
                        ProcessPartialResult(partial);
                    }
                };

                _waveIn.RecordingStopped += (s, e) => {
                     Logger.Log($"[VoiceService] Recording Stopped. Error: {e.Exception?.Message}");
                     _isRunning = false;
                };

                _waveIn.StartRecording();
            }
            catch (Exception ex)
            {
                Logger.Log($"[VoiceService] Start Error: {ex.Message}");
                _isRunning = false;
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _waveIn?.StopRecording();
            _waveIn?.Dispose();
        }

        private void ProcessResult(string jsonResult)
        {
            // Simple parsing of Vosk JSON result: {"text": "hello world"}
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(jsonResult);
                if (doc.RootElement.TryGetProperty("text", out var prop))
                {
                    string text = prop.GetString() ?? "";
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        OnPhraseRecognized?.Invoke(this, text);
                    }
                }
            }
            catch { }
        }

        private void ProcessPartialResult(string jsonResult)
        {
             // Vosk Partial: {"partial": "hello wo"}
             try
             {
                 using var doc = System.Text.Json.JsonDocument.Parse(jsonResult);
                 if (doc.RootElement.TryGetProperty("partial", out var prop))
                 {
                     string text = prop.GetString() ?? "";
                     // Only fire if there is actual content
                     if (!string.IsNullOrWhiteSpace(text))
                     {
                         OnPartialPhraseRecognized?.Invoke(this, text);
                     }
                 }
             }
             catch { }
        }
    }
}
