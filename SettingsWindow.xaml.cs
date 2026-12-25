
using liryc_music.Settings;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace liryc_music.Windows
{
    public partial class SettingsWindow : Window
    {
        public event Action<Brush>? TextColorChanged;
        public event Action<Brush>? GlowColorChanged;
        public event Action<string>? GlowPresetChanged;
        public event Action<double>? GlowIntensityChanged;
        public event Action<double>? FontSizeChanged;
        public event Action<double>? BackgroundTransparencyChanged;
        public event Action<double>? AnimationSpeedChanged;

        private void CustomColorButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            var colorPicker = new ColorPickerWindow
            {
                Owner = this
            };

            if (colorPicker.ShowDialog() == true)
            {
                ChangeTextColor(colorPicker.SelectedColor);
            }
        }

        private void CustomGlowColorButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            var colorPicker = new ColorPickerWindow
            {
                Owner = this
            };

            if (colorPicker.ShowDialog() == true)
            {
                ChangeGlowColor(colorPicker.SelectedColor);
            }
        }

        public SettingsWindow(AppSettings settings)
        {
            InitializeComponent();

            GlowIntensitySlider.Value = settings.GlowIntensity;
            FontSizeSlider.Value = settings.FontSize;
            BackgroundTransparencySlider.Value = settings.BackgroundTransparency;
            AnimationSpeedSlider.Value = settings.AnimationSpeed;

            foreach (ComboBoxItem item in GlowPresetComboBox.Items)
            {
                if (item.Tag?.ToString() == settings.GlowPreset)
                {
                    GlowPresetComboBox.SelectedItem = item;
                    break;
                }
            }
        }

        private void AnimationSpeedSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            AnimationSpeedChanged?.Invoke(e.NewValue);
        }

        private void BackgroundTransparencySlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            BackgroundTransparencyChanged?.Invoke(e.NewValue);
        }

        private void FontSizeSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            FontSizeChanged?.Invoke(e.NewValue);
        }

        private void GlowIntensitySlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            GlowIntensityChanged?.Invoke(e.NewValue);
        }

        private void ChangeTextColor(string color)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(color)
            );

            TextColorChanged?.Invoke(brush);
        }

        private void ChangeGlowColor(string color)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(color)
            );

            GlowColorChanged?.Invoke(brush);
        }

        private void ChangeGlowPreset(string preset)
        {
            GlowPresetChanged?.Invoke(preset);
        }

        private void CyanButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeTextColor("#00DFFF");
        }

        private void PurpleButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeTextColor("#A477FF");
        }

        private void WhiteButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeTextColor("#FFFFFF");
        }

        private void PinkButton_Click(object sender, RoutedEventArgs e)
        {
            ChangeTextColor("#FF80AB");
        }

        private void GlowPresetComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
                {
                    if (e.AddedItems.Count > 0 &&
                        e.AddedItems[0] is ComboBoxItem item &&
                        item.Tag is string preset)
                    {
                        ChangeGlowPreset(preset);
                    }
        }
    }
}
