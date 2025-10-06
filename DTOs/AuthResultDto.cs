using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.DTOs
{
    public class AuthResultDto
    {
        public bool Success { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public string? Errors { get; set; }
        public long? AgentDeviceId { get; set; }
    }
}
