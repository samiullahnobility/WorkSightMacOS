using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WorkSightMacOS.DTOs;

namespace WorkSightMacOS
{
    public class AgentConfig
    {
        public string Email { get; set; } = default!;
        public string AccessToken { get; set; } = default!;
        public string RefreshToken { get; set; } = default!;
        public long? UserId { get; set; } = default!;
        public long? DeviceId { get; set; }
        public MonitoringSettingsDto Settings { get; set; } = new();

        private static string ConfigFile => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WorkSightAgent", "config.json");

        public static AgentConfig Load()
        {
            if (!File.Exists(ConfigFile)) return null!;
            var json = File.ReadAllText(ConfigFile);
            return JsonSerializer.Deserialize<AgentConfig>(json)!;
        }

        public void Save()
        {
            var folder = Path.GetDirectoryName(ConfigFile)!;
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigFile, json);
        }
    }
}
