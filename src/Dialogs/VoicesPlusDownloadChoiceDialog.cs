using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using Orientation = System.Windows.Controls.Orientation;

namespace SSF2ModManager.Dialogs
{
    public enum VoicesPlusDownloadChoice
    {
        Cancel,
        Compact,
        GameBanana
    }

    /// <summary>
    /// Lets the user choose between the Compact Google Drive release and the normal GameBanana download
    /// when downloading Alternate Voices Plus from Download Mods.
    /// </summary>
    public sealed class VoicesPlusDownloadChoiceDialog : Window
    {
        public VoicesPlusDownloadChoice Choice { get; private set; } = VoicesPlusDownloadChoice.Cancel;

        public VoicesPlusDownloadChoiceDialog()
        {
            Title = "Download Alternate Voices Plus";
            Width = 460;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            SetResourceReference(BackgroundProperty, "BackgroundBrush");
            SetResourceReference(ForegroundProperty, "TextPrimaryBrush");

            var root = new StackPanel { Margin = new Thickness(18) };

            var heading = new TextBlock
            {
                Text = "Choose which version of Alternate Voices Plus to download:",
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            heading.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            root.Children.Add(heading);

            var compactNote = new TextBlock
            {
                Text = "• Download Compact Version: Smaller (~247 MB) Google Drive download that unpacks automatically inside Mod Manager.",
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            compactNote.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            root.Children.Add(compactNote);

            var gbNote = new TextBlock
            {
                Text = "• Download GameBanana Version: Standard GameBanana download process.",
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16)
            };
            gbNote.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            root.Children.Add(gbNote);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Vertical
            };

            var btnCompact = new Button
            {
                Content = "Download Compact Version",
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 0, 8),
                IsDefault = true
            };
            btnCompact.SetResourceReference(StyleProperty, "AccentButton");
            btnCompact.Click += (_, _) =>
            {
                Choice = VoicesPlusDownloadChoice.Compact;
                DialogResult = true;
            };
            buttons.Children.Add(btnCompact);

            var btnGameBanana = new Button
            {
                Content = "Download GameBanana Version",
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 0, 8)
            };
            btnGameBanana.SetResourceReference(StyleProperty, "ModernButton");
            btnGameBanana.Click += (_, _) =>
            {
                Choice = VoicesPlusDownloadChoice.GameBanana;
                DialogResult = true;
            };
            buttons.Children.Add(btnGameBanana);

            var btnCancel = new Button
            {
                Content = "Cancel",
                Padding = new Thickness(14, 7, 14, 7),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                IsCancel = true
            };
            btnCancel.SetResourceReference(StyleProperty, "ModernButton");
            btnCancel.Click += (_, _) =>
            {
                Choice = VoicesPlusDownloadChoice.Cancel;
                DialogResult = false;
            };
            buttons.Children.Add(btnCancel);

            root.Children.Add(buttons);
            Content = root;
        }
    }
}
