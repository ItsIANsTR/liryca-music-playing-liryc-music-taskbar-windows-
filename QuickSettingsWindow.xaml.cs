using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using liryc_music.Services;
using System.Net.NetworkInformation;
using System.Linq;
using System.Threading.Tasks;
using liryc_music.Windows;


namespace liryc_music.Windows
{
    public partial class QuickSettingsWindow : Window
    {
        private async Task TestWifiScan()
        {
            var wifiService = new WifiService();

            WifiButton.Content = "Scanning...";

            try
            {
                var networks = await wifiService.ScanNetworksAsync();

                if (networks.Count == 0)
                {
                    MessageBox.Show("No Wi-Fi networks found.");
                    return;
                }

                string result = string.Join(
                    Environment.NewLine,
                    networks.Select(n =>
                        $"{n.SSID} - {n.SignalQuality}% - {(n.IsSecure ? "Secured" : "Open")}"));

                MessageBox.Show(result, "Available Wi-Fi Networks");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Wi-Fi Scan Error");
            }
            finally
            {
                UpdateWifiStatus();
            }
        }

        private void OpenWifiSettings()
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ms-settings:network-wifi",
                    UseShellExecute = true
                });
        }
        private bool IsWifiConnected()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Any(network =>
                    network.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 &&
                    network.OperationalStatus == OperationalStatus.Up);
        }

        private void UpdateWifiStatus()
        {
            bool connected = IsWifiConnected();

            WifiButton.Content = connected
                ? "Wi-Fi · Connected"
                : "Wi-Fi · Disconnected";
        }
        private void OpenNightLightSettings()
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ms-settings:nightlight",
                    UseShellExecute = true
                });
        }

        private void BrightnessSlider_ValueChanged(
    object sender,
    RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingBrightness)
                return;

            _brightnessService.SetBrightness((int)e.NewValue);
        }
        private readonly BrightnessService _brightnessService = new();
        private bool _isUpdatingBrightness = false;
        private WifiPanelWindow? _wifiPanelWindow;
        private BluetoothPanelWindow? _bluetoothPanelWindow;

        private void OpenWindowsSettings()
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ms-settings:",
                    UseShellExecute = true
                });
        }
        private void UpdateBattery()
        {
            if (!GetSystemPowerStatus(out SYSTEM_POWER_STATUS status))
            {
                BatteryText.Text = "Battery: Unavailable";
                return;
            }

            if (status.BatteryLifePercent == 255)
            {
                BatteryText.Text = "Battery: Unknown";
                return;
            }

            string powerStatus = status.ACLineStatus switch
            {
                1 => "Charging / AC Power",
                0 => "On Battery",
                _ => "Power Status Unknown"
            };

            BatteryText.Text =
                $"Battery: {status.BatteryLifePercent}% · {powerStatus}";
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(
            out SYSTEM_POWER_STATUS systemPowerStatus);

        public QuickSettingsWindow()
        {
            InitializeComponent();
            Deactivated += (_, _) =>
            {
                Hide();
            };
            SettingsButton.Click += (_, _) => OpenWindowsSettings();
            NightLightButton.Click += (_, _) => OpenNightLightSettings();
            WifiButton.Click += (_, _) => ToggleWifiPanel();
            BluetoothButton.Click += (_, _) => ToggleBluetoothPanel();
            Loaded += (_, _) =>
            {
                Left = SystemParameters.WorkArea.Right - Width - 15;
                Top = SystemParameters.WorkArea.Top + 15;

                _isUpdatingBrightness = true;

                int brightness = _brightnessService.GetBrightness();

                if (brightness >= 0)
                {
                    BrightnessSlider.Value = brightness;
                }
                else
                {
                    BrightnessSlider.IsEnabled = false;
                }

                _isUpdatingBrightness = false;

                BrightnessSlider.ValueChanged += BrightnessSlider_ValueChanged;
            };
        }
        public void TogglePanel()
        {
            if (_wifiPanelWindow != null && _wifiPanelWindow.IsVisible)
            {
                _wifiPanelWindow.Hide();
                return;
            }

            if (IsVisible)
            {
                Hide();
            }
            else
            {
                UpdateWifiStatus();
                UpdateBattery();

                Show();
                Activate();
            }
        }
        private void ToggleWifiPanel()
        {
            if (_wifiPanelWindow == null)
            {
                _wifiPanelWindow = new WifiPanelWindow();

                _wifiPanelWindow.Closed += (_, _) =>
                {
                    _wifiPanelWindow = null;
                };
            }

            if (_wifiPanelWindow.IsVisible)
            {
                _wifiPanelWindow.Hide();
            }
            else
            {
                _wifiPanelWindow.Show();
                _wifiPanelWindow.Activate();
            }
        }
        private void ToggleBluetoothPanel()
        {
            if (_bluetoothPanelWindow == null)
            {
                _bluetoothPanelWindow = new BluetoothPanelWindow();

                _bluetoothPanelWindow.Closed += (_, _) =>
                {
                    _bluetoothPanelWindow = null;
                };
            }

            if (_bluetoothPanelWindow.IsVisible)
            {
                _bluetoothPanelWindow.Hide();
            }
            else
            {
                _bluetoothPanelWindow.Show();
                _bluetoothPanelWindow.Activate();
            }
        }
    }
}
