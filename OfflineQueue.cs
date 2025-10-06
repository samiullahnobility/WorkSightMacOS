using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace WorkSightMacOS
{
    public class OfflineQueue
    {
        private readonly string _baseFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OfflineUploads");
        private readonly string _idlePath;
        private readonly string _screenshotFolder;

        public OfflineQueue()
        {
            _idlePath = Path.Combine(_baseFolder, "IdleLogs.json");
            _screenshotFolder = Path.Combine(_baseFolder, "Screenshots");

            Directory.CreateDirectory(_baseFolder);
            Directory.CreateDirectory(_screenshotFolder);
        }

        public string ScreenshotFolder => _screenshotFolder;

        // Save idle logs
        public void SaveIdle(double idleSec)
        {
            var list = File.Exists(_idlePath)
                ? JsonSerializer.Deserialize<List<double>>(File.ReadAllText(_idlePath))!
                : new List<double>();

            list.Add(idleSec);
            File.WriteAllText(_idlePath, JsonSerializer.Serialize(list));
        }

        // Read without deleting
        public List<double> PeekIdle()
        {
            if (!File.Exists(_idlePath)) return new List<double>();
            return JsonSerializer.Deserialize<List<double>>(File.ReadAllText(_idlePath))!;
        }

        // Clear after successful upload
        public void ClearIdle()
        {
            if (File.Exists(_idlePath))
                File.Delete(_idlePath);
        }

        // Screenshots
        public string SaveScreenshotTemp(string filePath)
        {
            string dest = Path.Combine(_screenshotFolder, Path.GetFileName(filePath));
            File.Copy(filePath, dest, true);
            return dest;
        }

        public List<string> PeekScreenshots() =>
          Directory.GetFiles(_screenshotFolder).ToList();
        public void RemoveScreenshot(string path) =>
            File.Delete(path);
    }
}
