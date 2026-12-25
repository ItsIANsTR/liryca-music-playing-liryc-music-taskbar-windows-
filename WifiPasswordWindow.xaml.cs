using System.Windows;

namespace liryc_music.Windows
{
    public partial class WifiPasswordWindow : Window
    {
        public string NetworkPassword { get; private set; } = string.Empty;

        public WifiPasswordWindow(string networkName)
        {
            InitializeComponent();

            NetworkNameText.Text = networkName;

            ConnectButton.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(PasswordInput.Password))
                {
                    MessageBox.Show("Please enter the Wi-Fi password.");
                    return;
                }

                NetworkPassword = PasswordInput.Password;
                DialogResult = true;
                Close();
            };
        }
    }
}