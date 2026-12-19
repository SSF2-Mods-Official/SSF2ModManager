using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using Orientation = System.Windows.Controls.Orientation;

namespace SSF2ModManager.Dialogs
{
    /// <summary>
    /// Shown when the SWF security audit flags a mod or expansion file so the user
    /// can either cancel (recommended) or proceed anyway for a known false positive.
    /// </summary>
    public sealed class SecurityAuditPromptDialog : Window
    {
        public bool ProceedAnyway { get; private set; }

        public SecurityAuditPromptDialog(string targetLabel, IReadOnlyList<string> hits)
        {
            Title = "Security Audit Warning";
            Width = 500;
            SizeToContent = SizeToContent.Height;
            MaxHeight = 520;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            SetResourceReference(BackgroundProperty, "BackgroundBrush");
            SetResourceReference(ForegroundProperty, "TextPrimaryBrush");

            var root = new StackPanel { Margin = new Thickness(18) };

            var heading = new TextBlock
            {
                Text = $"Security audit flagged {targetLabel}",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            heading.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            root.Children.Add(heading);

            var desc = new TextBlock
            {
                Text = "The following potentially risky API names or entries were detected inside this file. This can be a false positive in some mods, or it could indicate unsafe code.",
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            desc.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            root.Children.Add(desc);

            var listBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 12),
                MaxHeight = 160
            };
            listBorder.SetResourceReference(Border.BackgroundProperty, "CardBrush");

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            var hitsText = new TextBlock
            {
                Text = string.Join("\n", hits),
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            };
            hitsText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            scroll.Content = hitsText;
            listBorder.Child = scroll;
            root.Children.Add(listBorder);

            var footnote = new TextBlock
            {
                Text = "Only click Proceed anyway if you trust this mod. Proceeding approves this exact file by its SHA-256 hash.",
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16)
            };
            footnote.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            root.Children.Add(footnote);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            };

            var btnProceed = new Button
            {
                Content = "Proceed anyway",
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 0, 8, 0)
            };
            btnProceed.SetResourceReference(StyleProperty, "ModernButton");
            btnProceed.Click += (_, _) =>
            {
                ProceedAnyway = true;
                DialogResult = true;
            };
            buttons.Children.Add(btnProceed);

            var btnCancel = new Button
            {
                Content = "Cancel (Recommended)",
                Padding = new Thickness(14, 8, 14, 8),
                IsDefault = true,
                IsCancel = true
            };
            btnCancel.SetResourceReference(StyleProperty, "AccentButton");
            btnCancel.Click += (_, _) =>
            {
                ProceedAnyway = false;
                DialogResult = false;
            };
            buttons.Children.Add(btnCancel);

            root.Children.Add(buttons);
            Content = root;
        }
    }
}
