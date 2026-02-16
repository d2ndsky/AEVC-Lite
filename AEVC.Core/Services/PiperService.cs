using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;

namespace AEVC.Core.Services
{
    public class PiperService
    {
        private string _piperExePath;
        private string _modelPath;
        private WaveOutEvent _waveOut;

        public void SetModel(string modelPath)
        {
            _modelPath = modelPath;
        }

        public bool IsAvailable 
        {
            get 
            {
                var exeExists = File.Exists(_piperExePath);
                return exeExists;
            }
        }

        public System.Collections.Generic.List<Models.VoiceInfo> GetAvailableVoices()
        {
            var list = new System.Collections.Generic.List<Models.VoiceInfo>();
            var voicesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "piper", "voices");

            if (!Directory.Exists(voicesDir)) return list;

            var onnxFiles = Directory.GetFiles(voicesDir, "*.onnx");
            foreach (var file in onnxFiles)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                list.Add(new Models.VoiceInfo
                {
                    Id = "piper:" + name,
                    Name = name,
                    Engine = "Piper",
                    Language = name.Contains("es_ES") ? "es-ES" : "es-MX",
                    Tag = file
                });
            }
            return list;
        }

        private float _lengthScale = 1.0f;

        public void SetRate(int rate)
        {
            // Rate is -10 to 10. 
            // 0 -> 1.0
            // 10 -> 0.8 (Faster, but safe)
            // -10 -> 1.25 (Slower)
            
            if (rate == 0) _lengthScale = 1.0f;
            else if (rate > 0) _lengthScale = 1.0f - (rate * 0.02f); // Max speed = 0.8
            else _lengthScale = 1.0f + (Math.Abs(rate) * 0.025f); // Min speed = 1.25
            
            // Safety clamps
            if (_lengthScale < 0.5f) _lengthScale = 0.5f;
            if (_lengthScale > 2.0f) _lengthScale = 2.0f;
        }

        public PiperService()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _piperExePath = Path.Combine(baseDir, "piper", "piper.exe");
            
            // Prefer High Quality Male (CarlFM) -> Fallback to Sharvard
            var carlfm = Path.Combine(baseDir, "piper", "voices", "es_ES-carlfm-high.onnx");
            var sharvard = Path.Combine(baseDir, "piper", "voices", "es_ES-sharvard-medium.onnx");
            
            if (File.Exists(carlfm))
            {
                _modelPath = carlfm;
            }
            else if (File.Exists(sharvard))
            {
                _modelPath = sharvard;
            }
            else
            {
                _modelPath = sharvard;
            }
        }

        public async Task SpeakAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (!IsAvailable) 
            {
                Logger.Log("[Piper] Not available. Skipping.");
                return;
            }

            try
            {
                // Stop previous playback
                if (_waveOut != null)
                {
                    _waveOut.Stop();
                    _waveOut.Dispose();
                    _waveOut = null;
                }

                await Task.Run(async () => 
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = _piperExePath,
                        Arguments = $"--model \"{_modelPath}\" --output_raw --length_scale {_lengthScale.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}",
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        WorkingDirectory = Path.GetDirectoryName(_piperExePath)
                    };

                    Logger.Log($"[Piper] Executing: {psi.FileName} {psi.Arguments}");
                    Logger.Log($"[Piper] WorkDir: {psi.WorkingDirectory}");

                    using (var process = new Process { StartInfo = psi })
                    {
                        process.Start();

                        // Start reading stderr in background to avoid deadlock
                        var errorPeekTask = Task.Run(() => process.StandardError.ReadToEnd());

                        // Write text to stdin
                        using (var stdin = process.StandardInput)
                        {
                            stdin.WriteLine(text);
                            stdin.Flush();
                        }

                        // Read raw PCM
                        using (var ms = new MemoryStream())
                        {
                            process.StandardOutput.BaseStream.CopyTo(ms);
                            var buffer = ms.ToArray();
                            
                            process.WaitForExit(3000);
                            var errorOutput = await errorPeekTask;

                            if (!string.IsNullOrEmpty(errorOutput))
                                Logger.Log($"[Piper] Stderr: {errorOutput.Trim()}");

                            if (buffer.Length == 0)
                            {
                                Logger.Log("[Piper] ERROR: No audio data received from process.");
                                return;
                            }

                            Logger.Log($"[Piper] Success: Received {buffer.Length} bytes of raw audio.");
                            PlayBuffer(buffer);
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.Log($"[Piper] CRITICAL EXCEPTION: {ex.Message}\n{ex.StackTrace}");
            }
        }
    
        private void PlayBuffer(byte[] buffer)
        {
             try
             {
                 if (_waveOut != null) 
                 { 
                     _waveOut.Stop(); 
                     _waveOut.Dispose(); 
                     _waveOut = null; 
                 }
                 
                 // Create a new MemoryStream that stays alive as long as RawSourceWaveStream needs it
                 // RawSourceWaveStream does NOT dispose the source stream by default unless we tell it to?
                 // Actually, we just need to make sure the stream is open when we init.
                 
                 var ms = new MemoryStream(buffer);
                 var rs = new RawSourceWaveStream(ms, new WaveFormat(22050, 16, 1));
                 
                 _waveOut = new WaveOutEvent();
                 _waveOut.Init(rs);
                 _waveOut.Play();
                 
                 // We don't dispose 'ms' or 'rs' here. They will be GC'd when _waveOut is disposed and releases reference?
                 // No, WaveOutEvent holds reference to IWaveProvider (rs). rs holds ms.
                 // So as long as _waveOut is alive, ms is alive.
             }
             catch(Exception ex)
             {
                 Logger.Log($"[Piper] Playback Error: {ex.Message}");
             }
        }
        public void Stop()
        {
            try
            {
                if (_waveOut != null)
                {
                    _waveOut.Stop();
                    _waveOut.Dispose();
                    _waveOut = null;
                }
            }
            catch { }
        }
    }
}
