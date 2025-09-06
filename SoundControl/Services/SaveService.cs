using SoundControl.Abstractions;
using SoundControl.Models;
using System;
using System.IO;
using System.Text.Json;

namespace SoundControl.Services
{
    public class SaveService : ISaveService
    {
        private string ProfilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
            "SoundControl",
            "soundcontrol_profile.json");

        public SaveService() 
        {
            if (!Directory.Exists(ProfilePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
            }
        }

        public void SaveProfile(SoundControlProfile profile)
        {
            var content = JsonSerializer.Serialize(profile, new JsonSerializerOptions()
            {
                WriteIndented = true
            });
            File.WriteAllText(ProfilePath, content);
        }

        public SoundControlProfile LoadProfile()
        {
            if (File.Exists(ProfilePath))
            {
                var content = File.ReadAllText(ProfilePath);
                var result = JsonSerializer.Deserialize<SoundControlProfile>(content);
                return result ?? new SoundControlProfile();
            }
            else
            {
                return new SoundControlProfile();
            }
        }
    }
}
