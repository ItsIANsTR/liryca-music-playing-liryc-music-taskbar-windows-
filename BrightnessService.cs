
using System.Management;

namespace liryc_music.Services
{
    public class BrightnessService
    {
        public int GetBrightness()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI",
                    "SELECT CurrentBrightness FROM WmiMonitorBrightness");

                foreach (ManagementObject monitor in searcher.Get())
                {
                    return Convert.ToInt32(monitor["CurrentBrightness"]);
                }
            }
            catch
            {
                return -1;
            }

            return -1;
        }

        public void SetBrightness(int brightness)
        {
            try
            {
                brightness = Math.Clamp(brightness, 0, 100);

                using var searcher = new ManagementObjectSearcher(
                    "root\\WMI",
                    "SELECT * FROM WmiMonitorBrightnessMethods");

                foreach (ManagementObject monitor in searcher.Get())
                {
                    monitor.InvokeMethod(
                        "WmiSetBrightness",
                        new object[] { 1, (byte)brightness });
                }
            }
            catch (ManagementException)
            {
                // Brightness control may not be supported.
            }
        }

    }
}
