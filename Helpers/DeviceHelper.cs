using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.Helpers
{
    public static class DeviceHelper
    {
        private static readonly string DeviceIdPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WorkSight",
            "device.id");

        public static string GetDeviceFingerprint()
        {
            if (File.Exists(DeviceIdPath))
                return File.ReadAllText(DeviceIdPath);

            string sysInfo = $"{Environment.MachineName}-{Environment.OSVersion}-{Guid.NewGuid()}";
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(sysInfo));
            string fingerprint = Convert.ToBase64String(hash);

            Directory.CreateDirectory(Path.GetDirectoryName(DeviceIdPath)!);
            File.WriteAllText(DeviceIdPath, fingerprint);

            return fingerprint;
        }

        public static string GetMachineName() => Environment.MachineName;

        public static string GetOsVersion() => $"macOS {Environment.OSVersion}";
    }
}
