
using liryc_music.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Windows.Devices.Radios;

namespace liryc_music.Windows
{
    public partial class BluetoothPanelWindow : Window
    {
        private readonly BluetoothService _bluetoothService = new();


        private async Task LoadDevicesAsync()
        {
            RefreshButton.IsEnabled = false;
            DeviceListPanel.Children.Clear();

            var loadingText = new TextBlock
            {
                Text = "Scanning Bluetooth devices...",
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 20)
            };

            DeviceListPanel.Children.Add(loadingText);

            try
            {
                var devices = await _bluetoothService.ScanBleDevicesAsync(5);

                DeviceListPanel.Children.Clear();

                if (devices.Count == 0)
                {
                    DeviceListPanel.Children.Add(new TextBlock
                    {
                        Text = "No BLE devices found.",
                        Foreground = System.Windows.Media.Brushes.LightGray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 20, 0, 20)
                    });

                    return;
                }

                foreach (var device in devices)
                {
                    var deviceCard = new Border
                    {
                        Background = new System.Windows.Media.SolidColorBrush(
                            System.Windows.Media.Color.FromRgb(32, 39, 53)),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(12),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var content = new StackPanel();

                    content.Children.Add(new TextBlock
                    {
                        Text = device.Name,
                        Foreground = System.Windows.Media.Brushes.White,
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 13
                    });

                    content.Children.Add(new TextBlock
                    {
                        Text = $"Signal: {device.SignalStrength} dBm",
                        Foreground = System.Windows.Media.Brushes.LightGray,
                        FontSize = 11,
                        Margin = new Thickness(0, 5, 0, 0)
                    });

                    content.Children.Add(new TextBlock
                    {
                        Text = $"Type: {device.DeviceType}",
                        Foreground = System.Windows.Media.Brushes.LightGray,
                        FontSize = 10
                    });
                    var pairButton = new Button
                    {
                        Content = "PAIR",
                        Height = 30,
                        Width = 75,
                        Margin = new Thickness(0, 10, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(56, 221, 245)),
                        Foreground = System.Windows.Media.Brushes.Black,
                        FontWeight = FontWeights.Bold,
                        BorderThickness = new Thickness(0),
                        IsEnabled = device.IsConnectable
                    };

                    content.Children.Add(pairButton);
                    pairButton.Click += async (_, _) =>
                    {
                        pairButton.IsEnabled = false;
                        pairButton.Content = "PAIRING...";

                        try
                        {
                            string result = await _bluetoothService.PairBleDeviceAsync(
                                device.BluetoothAddress);

                            pairButton.Content = result == "Paired"
                                ? "PAIRED"
                                : "FAILED";

                            pairButton.Content = result == "Paired"
                                ? "PAIRED"
                                : result;
                        }
                        catch (Exception ex)
                        {
                            pairButton.Content = "FAILED";

                            MessageBox.Show(
                                ex.Message,
                                "Bluetooth Pairing Error");
                        }
                    };

                    deviceCard.Child = content;
                    DeviceListPanel.Children.Add(deviceCard);
                }
            }
            catch (Exception ex)
            {
                DeviceListPanel.Children.Clear();

                DeviceListPanel.Children.Add(new TextBlock
                {
                    Text = $"Scan failed: {ex.Message}",
                    Foreground = System.Windows.Media.Brushes.OrangeRed,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            finally
            {
                RefreshButton.IsEnabled = true;
            }
        }


        public BluetoothPanelWindow()
        {
            InitializeComponent();

            BackButton.Click += (_, _) => Hide();

            RefreshButton.Click += async (_, _) =>
            {
                await LoadDevicesAsync();
            };

            BluetoothToggleButton.Click += async (_, _) =>
            {
                await ToggleBluetoothAsync();
            };

            Deactivated += (_, _) => Hide();

            Loaded += async (_, _) =>
            {
                Left = SystemParameters.WorkArea.Right - Width - 15;
                Top = SystemParameters.WorkArea.Top + 15;

                await UpdateBluetoothStatusAsync();
            };
        }
        private async Task UpdateBluetoothStatusAsync()
        {
            try
            {
                bool? isEnabled =
                    await _bluetoothService.GetBluetoothStateAsync();

                if (isEnabled == true)
                {
                    BluetoothToggleButton.Content = "Bluetooth · ON";
                }
                else if (isEnabled == false)
                {
                    BluetoothToggleButton.Content = "Bluetooth · OFF";
                }
                else
                {
                    BluetoothToggleButton.Content = "Bluetooth · N/A";
                }
            }
            catch (Exception ex)
            {
                BluetoothToggleButton.Content = "Bluetooth · Error";
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private async Task ToggleBluetoothAsync()
        {
            BluetoothToggleButton.IsEnabled = false;

            try
            {
                var radios = await Radio.GetRadiosAsync();

                var bluetoothRadio = radios.FirstOrDefault(
                    radio => radio.Kind == RadioKind.Bluetooth);

                if (bluetoothRadio == null)
                {
                    MessageBox.Show(
                        "Bluetooth radio was not found.",
                        "Lyrica Bluetooth");

                    return;
                }

                var newState =
                    bluetoothRadio.State == RadioState.On
                    ? RadioState.Off
                    : RadioState.On;

                var result = await bluetoothRadio.SetStateAsync(newState);

                if (result == RadioAccessStatus.Allowed)
                {
                    await UpdateBluetoothStatusAsync();
                }
                else
                {
                    MessageBox.Show(
                        $"Windows did not allow this change: {result}",
                        "Lyrica Bluetooth");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Bluetooth Error");
            }
            finally
            {
                BluetoothToggleButton.IsEnabled = true;
            }
        }

    }
}
