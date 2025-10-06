using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using WorkSightMacOS.DTOs;
using WorkSightMacOS.Helpers;

namespace WorkSightMacOS
{
    public class ApiClient
    {
        private readonly HttpClient _client;
        private readonly AgentConfig _config;

        public ApiClient(AgentConfig config, string baseUrl)
        {
            _config = config;
            _client = new HttpClient { BaseAddress = new Uri(baseUrl) };
        }

        private void SetBearer() =>
            _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _config.AccessToken);

        private int GetUserIdFromToken(string token)
        {
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);

            // look for claim "userId" or "sub"
            var claim = jwt.Claims.FirstOrDefault(c =>
                c.Type == "uid" || c.Type == "sub");

            return claim != null ? int.Parse(claim.Value) : 0;
        }

        public async Task<bool> LoginAsync(string email, string password)
        {
            var res = await _client.PostAsJsonAsync("/api/auth/login", new { Email = email, Password = password });
            if (!res.IsSuccessStatusCode) return false;

            var dto = await res.Content.ReadFromJsonAsync<AuthResultDto>()!;
            _config.Email = email;
            _config.AccessToken = dto.AccessToken!;
            _config.RefreshToken = dto.RefreshToken!;
            _config.DeviceId = dto.AgentDeviceId!;
            _config.UserId = GetUserIdFromToken(dto.AccessToken!); // extract and save userId
            _config.Save();
            return true;
        }

        public async Task<bool> RefreshTokenAsync()
        {
            var res = await _client.PostAsJsonAsync("/api/auth/refresh", _config.RefreshToken);
            if (!res.IsSuccessStatusCode) return false;

            var dto = await res.Content.ReadFromJsonAsync<AuthResultDto>()!;
            _config.AccessToken = dto.AccessToken!;
            _config.RefreshToken = dto.RefreshToken!;
            _config.UserId = GetUserIdFromToken(dto.AccessToken!); // refresh userId too
            _config.Save();
            return true;
        }

        public async Task<bool> FetchSettingsAsync()
        {
            SetBearer();
            var res = await _client.GetAsync($"/api/MonitoringSettings/{_config.UserId}"); // call with userId
            if (!res.IsSuccessStatusCode) return false;

            var dto = await res.Content.ReadFromJsonAsync<MonitoringSettingsDto>()!;
            _config.Settings = dto;
            _config.Save();
            return true;
        }

        // -------------------------------
        // Upload Idle Log
        // -------------------------------
        public async Task<bool> UploadIdleLogAsync(double idleSeconds, long? deviceId)
        {
            var dto = new IdleLogDto
            {
                UserId = _config.UserId,
                IdleSeconds = idleSeconds,
                LoggedAt = DateTime.UtcNow,
                agentDeviceId = deviceId,
            };

            var response = await _client.PostAsJsonAsync("api/idlelogs", dto);
            return response.IsSuccessStatusCode;
        }

        // -------------------------------
        // Upload Screenshot
        // -------------------------------
        public async Task<bool> UploadScreenshotAsync(
            string filePath,
            long? agentDeviceId,
            string? activeApp = null,
            string? windowTitle = null)
        {
            using var form = new MultipartFormDataContent();
            using var stream = File.OpenRead(filePath);

            // Add file
            form.Add(new StreamContent(stream), "File", Path.GetFileName(filePath));

            // Add other fields
            form.Add(new StringContent(_config.UserId.ToString()), "UserId");
            form.Add(new StringContent(agentDeviceId.ToString()), "AgentDeviceId");
            form.Add(new StringContent(DateTime.UtcNow.ToString("O")), "CapturedAt");

            if (!string.IsNullOrEmpty(activeApp))
                form.Add(new StringContent(activeApp), "ActiveApp");

            if (!string.IsNullOrEmpty(windowTitle))
                form.Add(new StringContent(windowTitle), "WindowTitle");

            var response = await _client.PostAsync("api/screenshots", form);
            return response.IsSuccessStatusCode;
        }

        public async Task<long?> RegisterDeviceAsync()
        {
            var dto = new AgentDeviceDto
            {
                UserId = _config.UserId ?? 0,
                DeviceFingerprint = DeviceHelper.GetDeviceFingerprint(),
                OsName = DeviceHelper.GetMachineName(),
                OsVersion = DeviceHelper.GetOsVersion(),
                AgentVersion = "0.1"
            };

            // Call API to register or update device
            var response = await _client.PostAsJsonAsync("/api/agentdevices", dto);
            if (!response.IsSuccessStatusCode) return null;

            // Read returned device ID directly
            var deviceId = await response.Content.ReadFromJsonAsync<long>();
            if (deviceId > 0)
            {
                // Save device ID in config
                _config.DeviceId = deviceId;
                _config.Save();

                return deviceId;
            }

            return null; // registration failed
        }


    }
}
