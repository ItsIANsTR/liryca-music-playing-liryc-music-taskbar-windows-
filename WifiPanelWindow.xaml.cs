
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using liryc_music.Services;
using System.Threading.Tasks;
using System.Linq;

namespace liryc_music.Windows
{
    public partial class WifiPanelWindow : Window
    {
        private readonly WifiService _wifiService = new();

        public WifiPanelWindow()
        {
            InitializeComponent();

            RefreshButton.Click += async (_, _) =>
                await LoadNetworksAsync();

            Loaded += async (_, _) =>
            {
                Left = SystemParameters.WorkArea.Right - Width - 15;
                Top = SystemParameters.WorkArea.Top + 15;

                await LoadNetworksAsync();
            };
            BackButton.Click += (_, _) =>
            {
                Hide();
            };
            Deactivated += (_, _) =>
            {
                Hide();
            };
        }

        private async Task LoadNetworksAsync()
        {
            RefreshButton.IsEnabled = false;
            RefreshButton.Content = "Scanning...";

            NetworkListPanel.Children.Clear();

            try
            {
                var networks = await _wifiService.ScanNetworksAsync();
                string? connectedSsid =
                await _wifiService.GetConnectedSsidAsync();

                foreach (var network in networks)
                {
                    network.IsConnected =
                        network.SSID == connectedSsid;
                }

                networks = networks
                    .OrderByDescending(network => network.IsConnected)
                    .ThenByDescending(network => network.SignalQuality)
                    .ToList();

                if (networks.Count == 0)
                {
                    NetworkListPanel.Children.Add(
                        new TextBlock
                        {
                            Text = "No Wi-Fi networks found.",
                            Foreground = Brushes.White,
                            Margin = new Thickness(5, 15, 5, 5)
                        });

                    return;
                }

                foreach (var network in networks)
                {
                    var card = new Border
                    {
                        Background = new SolidColorBrush(
                            Color.FromArgb(35, 56, 221, 245)),
                        BorderBrush = new SolidColorBrush(
                            Color.FromArgb(50, 56, 221, 245)),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(12),
                        Margin = new Thickness(0, 0, 0, 8)
                    };

                    var content = new StackPanel();

                    content.Children.Add(new TextBlock
                    {
                        Text = network.SSID,
                        Foreground = Brushes.White,
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold
                    });

                    content.Children.Add(new TextBlock
                    {
                        Text = $"{network.SignalQuality}% Signal  ·  " +
                               (network.IsSecure ? "🔒 Secured" : "Open Network"),
                        Foreground = new SolidColorBrush(
                            Color.FromRgb(150, 165, 185)),
                        FontSize = 11,
                        Margin = new Thickness(0, 5, 0, 0)
                    });
                    var connectButton = new Button
                    {
                        Content = network.IsConnected ? "CONNECTED" : "CONNECT",
                        IsEnabled = !network.IsConnected,
                        Height = 30,
                        Margin = new Thickness(0, 10, 0, 0),
                        Background = new SolidColorBrush(
                          Color.FromRgb(56, 221, 245)),
                        Foreground = Brushes.Black,
                        FontWeight = FontWeights.SemiBold
                    };

                    connectButton.Click += async (_, _) =>
                    {
                        if (network.IsConnected)
                            return;
                        connectButton.IsEnabled = false;
                        connectButton.Content = "Connecting...";

                        try
                        {
                            bool connected;

                            if (!string.IsNullOrWhiteSpace(network.ProfileName))
                            {
                                connected = await _wifiService
                                    .ConnectToSavedNetworkAsync(network.ProfileName);
                            }
                            else if (network.IsSecure)
                            {
                                var passwordWindow = new WifiPasswordWindow(network.SSID);

                                if (passwordWindow.ShowDialog() != true)
                                    return;

                                connected = await _wifiService.ConnectToNewNetworkAsync(
                                    network.SSID,
                                    passwordWindow.NetworkPassword);
                            }
                            else
                            {
                                MessageBox.Show(
                                    "Open network connection is not supported yet.",
                                    "Lyrica Wi-Fi");

                                return;
                            }

                            connectButton.Content = connected
                                ? "Connecting..."
                                : "Connection Failed";
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.Message, "Connection Error");
                        }
                        finally
                        {
                            connectButton.IsEnabled = true;

                            if (connectButton.Content?.ToString() == "Connecting...")
                                connectButton.Content = "Connect";
                        }
                    };

                    content.Children.Add(connectButton);

                    card.Child = content;
                    NetworkListPanel.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Wi-Fi Scan Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                RefreshButton.IsEnabled = true;
                RefreshButton.Content = "⟳ Refresh";
            }
        }
    }
}
