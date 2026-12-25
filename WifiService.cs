using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Security;

namespace liryc_music.Services
{
    public class WifiService
    {
        public async Task<bool> ConnectToNewNetworkAsync(
    string ssid,
    string password)
        {
            if (string.IsNullOrWhiteSpace(ssid) ||
                string.IsNullOrEmpty(password))
                return false;

            string safeSsid = SecurityElement.Escape(ssid) ?? "";
            string safePassword = SecurityElement.Escape(password) ?? "";

            string profileXml = $"""
    <?xml version="1.0"?>
    <WLANProfile xmlns="http://www.microsoft.com/networking/WLAN/profile/v1">
        <name>{safeSsid}</name>
        <SSIDConfig>
            <SSID>
                <name>{safeSsid}</name>
            </SSID>
        </SSIDConfig>
        <connectionType>ESS</connectionType>
        <connectionMode>manual</connectionMode>
        <MSM>
            <security>
                <authEncryption>
                    <authentication>WPA2PSK</authentication>
                    <encryption>AES</encryption>
                    <useOneX>false</useOneX>
                </authEncryption>
                <sharedKey>
                    <keyType>passPhrase</keyType>
                    <protected>false</protected>
                    <keyMaterial>{safePassword}</keyMaterial>
                </sharedKey>
            </security>
        </MSM>
    </WLANProfile>
    """;

            string filePath = Path.Combine(
                Path.GetTempPath(),
                Guid.NewGuid() + ".xml");

            try
            {
                await File.WriteAllTextAsync(filePath, profileXml);

                var addInfo = new ProcessStartInfo
                {
                    FileName = "netsh",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                addInfo.ArgumentList.Add("wlan");
                addInfo.ArgumentList.Add("add");
                addInfo.ArgumentList.Add("profile");
                addInfo.ArgumentList.Add($"filename={filePath}");
                addInfo.ArgumentList.Add("user=current");

                using var addProcess = Process.Start(addInfo);

                if (addProcess == null)
                    return false;

                await addProcess.WaitForExitAsync();

                if (addProcess.ExitCode != 0)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "Wi-Fi profile creation failed. Exit code: " +
                        addProcess.ExitCode);

                    return false;
                }

                return await ConnectToSavedNetworkAsync(ssid);
            }
            finally
            {
                if (File.Exists(filePath))
                    File.Delete(filePath);
            }
        }
        public async Task<bool> ConnectToSavedNetworkAsync(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName))
                return false;

            var startInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            startInfo.ArgumentList.Add("wlan");
            startInfo.ArgumentList.Add("connect");
            startInfo.ArgumentList.Add($"name={profileName}");

            using var process = Process.Start(startInfo);

            if (process == null)
                return false;

            await process.WaitForExitAsync();

            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();

            System.Diagnostics.Debug.WriteLine(output);
            System.Diagnostics.Debug.WriteLine(error);

            return process.ExitCode == 0;
        }
        private const int WLAN_CLIENT_VERSION = 2;
        [DllImport("wlanapi.dll")]
        private static extern int WlanOpenHandle(
            int clientVersion,
            IntPtr reserved,
            out int negotiatedVersion,
            out IntPtr clientHandle);
        [DllImport("wlanapi.dll")]
        private static extern int WlanCloseHandle(
            IntPtr clientHandle,
            IntPtr reserved);
        [DllImport("wlanapi.dll")]
        private static extern int WlanScan(
            IntPtr clientHandle,
            ref Guid interfaceGuid,
            IntPtr dot11Ssid,
            IntPtr ieData,
            IntPtr reserved);
        [DllImport("wlanapi.dll")]
        private static extern int WlanEnumInterfaces(
            IntPtr clientHandle,
            IntPtr reserved,
            out IntPtr interfaceList);
        [DllImport("wlanapi.dll")]
        private static extern int WlanGetAvailableNetworkList(
            IntPtr clientHandle,
            ref Guid interfaceGuid,
            uint flags,
            IntPtr reserved,
            out IntPtr networkList);
        [DllImport("wlanapi.dll")]
        private static extern void WlanFreeMemory(
            IntPtr memory);
        [DllImport("wlanapi.dll")]
        private static extern int WlanGetNetworkBssList(
            IntPtr clientHandle,
            ref Guid interfaceGuid,
            IntPtr dot11Ssid,
            int dot11BssType,
            bool securityEnabled,
            IntPtr reserved,
            out IntPtr bssList);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_INTERFACE_INFO
        {
            public Guid InterfaceGuid;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string InterfaceDescription;

            public int State;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct WLAN_INTERFACE_INFO_LIST
        {
            public int NumberOfItems;
            public int CurrentIndex;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct DOT11_SSID
        {
            public uint SSIDLength;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] SSID;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_AVAILABLE_NETWORK
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string ProfileName;

            public DOT11_SSID Dot11Ssid;

            public int Dot11BssType;

            public uint NumberOfBssids;

            public bool NetworkConnectable;

            public int NotConnectableReason;

            public uint NumberOfPhyTypes;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public int[] PhyTypes;

            public bool MorePhyTypes;

            public int SignalQuality;

            public bool SecurityEnabled;

            public int Dot11DefaultAuthAlgorithm;

            public int Dot11DefaultCipherAlgorithm;

            public uint Flags;

            public uint Reserved;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct WLAN_AVAILABLE_NETWORK_LIST
        {
            public int NumberOfItems;
            public int CurrentIndex;
        }
        private WLAN_AVAILABLE_NETWORK ReadAvailableNetwork(
            IntPtr networkList,
            int index)
        {
            int headerSize = Marshal.SizeOf<WLAN_AVAILABLE_NETWORK_LIST>();
            int itemSize = Marshal.SizeOf<WLAN_AVAILABLE_NETWORK>();

            IntPtr itemPointer = IntPtr.Add(
                networkList,
                headerSize + (index * itemSize));

            return Marshal.PtrToStructure<WLAN_AVAILABLE_NETWORK>(
                itemPointer);
        }
        private WLAN_INTERFACE_INFO ReadInterfaceInfo(
            IntPtr interfaceList,
            int index)
        {
            int headerSize = Marshal.SizeOf<WLAN_INTERFACE_INFO_LIST>();
            int itemSize = Marshal.SizeOf<WLAN_INTERFACE_INFO>();

            IntPtr itemPointer = IntPtr.Add(
                interfaceList,
                headerSize + (index * itemSize));

            return Marshal.PtrToStructure<WLAN_INTERFACE_INFO>(
                itemPointer);
        }
        private List<WLAN_INTERFACE_INFO> GetWifiInterfaces()
        {
            var interfaces = new List<WLAN_INTERFACE_INFO>();

            int result = WlanOpenHandle(
                WLAN_CLIENT_VERSION,
                IntPtr.Zero,
                out _,
                out IntPtr handle);

            if (result != 0)
                return interfaces;

            IntPtr interfaceList = IntPtr.Zero;

            try
            {
                result = WlanEnumInterfaces(
                    handle,
                    IntPtr.Zero,
                    out interfaceList);

                if (result != 0 || interfaceList == IntPtr.Zero)
                    return interfaces;

                var list = Marshal.PtrToStructure<WLAN_INTERFACE_INFO_LIST>(
                    interfaceList);

                for (int i = 0; i < list.NumberOfItems; i++)
                {
                    interfaces.Add(ReadInterfaceInfo(interfaceList, i));
                }
            }
            finally
            {
                if (interfaceList != IntPtr.Zero)
                    WlanFreeMemory(interfaceList);

                WlanCloseHandle(handle, IntPtr.Zero);
            }

            return interfaces;
        }

        public async Task<List<WifiNetwork>> ScanNetworksAsync()
        {
            var networks = new List<WifiNetwork>();
            var interfaces = GetWifiInterfaces();

            if (interfaces.Count == 0)
                return networks;

            int result = WlanOpenHandle(
                WLAN_CLIENT_VERSION,
                IntPtr.Zero,
                out _,
                out IntPtr handle);

            if (result != 0)
                return networks;

            try
            {
                // Meminta Windows memindai jaringan Wi-Fi.
                foreach (var wifiInterface in interfaces)
                {
                    Guid interfaceGuid = wifiInterface.InterfaceGuid;

                    WlanScan(
                        handle,
                        ref interfaceGuid,
                        IntPtr.Zero,
                        IntPtr.Zero,
                        IntPtr.Zero);
                }

                // Memberikan waktu kepada Windows menyelesaikan scan.
                await Task.Delay(3000);

                // Membaca hasil pemindaian.
                foreach (var wifiInterface in interfaces)
                {
                    Guid interfaceGuid = wifiInterface.InterfaceGuid;

                    IntPtr networkList = IntPtr.Zero;

                    try
                    {
                        result = WlanGetAvailableNetworkList(
                            handle,
                            ref interfaceGuid,
                            0,
                            IntPtr.Zero,
                            out networkList);

                        if (result != 0 || networkList == IntPtr.Zero)
                            continue;

                        var list =
                            Marshal.PtrToStructure<WLAN_AVAILABLE_NETWORK_LIST>(
                                networkList);

                        for (int i = 0; i < list.NumberOfItems; i++)
                        {
                            var network = ReadAvailableNetwork(networkList, i);

                            if (network.Dot11Ssid.SSID == null)
                                continue;

                            int length = (int)Math.Min(
                                network.Dot11Ssid.SSIDLength,
                                32u);

                            string ssid = Encoding.UTF8.GetString(
                                network.Dot11Ssid.SSID,
                                0,
                                length);

                            if (string.IsNullOrWhiteSpace(ssid))
                                continue;

                            networks.Add(new WifiNetwork
                            {
                                SSID = ssid,
                                ProfileName = network.ProfileName,
                                SignalQuality = (int)network.SignalQuality,
                                IsSecure = network.SecurityEnabled
                            });
                        }
                    }
                    finally
                    {
                        if (networkList != IntPtr.Zero)
                            WlanFreeMemory(networkList);
                    }
                }
            }
            finally
            {
                WlanCloseHandle(handle, IntPtr.Zero);
            }

            return networks
                .GroupBy(n => n.SSID)
                .Select(g => g.OrderByDescending(n => n.SignalQuality).First())
                .OrderByDescending(n => n.SignalQuality)
                .ToList();
        }

        public async Task<string?> GetConnectedSsidAsync()
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            startInfo.ArgumentList.Add("wlan");
            startInfo.ArgumentList.Add("show");
            startInfo.ArgumentList.Add("interfaces");

            using var process = Process.Start(startInfo);

            if (process == null)
                return null;

            string output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            foreach (string line in output.Split('\n'))
            {
                string trimmed = line.Trim();

                if (trimmed.StartsWith(
                        "SSID",
                        StringComparison.OrdinalIgnoreCase) &&
                    !trimmed.StartsWith(
                        "BSSID",
                        StringComparison.OrdinalIgnoreCase))
                {
                    int separator = trimmed.IndexOf(':');

                    if (separator >= 0)
                    {
                        string ssid = trimmed[(separator + 1)..].Trim();

                        if (!string.IsNullOrWhiteSpace(ssid))
                            return ssid;
                    }
                }
            }

            return null;
        }


        public bool IsAvailable()
        {
            int result = WlanOpenHandle(
                WLAN_CLIENT_VERSION,
                IntPtr.Zero,
                out _,
                out IntPtr handle);

            if (result != 0)
                return false;

            WlanCloseHandle(handle, IntPtr.Zero);
            return true;
        }
    }
    public class WifiNetwork
    {
        public string SSID { get; set; } = string.Empty;

        public int SignalQuality { get; set; }

        public bool IsSecure { get; set; }
        public string ProfileName { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
    }
}