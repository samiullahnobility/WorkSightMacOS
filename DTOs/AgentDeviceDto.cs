using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.DTOs
{
    public class AgentDeviceDto
    {
        public long Id { get; set; }
        public long? UserId { get; set; }
        public string DeviceFingerprint { get; set; } = default!;
        public string OsName { get; set; } = default!;
        public string? OsVersion { get; set; }
        public string? AgentVersion { get; set; }
    }
}
