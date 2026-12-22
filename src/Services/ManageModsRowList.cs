using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Virtualized Manage Mods section list. First paint builds only the rows in view.
    /// See Dev Wiki manage-mods.
    /// </summary>
    public class ManageModsRowList : System.Windows.Controls.ListBox
    {
        public const int FirstPaintCap = 24;

        public Func<object, UIElement>? CardFactory { get; set; }

        public int CardsBuilt { get; private set; }

        public ManageModsRowList()
        {
            VirtualizingPanel.SetIsVirtualizing(this, true);
            VirtualizingPanel.SetVirtualizationMode(this, VirtualizationMode.Recycling);
            VirtualizingPanel.SetScrollUnit(this, ScrollUnit.Pixel);
            ScrollViewer.SetCanContentScroll(this, true);
            ScrollViewer.SetHorizontalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
            BorderThickness = new Thickness(0);
            Background = System.Windows.Media.Brushes.Transparent;
            HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch;
        }

        /// <summary>Rows a submenu may build before the first paint. Never the whole list.</summary>
        public static int RowsForFirstPaint(int total)
        {
            if (total <= 0)
                return 0;
            return Math.Min(FirstPaintCap, total);
        }

        public static bool BuiltEveryRowBeforePaint(int built, int total) =>
            total > FirstPaintCap && built >= total;

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            if (element is not System.Windows.Controls.ListBoxItem row || CardFactory == null)
                return;
            CardsBuilt++;
            row.Content = CardFactory(item);
            row.HorizontalContentAlignment = System.Windows.HorizontalAlignment.Stretch;
            var indent = item is ExpansionModEntry entry && !string.IsNullOrWhiteSpace(entry.AltOf) ? 18 : 0;
            row.Margin = new Thickness(indent, 0, 0, 4);
            row.Padding = new Thickness(0);
            row.BorderThickness = new Thickness(0);
            row.Background = System.Windows.Media.Brushes.Transparent;
        }

        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            if (element is System.Windows.Controls.ListBoxItem row)
                row.Content = null;
            base.ClearContainerForItemOverride(element, item);
        }
    }
}
