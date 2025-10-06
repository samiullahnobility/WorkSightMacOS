using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.DTOs
{
    public class MonitoringSettingsDto
    {
        public long Id { get; set; }
        public long? UserId { get; set; }
        public TimeSpan ScreenshotInterval { get; set; }
        public TimeSpan IdleCheckInterval { get; set; }
        public TimeSpan OfficeStart { get; set; }
        public TimeSpan OfficeEnd { get; set; }
    }
}
