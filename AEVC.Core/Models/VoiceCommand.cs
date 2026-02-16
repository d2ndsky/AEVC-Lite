using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AEVC.Core.Models
{
    public enum CommandActionType { Macro, PowerShell, OpenApp }

    public class VoiceCommand
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string TriggerPhrase { get; set; } = string.Empty;
        public CommandActionType ActionType { get; set; } = CommandActionType.Macro;
        public List<string> KeySequence { get; set; } = new();
        public string PsScript { get; set; } = string.Empty;
        public string AppPath { get; set; } = string.Empty;
        public int DelayMs { get; set; } = 0;
        public string FeedbackText { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public string? TargetProcessName { get; set; }

        private string _keySequenceBuffer;
        public string KeySequenceString
        {
            get 
            {
                if (_keySequenceBuffer == null)
                    _keySequenceBuffer = string.Join("+", KeySequence);
                return _keySequenceBuffer;
            }
            set 
            {
                var cleanKeys = value.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries)
                                     .Select(k => k.StartsWith("Vc") ? k.Substring(2) : k)
                                     .ToList();
                KeySequence = cleanKeys;
                _keySequenceBuffer = string.Join("+", KeySequence);
            }
        }
    }

    public class AEVCProfile
    {
        public string Name { get; set; } = "Default";
        public ObservableCollection<VoiceCommand> Commands { get; set; } = new();
        
        // Global Settings
        public int TtsRate { get; set; } = 1;
        public int MicDeviceIndex { get; set; } = 0;
        public float MicGain { get; set; } = 1.0f;
        public string? TargetProcessName { get; set; }
        
        // Listening Mode: 0 = Always On, 1 = Toggle Mute, 2 = Push To Talk
        public int ListeningMode { get; set; } = 0;
        public string? PushToTalkKey { get; set; }
        public string? ToggleMuteKey { get; set; }
        public int PushToTalkJoystickButton { get; set; } = -1;
        public int ToggleMuteJoystickButton { get; set; } = -1;
        public Guid? JoystickGuid { get; set; }
        
        // Voice Settings
        public bool UseNeuralVoice { get; set; } = true;
        public string? SelectedVoiceId { get; set; }
        // Application Behavior
        public bool MinimizeToTray { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
    }

    public class InstalledApp
    {
        public string Name { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public string ExeName => !string.IsNullOrEmpty(FullPath) ? System.IO.Path.GetFileName(FullPath) : string.Empty;
        public override string ToString() => Name;
    }
}
