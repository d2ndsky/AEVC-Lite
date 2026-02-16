using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AEVC.Core.Models;

namespace AEVC.Core.Services
{
    public class ProfileService
    {
        private readonly string _filePath;
        public AEVCProfile CurrentProfile { get; private set; }

        public ProfileService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appDir = Path.Combine(appData, "AEVC");
            if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
            
            _filePath = Path.Combine(appDir, "aevc_commands.json");
            CurrentProfile = LoadData();
        }

        private AEVCProfile LoadData()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    string json = File.ReadAllText(_filePath);
                    return JsonSerializer.Deserialize<AEVCProfile>(json) ?? new AEVCProfile();
                }
            }
            catch { }

            // Create default profile if not found
            var profile = new AEVCProfile { Name = "Default" };
            profile.Commands.Add(new VoiceCommand 
            { 
                TriggerPhrase = "test command", 
                KeySequence = new List<string>{"SPACE"}, 
                FeedbackText = "Testing system diagnostics." 
            });
            return profile;
        }

        public void Save()
        {
            try
            {
                string json = JsonSerializer.Serialize(CurrentProfile, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_filePath, json);
            }
            catch { }
        }

        public void ExportCommands(string path)
        {
            try
            {
                var serializer = new YamlDotNet.Serialization.SerializerBuilder()
                    .WithNamingConvention(YamlDotNet.Serialization.NamingConventions.PascalCaseNamingConvention.Instance)
                    .Build();

                string yaml = serializer.Serialize(CurrentProfile.Commands);
                File.WriteAllText(path, yaml);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Export error: {ex.Message}");
                throw;
            }
        }

        public void ImportCommands(string path)
        {
            try
            {
                if (!File.Exists(path)) return;

                var deserializer = new YamlDotNet.Serialization.DeserializerBuilder()
                    .WithNamingConvention(YamlDotNet.Serialization.NamingConventions.PascalCaseNamingConvention.Instance)
                    .IgnoreUnmatchedProperties()
                    .Build();

                string yaml = File.ReadAllText(path);
                var importedCommands = deserializer.Deserialize<List<VoiceCommand>>(yaml);

                if (importedCommands != null)
                {
                    foreach (var cmd in importedCommands)
                    {
                        // Ensure unique IDs for imported commands
                        cmd.Id = Guid.NewGuid();
                        CurrentProfile.Commands.Add(cmd);
                    }
                    Save();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Import error: {ex.Message}");
                throw;
            }
        }
    }
}
