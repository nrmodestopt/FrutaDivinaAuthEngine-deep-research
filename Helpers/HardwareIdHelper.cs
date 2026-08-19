using System.Management;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace FrutaDivinaAuthEngine.Helpers
{
	public static class HardwareIdHelper
    {
        private static string GetProcessorId()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["ProcessorId"]?.ToString().Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error
            }

            return string.Empty;
        }

        private static string GetSystemDriveSerialNumber()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT VolumeSerialNumber FROM Win32_LogicalDisk WHERE DeviceID='C:'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["VolumeSerialNumber"]?.ToString().Trim();
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error
            }

            return string.Empty;
        }

        private static string GetMacAddress()
        {
            try
            {
                var networkInterface = NetworkInterface
                    .GetAllNetworkInterfaces()
                    .FirstOrDefault(nic => nic.OperationalStatus == OperationalStatus.Up &&
                                           nic.NetworkInterfaceType != NetworkInterfaceType.Loopback);
                return networkInterface?.GetPhysicalAddress().ToString();
            }
            catch (Exception ex)
            {
                // Log error
            }

            return string.Empty;
        }

        public static string GetCombinedHardwareId()
        {
            string processorId = GetProcessorId() ?? "NoProcessorId";
            string driveSerialNumber = GetSystemDriveSerialNumber() ?? "NoDriveSerialNumber";
            string macAddress = GetMacAddress() ?? "NoMacAddress";

            // Combine hardware identifiers
            string combined = $"{processorId}-{driveSerialNumber}-{macAddress}";

            // Hash the combined string for consistency
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                return BitConverter.ToString(hashBytes).Replace("-", "");
            }
        }
    }
}
