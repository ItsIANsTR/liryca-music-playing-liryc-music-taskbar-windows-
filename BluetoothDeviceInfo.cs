using Windows.Devices.Bluetooth.Advertisement;
using System.Collections.Concurrent;
using System;

namespace liryc_music.Services
{
    public class BluetoothDeviceInfo
    {
        public string Name { get; set; } = "Unknown Device";

        public ulong BluetoothAddress { get; set; }

        public short SignalStrength { get; set; }

        public bool IsConnectable { get; set; }

        public string DeviceType { get; set; } = "BLE";


        public async Task<IReadOnlyList<BluetoothDeviceInfo>> ScanBleDevicesAsync(
            int scanDurationSeconds = 5)
        {
            var foundDevices =
                new System.Collections.Concurrent.ConcurrentDictionary<
                    ulong, BluetoothDeviceInfo>();

            var watcher = new BluetoothLEAdvertisementWatcher
            {
                ScanningMode = BluetoothLEScanningMode.Active
            };

            watcher.Received += (_, args) =>
            {
                string name = args.Advertisement.LocalName;

                if (string.IsNullOrWhiteSpace(name))
                    name = "Unknown BLE Device";

                var device = new BluetoothDeviceInfo
                {
                    Name = name,
                    BluetoothAddress = args.BluetoothAddress,
                    SignalStrength = args.RawSignalStrengthInDBm,
                    IsConnectable = args.IsConnectable,
                    DeviceType = "BLE"
                };

                foundDevices.AddOrUpdate(
                    args.BluetoothAddress,
                    device,
                    (_, _) => device);
            };

            try
            {
                watcher.Start();

                await Task.Delay(
                    TimeSpan.FromSeconds(scanDurationSeconds));

                watcher.Stop();
            }
            finally
            {
                if (watcher.Status ==
                    BluetoothLEAdvertisementWatcherStatus.Started)
                {
                    watcher.Stop();
                }
            }

            return foundDevices.Values
                .OrderByDescending(device => device.SignalStrength)
                .ToList();
        }

    }
}
