using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.Helpers
{
    public static class IdleTimeHelper
    {
        [DllImport("/System/Library/Frameworks/IOKit.framework/IOKit")]
        private static extern IntPtr IOPSCopyPowerSourcesInfo();

        [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
        private static extern double CFAbsoluteTimeGetCurrent();

        [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
        private static extern double CFAbsoluteTimeGetGregorianDate(double at, IntPtr tz);

        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
        private static extern double CGEventSourceSecondsSinceLastEventType(int source, int evt);

        public static TimeSpan GetIdleTime()
        {
            // 0 = HIDSystem, -1 = all event types
            double idleSeconds = CGEventSourceSecondsSinceLastEventType(0, -1);
            return TimeSpan.FromSeconds(idleSeconds);
        }
    }
}
