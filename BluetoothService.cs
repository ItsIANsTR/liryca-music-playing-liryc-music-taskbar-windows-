
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Collections.Concurrent;
using Windows.Devices.Radios;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;

namespace liryc_music.Services
{
    public class BluetoothService
    {
        public async Task<bool?> GetBluetoothStateAsync()
        {
            var radios = await Radio.GetRadiosAsync();

            var bluetoothRadio = radios.FirstOrDefault(
                radio => radio.Kind == RadioKind.Bluetooth);

            if (bluetoothRadio == null)
                return null;

            return bluetoothRadio.State == RadioState.On;
        }

        public async Task<IReadOnlyList<BluetoothDeviceInfo>>
            ScanBleDevicesAsync(int scanDurationSeconds = 5)
        {
            var foundDevices =
                new ConcurrentDictionary<ulong, BluetoothDeviceInfo>();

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

        public async Task<string> PairBleDeviceAsync(ulong bluetoothAddress)
        {
            var device = await BluetoothLEDevice.FromBluetoothAddressAsync(
                bluetoothAddress);

            if (device == null)
                return "DeviceNotFound";

            try
            {
                var result = await device.DeviceInformation.Pairing.PairAsync();

                return result.Status.ToString();
            }
            finally
            {
                device.Dispose();
            }
        }

    }
}
