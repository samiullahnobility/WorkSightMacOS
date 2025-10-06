using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.DTOs
{
    public class IdleLogDto
    {
        public long Id { get; set; }
        public long? UserId { get; set; }
        public double IdleSeconds { get; set; }
        public DateTime LoggedAt { get; set; }
        public long? agentDeviceId { get; set; }
    }
}
