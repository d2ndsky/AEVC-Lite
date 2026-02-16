using System;

namespace AEVC.Core.Models
{
    public class VoiceInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Engine { get; set; } // "Windows" or "Piper"
        public string Language { get; set; }
        
        public string DisplayName => $"[{Engine}] {Name}";
        
        // Extra data for internal use
        public object Tag { get; set; }
    }
}
