
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace liryc_music.Windows
{
    public partial class ColorPickerWindow : Window
    {
        public string SelectedColor { get; private set; } = "#00DFFF";

        public ColorPickerWindow()
        {
            InitializeComponent();
        }

        private void UpdatePreview(string hex)
        {
            try
            {
                if (!hex.StartsWith("#"))
                    hex = "#" + hex;

                if (hex.Length != 7)
                    return;

                Color color = (Color)ColorConverter.ConvertFromString(hex);

                ColorPreview.Background = new SolidColorBrush(color);
                SelectedColor = hex.ToUpperInvariant();
            }
            catch
            {
                // Abaikan input HEX yang belum valid.
            }
        }

        private void HexColorInput_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (ColorPreview == null)
                return;

            UpdatePreview(HexColorInput.Text);
        }

        private void PaletteColor_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is string hex)
            {
                HexColorInput.Text = hex;
            }
        }

        private void ApplyButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string hex = HexColorInput.Text.Trim();

            if (!hex.StartsWith("#"))
                hex = "#" + hex;

            try
            {
                if (hex.Length != 7)
                    throw new FormatException();

                ColorConverter.ConvertFromString(hex);

                SelectedColor = hex.ToUpperInvariant();

                DialogResult = true;
            }
            catch
            {
                MessageBox.Show(
                    "Please enter a valid HEX color, for example #00DFFF.",
                    "Invalid Color",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
