using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using AEVC.Core.Models;
using AEVC.Core.Services;

namespace AEVC.App.ViewModels
{
    public class AEVCViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly IVoiceRecognitionService _voiceService;
        private readonly KeyboardService _keyboardService;
        private readonly TtsService _ttsService;
        private readonly ProfileService _profileService;
        private readonly JoystickInputService _joystickInputService;
        private readonly GlobalHotkeyService _hotkeyService;
        private readonly PowerShellService _psService;

        public bool IsLiteMode { get; private set; }
        public string AppVersion => IsLiteMode ? "v1.1.5 (Lite)" : "v1.1.5";
        public Visibility LiteRestrictedVisibility => IsLiteMode ? Visibility.Collapsed : Visibility.Visible;
        
        // Debug Logging
        private readonly string _logPath;
        private void Log(string txt) { try { System.IO.File.AppendAllText(_logPath, $"{DateTime.Now:HH:mm:ss} - {txt}\n"); } catch {} }

        private VoiceCommand? _selectedCommand;
        private string _lastRecognized = "Hola. Ærakon Voice Commander listo.";
        private bool _isListening;
        private bool _isMutedByToggle = false;
        private bool _isPttActive = false;
        private List<string> _availableMics = new();
        private bool _isBinding = false;

        public ObservableCollection<VoiceCommand> Commands => _profileService.CurrentProfile.Commands;

        public VoiceCommand? SelectedCommand
        {
            get => _selectedCommand;
            set 
            { 
                _selectedCommand = value; 
                IsRecordingMacro = false; // Stop recording if command changes
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(IsMacroMode));
                OnPropertyChanged(nameof(IsPsMode));
                OnPropertyChanged(nameof(IsAppMode));
                OnPropertyChanged(nameof(RecordButtonText));
            }
        }

        public bool IsMacroMode
        {
            get => SelectedCommand?.ActionType == CommandActionType.Macro;
            set 
            { 
                if (value && SelectedCommand != null) 
                {
                    SelectedCommand.ActionType = CommandActionType.Macro;
                    NotifyModeProperties();
                    Save();
                }
            }
        }

        public bool IsPsMode
        {
            get => SelectedCommand?.ActionType == CommandActionType.PowerShell;
            set 
            { 
                if (value && SelectedCommand != null) 
                {
                    SelectedCommand.ActionType = CommandActionType.PowerShell;
                    NotifyModeProperties();
                    Save();
                }
            }
        }

        public bool IsAppMode
        {
            get => SelectedCommand?.ActionType == CommandActionType.OpenApp;
            set 
            { 
                if (value && SelectedCommand != null) 
                {
                    SelectedCommand.ActionType = CommandActionType.OpenApp;
                    NotifyModeProperties();
                    Save();
                }
            }
        }

        public string LastRecognized
        {
            get => _lastRecognized;
            set { _lastRecognized = value; OnPropertyChanged(); }
        }

        private string _hearingText = "";
        public string HearingText
        {
            get => _hearingText;
            set { _hearingText = value; OnPropertyChanged(); }
        }

        public bool IsListening
        {
            get => _isListening;
            set { _isListening = value; OnPropertyChanged(); }
        }

        private int _audioLevel;
        public int AudioLevel
        {
            get => _audioLevel;
            set { _audioLevel = value; OnPropertyChanged(); }
        }

        public bool IsMutedUI => (_profileService.CurrentProfile.ListeningMode == 1 && _isMutedByToggle) || 
                                 (_profileService.CurrentProfile.ListeningMode == 2 && !_isPttActive);

        public string ListeningStatus
        {
            get
            {
                if (IsMutedUI) return "🔴 SILENCIADO (Pulsa PTT)";
                return "🟢 ESCUCHANDO...";
            }
        }

        public List<string> AvailableMics
        {
            get => _availableMics;
            set { _availableMics = value; OnPropertyChanged(); }
        }

        private List<VoiceInfo> _availableVoices = new();
        public List<VoiceInfo> AvailableVoices
        {
            get => _availableVoices;
            set { _availableVoices = value; OnPropertyChanged(); }
        }

        private ObservableCollection<InstalledApp> _installedApps = new();
        public ObservableCollection<InstalledApp> InstalledApps
        {
            get => _installedApps;
            set { _installedApps = value; OnPropertyChanged(); }
        }

        private VoiceInfo? _selectedVoice;
        public VoiceInfo? SelectedVoice
        {
            get => _selectedVoice;
            set 
            { 
                if (_selectedVoice != value && value != null)
                {
                    _selectedVoice = value;
                    OnPropertyChanged();
                    
                    _profileService.CurrentProfile.SelectedVoiceId = value.Id;
                    _ttsService.SetVoice(value.Id);
                    
                    // Sync legacy flag for UI consistency if needed
                    _profileService.CurrentProfile.UseNeuralVoice = value.Engine == "Piper";
                    OnPropertyChanged(nameof(UseNeuralVoice)); 
                    Save();
                }
            }
        }

        public bool UseNeuralVoice
        {
            get => _profileService.CurrentProfile.UseNeuralVoice;
            // Setter removed, controlled by SelectedVoice
        }

        public int TtsRate
        {
            get => _profileService.CurrentProfile.TtsRate;
            set 
            { 
                _profileService.CurrentProfile.TtsRate = value; 
                _ttsService.Rate = value;
                OnPropertyChanged(); 
                Save();
            }
        }

        public bool MinimizeToTray
        {
            get => _profileService.CurrentProfile.MinimizeToTray;
            set 
            { 
                _profileService.CurrentProfile.MinimizeToTray = value; 
                OnPropertyChanged();
                Save();
            }
        }

        public bool StartWithWindows
        {
            get => _profileService.CurrentProfile.StartWithWindows;
            set 
            { 
                _profileService.CurrentProfile.StartWithWindows = value; 
                UpdateStartupRegistry(value);
                OnPropertyChanged();
                Save();
            }
        }

        private void UpdateStartupRegistry(bool enable)
        {
            try
            {
                const string runKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey, true);
                if (key == null) return;

                string appPath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (string.IsNullOrEmpty(appPath)) return;

                if (enable)
                    key.SetValue("ÆrakonVoiceCommander", $"\"{appPath}\"");
                else
                    key.DeleteValue("ÆrakonVoiceCommander", false);
            }
            catch (Exception ex)
            {
                Log($"[Autostart] Error updating registry: {ex.Message}");
            }
        }

        public int MicDeviceIndex
        {
            get => _profileService.CurrentProfile.MicDeviceIndex;
            set 
            { 
                if (_profileService.CurrentProfile.MicDeviceIndex != value)
                {
                    _profileService.CurrentProfile.MicDeviceIndex = value; 
                    OnPropertyChanged(); 
                    RestartVoiceService();
                    Save();
                }
            }
        }

        public float MicGain
        {
            get => _profileService.CurrentProfile.MicGain;
            set
            {
                _profileService.CurrentProfile.MicGain = value;
                _voiceService.Gain = value;
                OnPropertyChanged(nameof(MicGain));
                Save();
            }
        }

        public string TargetProcessName
        {
            get => _profileService.CurrentProfile.TargetProcessName ?? "";
            set { _profileService.CurrentProfile.TargetProcessName = value; OnPropertyChanged(); Save(); }
        }

        public int ListeningMode
        {
            get => _profileService.CurrentProfile.ListeningMode;
            set { 
                _profileService.CurrentProfile.ListeningMode = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(IsMutedUI)); 
                OnPropertyChanged(nameof(ListeningStatus));
                Save(); 
            }
        }

        public string HotkeyButtonText
        {
            get
            {
                if (IsBinding) return "CANCELAR (5s)";
                var p = _profileService.CurrentProfile;
                if (p.ToggleMuteJoystickButton >= 0)
                {
                    if (p.ToggleMuteJoystickButton >= 1000)
                    {
                        var flag = (SharpDX.XInput.GamepadButtonFlags)(p.ToggleMuteJoystickButton - 1000);
                        return $"GAMEPAD: {flag}";
                    }
                    return $"JOYSTICK BTN {p.ToggleMuteJoystickButton}";
                }
                if (!string.IsNullOrEmpty(p.ToggleMuteKey)) return $"TECLA: {p.ToggleMuteKey}";
                return "SIN ASIGNAR";
            }
        }

        public AEVCViewModel()
        {
            // Detect Lite Mode
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            IsLiteMode = File.Exists(Path.Combine(baseDir, "lite.flag"));

            _profileService = new ProfileService();
            _keyboardService = new KeyboardService();
            _ttsService = new TtsService();
            _joystickInputService = new JoystickInputService();
            _hotkeyService = new GlobalHotkeyService();
            _psService = new PowerShellService();

            // Select Voice Engine
            string modelPath = Path.Combine(baseDir, "model");
            if (!IsLiteMode && Directory.Exists(modelPath))
            {
                _voiceService = new VoskVoiceService();
            }
            else
            {
                _voiceService = new WindowsVoiceService();
            }
            _voiceService.Initialize(modelPath);

            _availableMics = VoskVoiceService.GetInputDevices();
            _voiceService.Gain = _profileService.CurrentProfile.MicGain;
            _ttsService.Rate = TtsRate;
            
            // Load Voices
            AvailableVoices = _ttsService.GetAvailableVoices();
            var savedId = _profileService.CurrentProfile.SelectedVoiceId;
            
            if (!string.IsNullOrEmpty(savedId))
            {
                SelectedVoice = AvailableVoices.FirstOrDefault(v => v.Id == savedId) ?? AvailableVoices.FirstOrDefault();
            }
            else
            {
                 // Default logic if no saved voice
                 SelectedVoice = AvailableVoices.FirstOrDefault(v => v.Engine == "Piper") ?? AvailableVoices.FirstOrDefault();
            }

            _voiceService.OnPhraseRecognized += (s, phrase) =>
            {
                if (!IsMutedUI)
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() => {
                        HearingText = phrase; // Lock final text
                        LastRecognized = phrase;
                        ProcessCommand(phrase);
                        
                        // Clear hearing text after short delay? 
                        // Or just leave it. Leaving it is better feedback.
                    });
                }
            };
            
            _voiceService.OnPartialPhraseRecognized += (s, phrase) =>
            {
                if (!IsMutedUI)
                {
                     System.Windows.Application.Current.Dispatcher.Invoke(() => {
                        HearingText = phrase + "...";
                    });
                }
            };

            _voiceService.OnAudioLevelChanged += (s, level) => {
                 System.Windows.Application.Current.Dispatcher.Invoke(() => AudioLevel = level);
            };

            // Joystick RELEASE Handler (PTT)
            _joystickInputService.OnButtonReleased += (s, btn) =>
            {
                if (_isBinding) return;
                HandleInputTrigger(btn.ToString(), false, true);
            };

            // Joystick PRESS Handler (Debug + Actions)
            _joystickInputService.OnButtonPressed += (s, btn) =>
            {
                 if (_isBinding) return; 
                 
                  System.Windows.Application.Current.Dispatcher.Invoke(() => {
                      var devName = _joystickInputService.LastTriggeredDeviceName ?? "Dispositivo Genérico";
                      if (devName.Length > 20) devName = devName.Substring(0, 20) + "..";
                      
                      var msg = $"[DEBUG] BTN {btn} @ {devName}";
                      LastRecognized = msg;
                      HearingText = msg; 
                  });

                 HandleInputTrigger(btn.ToString(), true, true);
            };
            _hotkeyService.OnKeyPressed += (s, key) =>
            {
                if (_isBinding) return;
                
                if (IsRecordingMacro && SelectedCommand != null)
                {
                     // Append key to macro
                      System.Windows.Application.Current.Dispatcher.Invoke(() => {
                          string cleanKey = key.StartsWith("Vc") ? key.Substring(2) : key;
                          
                          var current = SelectedCommand.KeySequenceString;
                          if (string.IsNullOrEmpty(current)) SelectedCommand.KeySequenceString = cleanKey;
                          else SelectedCommand.KeySequenceString += "+" + cleanKey;
                          
                          OnPropertyChanged(nameof(SelectedCommand)); 
                      });
                     return;
                }

                HandleInputTrigger(key, true, false);
            };
            _hotkeyService.OnKeyReleased += (s, key) =>
            {
                if (_isBinding) return;
                if (IsRecordingMacro) return; // Ignore releases during macro rec
                HandleInputTrigger(key, false, false);
            };

            try {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string logDir = System.IO.Path.Combine(appData, "AEVC", "logs");
                if (!System.IO.Directory.Exists(logDir)) System.IO.Directory.CreateDirectory(logDir);
                _logPath = System.IO.Path.Combine(logDir, "aevc_app.log");
            } catch { _logPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "aevc_app_fallback.log"); }

            Log("=== APP STARTUP (CTOR) ===");

            try {
                InitializeVoice();
                Log("Voice Process initialized.");
            } catch (Exception ex) { Log($"ERROR INIT VOICE: {ex.Message}"); }

            try {
                Log("Initializing Joystick Service...");
                _joystickInputService.Initialize(_profileService.CurrentProfile.JoystickGuid);
                _joystickInputService.Start();
                Log("Joystick Service started.");
            } catch (Exception ex) { 
                Log($"CRASH IN JOYSTICK INIT: {ex.ToString()}"); 
            }

            _hotkeyService.Start();

            // Startup Device Audit
            ListDevicesToUi();
            ScanInstalledApps();
        }

        private async void ListDevicesToUi()
        {
            // Log method is now class-level

            try
            {
                Log("=== DIAGNOSTICO INICIADO ===");
                HearingText = "⏳ BUSCANDO DISPOSITIVOS (Ver log en AppData)...";
                LastRecognized = "Analizando...";
                
                await Task.Delay(200);

                // 1. Audio Check
                Log("Chequeando Audio...");
                var audioMsg = $"🎤 Mic Index: {MicDeviceIndex} (Total: {AvailableMics.Count})";
                Log(audioMsg);
                
                // 2. Joystick Check (Async/Safe)
                var joyMsg = await Task.Run(() => 
                {
                    try 
                    {
                        var list = _joystickInputService.GetAvailableJoysticks();
                        
                        if (list.Count == 0) return "⚠️ NINGÚN JOYSTICK DETECTADO";
                        
                        var sb = new System.Text.StringBuilder();
                        foreach(var j in list)
                        {
                            sb.AppendLine($"🕹️ {j.ProductName}");
                        }
                        return sb.ToString();
                    }
                    catch (Exception ex)
                    {
                        Log($"ERROR EN JOYSTICK WORKER: {ex.Message}");
                        return $"❌ ERROR JOYSTICK: {ex.Message}";
                    }
                });

                // Final Update
                HearingText = $"DIAGNÓSTICO:\n{audioMsg}\n\n{joyMsg}";
                LastRecognized = "Diagnóstico finalizado.";
                Log("=== DIAGNOSTICO FIN ===");
            }
            catch (Exception ex)
            {
                Log($"CRASH TOTAL: {ex.Message}");
                HearingText = $"❌ CRASH TOTAL:\n{ex.Message}";
                LastRecognized = "Error crítico.";
            }
        }

        private void HandleInputTrigger(string inputId, bool isPressed, bool isJoystick)
        {
            var p = _profileService.CurrentProfile;
            bool matches = false;

            if (isJoystick)
            {
                if (int.TryParse(inputId, out int btn))
                    matches = btn == p.ToggleMuteJoystickButton;
            }
            else
            {
                matches = inputId.Equals(p.ToggleMuteKey, StringComparison.OrdinalIgnoreCase);
            }

            if (!matches) return;

            System.Windows.Application.Current.Dispatcher.Invoke(() => 
            {
                if (p.ListeningMode == 1) // Toggle Mute
                {
                    if (isPressed)
                    {
                        _isMutedByToggle = !_isMutedByToggle;
                        OnPropertyChanged(nameof(IsMutedUI));
                    }
                }
                else if (p.ListeningMode == 2) // Push to Talk
                {
                    _pttDelayCts?.Cancel();
                    
                    if (isPressed)
                    {
                        _isPttActive = true;
                        OnPropertyChanged(nameof(IsMutedUI));
                        Log("PTT Active");
                    }
                    else
                    {
                        // Release delay
                        _pttDelayCts = new System.Threading.CancellationTokenSource();
                        _ = Task.Run(async () => 
                        {
                            var token = _pttDelayCts.Token;
                            try {
                                await Task.Delay(500, token);
                                if (!token.IsCancellationRequested)
                                {
                                    System.Windows.Application.Current.Dispatcher.Invoke(() => {
                                        _isPttActive = false;
                                        OnPropertyChanged(nameof(IsMutedUI));
                                        OnPropertyChanged(nameof(ListeningStatus));
                                        Log("PTT Inactive (Delayed Release)");
                                    });
                                }
                            } catch {}
                        });
                    }
                }
                
                OnPropertyChanged(nameof(IsMutedUI));
                OnPropertyChanged(nameof(ListeningStatus));
            });
        }

        private System.Threading.CancellationTokenSource? _pttDelayCts;

        // Lock object to prevent race conditions during binding
        private object _bindingLock = new object();
        private bool _inputCaptured = false;
        private DateTime _bindingStartTime;
        private EventHandler<int>? _activeJoyHandler;
        private EventHandler<string>? _activeKeyHandler;

        public bool IsBinding
        {
            get => _isBinding;
            set { _isBinding = value; OnPropertyChanged(); OnPropertyChanged(nameof(HotkeyButtonText)); }
        }

        public async void BindHotkey()
        {
            if (_isBinding) 
            {
                CancelBinding(); 
                return;
            }

            IsBinding = true;
            _inputCaptured = false;
            _bindingStartTime = DateTime.Now;
            LastRecognized = "PULSA AHORA (5s)...";
            
            // Unlock all joysticks temporarily to detect any device
            _joystickInputService.Initialize(null);
            _joystickInputService.Start();
            
            // Joystick Handler
            _activeJoyHandler = (s, btn) =>
            {
                // Increase guard to 1s to ignore initial bounce or ghost triggers
                if ((DateTime.Now - _bindingStartTime).TotalMilliseconds < 1000) return; 

                lock (_bindingLock)
                {
                    if (_inputCaptured) return;
                    _inputCaptured = true;
                }

                System.Windows.Application.Current.Dispatcher.Invoke(() => {
                    var triggerGuid = _joystickInputService.LastTriggeredDeviceGuid;
                    var triggerName = _joystickInputService.LastTriggeredDeviceName;

                    Log($"CAPTURA BINDING: Botón {btn} desde {triggerName} ({triggerGuid})");

                    _profileService.CurrentProfile.ToggleMuteJoystickButton = btn;
                    _profileService.CurrentProfile.ToggleMuteKey = null;
                    _profileService.CurrentProfile.JoystickGuid = triggerGuid;
                    
                    // Force UI Refresh
                    OnPropertyChanged(nameof(HotkeyButtonText));
                    
                    LastRecognized = $"ASIGNADO: BOTÓN {btn}";
                    
                    // Finalize Service after state update
                    _joystickInputService.Initialize(triggerGuid);
                    _joystickInputService.Start();
                    
                    FinishBinding();
                });
            };

            // Keyboard Handler
            _activeKeyHandler = (s, key) =>
            {
                if ((DateTime.Now - _bindingStartTime).TotalMilliseconds < 200) return;
                if (key == "VcEnter" || key == "VcLeftShift" || key == "VcLeftControl") return; 

                lock (_bindingLock)
                {
                    if (_inputCaptured) return;
                    _inputCaptured = true;
                }
                System.Windows.Application.Current.Dispatcher.Invoke(() => {
                    _profileService.CurrentProfile.ToggleMuteKey = key;
                    _profileService.CurrentProfile.ToggleMuteJoystickButton = -1;
                    _profileService.CurrentProfile.JoystickGuid = null;
                    FinishBinding();
                });
            };

            _joystickInputService.OnButtonPressed += _activeJoyHandler;
            _hotkeyService.OnKeyPressed += _activeKeyHandler;

            // Timeout
            try {
                await Task.Delay(5000);
                if (IsBinding && !_inputCaptured)
                {
                     CancelBinding();
                     LastRecognized = "Tiempo agotado.";
                }
            } catch {}
        }

        public void CancelBinding()
        {
            if (!_isBinding) return;
            FinishBinding();
            LastRecognized = "Asignación cancelada.";
        }

        private void FinishBinding()
        {
            IsBinding = false; 

            if (_activeJoyHandler != null) 
            {
                _joystickInputService.OnButtonPressed -= _activeJoyHandler;
                _activeJoyHandler = null;
            }
            if (_activeKeyHandler != null) 
            {
                _hotkeyService.OnKeyPressed -= _activeKeyHandler;
                _activeKeyHandler = null;
            }
            
            OnPropertyChanged(nameof(HotkeyButtonText));
            
            // Show what was bound if valid
            var p = _profileService.CurrentProfile;
            if (p.ToggleMuteJoystickButton >= 0)
                LastRecognized = $"Botón {p.ToggleMuteJoystickButton} asignado.";
            else if (!string.IsNullOrEmpty(p.ToggleMuteKey))
                LastRecognized = $"Tecla {p.ToggleMuteKey} asignada.";
            
            Save();
        }

        private async void InitializeVoice()
        {
            string modelPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "model");
            if (!System.IO.Directory.Exists(modelPath))
            {
                Log("❌ ERROR: Carpeta 'model' no encontrada.");
                HearingText = "❌ ERROR: Falta carpeta 'model'.\nDescarga 'vosk-model-small-es-0.42' de alphacephei.com/vosk/models y renombra su carpeta interna como 'model' en el directorio del programa.";
                return;
            }

            LastRecognized = "Cargando motor de voz...";
            
            bool success = await Task.Run(() => _voiceService.Initialize(modelPath));
            
            if (success)
            {
                _voiceService.Start(MicDeviceIndex);
                IsListening = true;
                Log("Voice Process initialized.");
                LastRecognized = "Listo para escuchar.";
            }
            else
            {
                Log("❌ ERROR: No se pudo inicializar Vosk.");
                LastRecognized = "Error al cargar motor de voz.";
            }
        }

        private record CommandMatch(bool IsMatch, string? Argument = null);

        private async void RestartVoiceService()
        {
            _voiceService.Stop();
            IsListening = false;
            await Task.Delay(500); // Small grace period
            InitializeVoice();
        }

        private async void ProcessCommand(string phrase)
        {
            if (IsMutedUI) return;

            // Find the first command that matches (handling wildcards)
            VoiceCommand? matchedCommand = null;
            string? capturedArg = null;

            foreach (var cmd in Commands.Where(c => c.IsEnabled))
            {
                var match = MatchCommandDetail(cmd.TriggerPhrase, phrase);
                if (match.IsMatch)
                {
                    matchedCommand = cmd;
                    capturedArg = match.Argument;
                    break;
                }
            }

            if (matchedCommand != null)
            {
                if (!string.IsNullOrEmpty(matchedCommand.FeedbackText))
                    _ttsService.Speak(matchedCommand.FeedbackText);

                if (matchedCommand.DelayMs > 0)
                    await Task.Delay(matchedCommand.DelayMs);

                if (matchedCommand.ActionType == CommandActionType.Macro)
                {
                    string target = !string.IsNullOrEmpty(matchedCommand.TargetProcessName) 
                                    ? matchedCommand.TargetProcessName 
                                    : TargetProcessName;
                    _keyboardService.SendKeys(matchedCommand.KeySequence, target);
                }
                else if (matchedCommand.ActionType == CommandActionType.PowerShell)
                {
                    if (IsLiteMode)
                    {
                        Log("[Lite] Script bloqueado.");
                        _ttsService.Speak("La versión Lite no permite ejecutar scripts.");
                    }
                    else
                    {
                        var result = await _psService.ExecuteScriptAsync(matchedCommand.PsScript, capturedArg);
                        if (result.Success)
                            _ttsService.Speak("Script ejecutado con éxito.");
                        else
                            _ttsService.Speak("Error al ejecutar el script.");
                    }
                }
                else if (matchedCommand.ActionType == CommandActionType.OpenApp)
                {
                    if (IsLiteMode)
                    {
                        Log("[Lite] Apertura bloqueada.");
                        _ttsService.Speak("La versión Lite no permite abrir aplicaciones.");
                    }
                    else if (!string.IsNullOrEmpty(matchedCommand.AppPath) && System.IO.File.Exists(matchedCommand.AppPath))
                    {
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(matchedCommand.AppPath) { UseShellExecute = true }); }
                        catch (Exception ex) { Log($"[App] Error launching: {ex.Message}"); }
                    }
                }
            }
        }

        private CommandMatch MatchCommandDetail(string triggerPatterns, string phrase)
        {
            var patterns = triggerPatterns.Split(new[] { '|', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var pattern in patterns)
            {
                string p = pattern.Trim();
                
                // 1. Wildcard matching (e.g. "busca *")
                if (p.Contains("*"))
                {
                    // Create regex: replace * with a capturing group (.*?)
                    string regexStr = "^" + Regex.Escape(p).Replace("\\*", "(.*?)") + "$";
                    var match = Regex.Match(phrase, regexStr, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        return new CommandMatch(true, match.Groups[1].Value.Trim());
                    }
                }

                // 2. Choice matching (e.g. "[encender/apagar] luces")
                if (p.Contains('[') && p.Contains(']'))
                {
                    string regexPattern = Regex.Replace(p, @"\[(.*?)\]", match =>
                    {
                        var options = match.Groups[1].Value.Split(new[] { '/', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        return "(" + string.Join("|", options.Select(o => Regex.Escape(o.Trim()))) + ")";
                    });
                    if (Regex.IsMatch(phrase, @"\b" + regexPattern + @"\b", RegexOptions.IgnoreCase))
                        return new CommandMatch(true);
                }

                // 3. Simple contains
                if (phrase.Contains(p, StringComparison.OrdinalIgnoreCase))
                    return new CommandMatch(true);
            }
            return new CommandMatch(false);
        }

        private bool MatchCommand(string triggerPatterns, string phrase) 
            => MatchCommandDetail(triggerPatterns, phrase).IsMatch;

        public void ForceRefreshSelectedCommand() => OnPropertyChanged(nameof(SelectedCommand));

        public void ExportCommands(string path) => _profileService.ExportCommands(path);
        public void ImportCommands(string path) => _profileService.ImportCommands(path);

        public void BrowseProcess(bool isGlobal)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Ejecutables (*.exe)|*.exe|Todos los archivos (*.*)|*.*",
                Title = "Seleccionar Proceso Objetivo"
            };

            if (dialog.ShowDialog() == true)
            {
                string fileName = System.IO.Path.GetFileName(dialog.FileName);
                if (isGlobal)
                {
                    TargetProcessName = fileName;
                }
                else if (SelectedCommand != null)
                {
                    SelectedCommand.TargetProcessName = fileName;
                    OnPropertyChanged(nameof(SelectedCommand));
                }
            }
        }

        private void ScanInstalledApps()
        {
            Task.Run(() =>
            {
                var apps = new List<InstalledApp>();
                string[] keys = {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };

                // Local Machine
                foreach (var keyPath in keys)
                {
                    using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(keyPath);
                    if (key != null) ScanRegistryKey(key, apps);
                }

                // Current User
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                {
                    if (key != null) ScanRegistryKey(key, apps);
                }

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    InstalledApps.Clear();
                    foreach (var app in apps.OrderBy(a => a.Name))
                    {
                        InstalledApps.Add(app);
                    }
                });
            });
        }

        private void ScanRegistryKey(Microsoft.Win32.RegistryKey root, List<InstalledApp> apps)
        {
            foreach (var subkeyName in root.GetSubKeyNames())
            {
                using var subkey = root.OpenSubKey(subkeyName);
                if (subkey == null) continue;

                string name = subkey.GetValue("DisplayName") as string ?? "";
                if (string.IsNullOrEmpty(name)) continue;

                string installLocation = subkey.GetValue("InstallLocation") as string ?? "";
                string displayIcon = subkey.GetValue("DisplayIcon") as string ?? "";

                string path = "";
                if (!string.IsNullOrEmpty(displayIcon))
                {
                    // Clean display icon (sometimes it has ",0" or is quoted)
                    path = displayIcon.Split(',')[0].Trim('\"');
                    if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        path = ""; // Not a direct exe
                    }
                }

                if (string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(installLocation))
                {
                    // Try to find an exe in the install location if displayIcon failed
                    try
                    {
                        if (System.IO.Directory.Exists(installLocation))
                        {
                            var exes = System.IO.Directory.GetFiles(installLocation, "*.exe", System.IO.SearchOption.TopDirectoryOnly);
                            if (exes.Length > 0) path = exes[0];
                        }
                    } catch { }
                }

                if (!string.IsNullOrEmpty(path))
                {
                    apps.Add(new InstalledApp { Name = name, FullPath = path });
                }
            }
        }

        public void AddCommand()
        {
            var cmd = new VoiceCommand { TriggerPhrase = "nueva frase" };
            Commands.Add(cmd);
            SelectedCommand = cmd;
        }

        private bool _isRecordingMacro;
        public bool IsRecordingMacro
        {
            get => _isRecordingMacro;
            set 
            { 
                _isRecordingMacro = value; 
                OnPropertyChanged();
                OnPropertyChanged(nameof(RecordButtonText));
            }
        }

        public string RecordButtonText => IsRecordingMacro ? "⏹ DETENER" : "🔴 GRABAR";

        public void ToggleMacroRecording()
        {
            if (SelectedCommand == null) return;
            
            IsRecordingMacro = !IsRecordingMacro;

            if (IsRecordingMacro)
            {
                // Clear existing macro to start fresh as requested
                SelectedCommand.KeySequenceString = string.Empty;
                LastRecognized = "GRABANDO MACRO...";
            }
            else
            {
                LastRecognized = "Macro guardada.";
                Save();
            }
        }

        public void DeleteCommand()
        {
            if (SelectedCommand != null)
            {
                Commands.Remove(SelectedCommand);
                SelectedCommand = null;
            }
        }

        public void ToggleMute()
        {
             if (_profileService.CurrentProfile.ListeningMode == 1)
             {
                 _isMutedByToggle = !_isMutedByToggle;
                OnPropertyChanged(nameof(IsMutedUI));
                OnPropertyChanged(nameof(ListeningStatus));
                 _ttsService.Speak(_isMutedByToggle ? "Micrófono silenciado" : "Micrófono activo");
             }
        }

        public void Save() 
        {
             _profileService.Save();
             LastRecognized = "Perfil guardado.";
        }

        public void Dispose()
        {
            _voiceService?.Stop();
            _joystickInputService?.Stop();
            _joystickInputService?.Dispose();
            _hotkeyService?.Stop();
            _hotkeyService?.Dispose();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private void NotifyModeProperties()
        {
            OnPropertyChanged(nameof(IsMacroMode));
            OnPropertyChanged(nameof(IsPsMode));
            OnPropertyChanged(nameof(IsAppMode));
        }
    }
}
