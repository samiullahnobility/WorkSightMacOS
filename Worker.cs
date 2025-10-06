using System.Text;
using WorkSightMacOS.Helpers;

namespace WorkSightMacOS
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly AgentConfig _config;
        private readonly ApiClient _api;
        private readonly OfflineQueue _offlineQueue = new();

        private TimeSpan _lastIdleLogged = TimeSpan.Zero;
        private bool _isLoggedIn = false;
        private DateTime _lastLoginAttempt = DateTime.MinValue;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;

            // Load config
            _config = AgentConfig.Load() ?? new AgentConfig();

            // Initialize API client
            _api = new ApiClient(_config, "https://localhost:44318");

            // First-time login prompt
            if (string.IsNullOrEmpty(_config.AccessToken))
            {
                Console.Write("Enter email: ");
                var email = Console.ReadLine()!;
                Console.Write("Enter password: ");
                var pass = ReadPassword();

                var ok = _api.LoginAsync(email, pass).Result;
                if (ok)
                {
                    _isLoggedIn = true;
                    _logger.LogInformation("Login successful.");
                }
                else
                {
                    _logger.LogInformation("Login failed. Will retry in background.");
                }
            }
            else
            {
                try
                {
                    _isLoggedIn = _api.FetchSettingsAsync().Result;
                }
                catch
                {
                    _logger.LogInformation("Initial fetch settings failed. Running offline.");
                }
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker started");

            // -------------------------------
            // Wait for device registration
            // -------------------------------
            while (_config.DeviceId == 0)
            {
                if (!string.IsNullOrEmpty(_config.AccessToken))
                {
                    _logger.LogInformation("Registering device...");
                    long? deviceId = await _api.RegisterDeviceAsync();
                    if (deviceId > 0)
                    {
                        _config.DeviceId = deviceId.Value;
                        _config.Save();
                        _logger.LogInformation("Device registered: {0}", deviceId);
                        await _api.FetchSettingsAsync();
                    }
                    else
                    {
                        _logger.LogInformation("Device registration failed. Retrying in 10s...");
                        await Task.Delay(10000, stoppingToken);
                    }
                }
                else
                {
                    _logger.LogInformation("Not logged in. Waiting to retry login before device registration...");
                    await Task.Delay(10000, stoppingToken);
                }
            }

            DateTime lastScreenshot = DateTime.MinValue;
            TimeSpan screenshotInterval = _config.Settings?.ScreenshotInterval ?? TimeSpan.FromSeconds(60);
            TimeSpan idleCheckInterval = _config.Settings?.IdleCheckInterval ?? TimeSpan.FromSeconds(5);
            TimeSpan settingsRefreshInterval = TimeSpan.FromMinutes(5);
            DateTime lastSettingsRefresh = DateTime.MinValue;

            while (!stoppingToken.IsCancellationRequested)
            {
                if (IsOfficeHours())
                {
                    // -------------------------------
                    // Retry login if offline every 30s
                    // -------------------------------
                    if (!_isLoggedIn && DateTime.Now - _lastLoginAttempt > TimeSpan.FromSeconds(30))
                    {
                        _lastLoginAttempt = DateTime.Now;
                        try
                        {
                            if (!string.IsNullOrEmpty(_config.Email) && !string.IsNullOrEmpty(_config.RefreshToken))
                            {
                                _isLoggedIn = await _api.RefreshTokenAsync();
                                if (_isLoggedIn)
                                {
                                    _logger.LogInformation("Login successful (retry).");
                                }
                                else
                                {
                                    _logger.LogInformation("Login retry failed.");
                                }
                            }
                        }
                        catch
                        {
                            _logger.LogInformation("Login retry exception. Still offline.");
                        }
                    }

                    // -------------------------------
                    // Refresh settings every 5 minutes (if online)
                    // -------------------------------
                    if (_isLoggedIn &&
                        (lastSettingsRefresh == DateTime.MinValue || DateTime.Now - lastSettingsRefresh >= settingsRefreshInterval))
                    {
                        try
                        {
                            bool updated = await _api.FetchSettingsAsync();
                            if (updated)
                            {
                                _logger.LogInformation("Settings updated from server.");
                                screenshotInterval = _config.Settings.ScreenshotInterval;
                                idleCheckInterval = _config.Settings.IdleCheckInterval;
                            }
                        }
                        catch
                        {
                            _isLoggedIn = false;
                            _logger.LogInformation("Failed to refresh settings. Switching offline.");
                        }
                        lastSettingsRefresh = DateTime.Now;
                    }

                    // -------------------------------
                    // Retry offline uploads if online
                    // -------------------------------
                    if (_isLoggedIn)
                    {
                        foreach (var idleSec in _offlineQueue.PeekIdle())
                            await UploadIdle(idleSec);

                        foreach (var file in _offlineQueue.PeekScreenshots())
                            await UploadScreenshot(file);
                    }

                    // -------------------------------
                    // Idle logging
                    // -------------------------------
                    double idleNow = IdleTimeHelper.GetIdleTime().TotalSeconds;

                    if (idleNow >= (_config.Settings?.IdleCheckInterval.TotalSeconds ?? 5))
                    {
                        double accumulatedIdle = idleNow - _lastIdleLogged.TotalSeconds;
                        while (accumulatedIdle >= _config.Settings.IdleCheckInterval.TotalSeconds)
                        {
                            await UploadIdle(accumulatedIdle);
                            accumulatedIdle -= _config.Settings.IdleCheckInterval.TotalSeconds;
                            _lastIdleLogged += TimeSpan.FromSeconds(_config.Settings.IdleCheckInterval.TotalSeconds);
                        }
                    }
                    else
                    {
                        _lastIdleLogged = TimeSpan.Zero;
                    }

                    // -------------------------------
                    // Screenshot
                    // -------------------------------
                    if (lastScreenshot == DateTime.MinValue || DateTime.Now - lastScreenshot >= screenshotInterval)
                    {
                        lastScreenshot = DateTime.Now;
                        await CaptureAndUploadScreenshot();
                    }
                }

                int delay = (int)Math.Min(idleCheckInterval.TotalMilliseconds, screenshotInterval.TotalMilliseconds);
                await Task.Delay(delay, stoppingToken);
            }
        }

        private async Task UploadIdle(double idleSec)
        {
            _offlineQueue.SaveIdle(idleSec);

            if (_config.DeviceId == 0) return;

            var idleList = _offlineQueue.PeekIdle();
            bool success = true;

            foreach (var idle in idleList)
            {
                if (!await TryUploadAsync(() => _api.UploadIdleLogAsync(idle, _config.DeviceId)))
                {
                    success = false;
                    break;
                }
            }

            if (success)
                _offlineQueue.ClearIdle();
        }

        private async Task CaptureAndUploadScreenshot()
        {
            string fileName = $"{Guid.NewGuid()}.png";
            string filePath = Path.Combine(_offlineQueue.ScreenshotFolder, fileName);

            ScreenCaptureHelper.CaptureScreen(filePath);

            if (_config.DeviceId == 0) return;

            string? activeApp = WindowHelper.GetActiveAppName();
            string? windowTitle = WindowHelper.GetActiveWindowTitle();

            bool success = await TryUploadAsync(() =>
                _api.UploadScreenshotAsync(filePath, _config.DeviceId, activeApp, windowTitle));

            if (success)
                _offlineQueue.RemoveScreenshot(filePath);
        }

        private async Task UploadScreenshot(string filePath)
        {
            if (_config.DeviceId == 0) return;

            string? activeApp = WindowHelper.GetActiveAppName();
            string? windowTitle = WindowHelper.GetActiveWindowTitle();

            bool success = await TryUploadAsync(() =>
                _api.UploadScreenshotAsync(filePath, _config.DeviceId, activeApp, windowTitle));

            if (success)
                _offlineQueue.RemoveScreenshot(filePath);
        }

        private async Task<bool> TryUploadAsync(Func<Task<bool>> uploadFunc, int maxRetries = 3, int delaySeconds = 5)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    if (await uploadFunc())
                        return true;
                }
                catch { }

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }

            _isLoggedIn = false;
            return false;
        }

        private bool IsOfficeHours()
        {
            if (_config.Settings == null) return true;
            var now = DateTime.Now.TimeOfDay;
            var start = _config.Settings.OfficeStart;
            var end = _config.Settings.OfficeEnd;
            return now >= start && now <= end;
        }

        private static string ReadPassword()
        {
            var pwd = new StringBuilder();
            ConsoleKeyInfo key;
            while ((key = Console.ReadKey(true)).Key != ConsoleKey.Enter)
            {
                if (key.Key == ConsoleKey.Backspace && pwd.Length > 0)
                {
                    pwd.Length--;
                    Console.Write("\b \b");
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    pwd.Append(key.KeyChar);
                    Console.Write("*");
                }
            }
            Console.WriteLine();
            return pwd.ToString();
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Worker stopping...");
            return base.StopAsync(cancellationToken);
        }
    }
}
