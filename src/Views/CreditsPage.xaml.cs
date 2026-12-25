using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SSF2ModManager.Services;

namespace SSF2ModManager.Views
{
    public partial class CreditsPage : System.Windows.Controls.UserControl
    {
        private static readonly HashSet<int> _attemptedGbIds = new();
        private bool _unloaded;

        public CreditsPage(string? shell)
        {
            InitializeComponent();
            TxtGeneral.Text = CreditsService.GeneralCreditsText();
            TxtTesters.Text = CreditsService.TestersBannerText();
            Loaded += (_, _) =>
            {
                _unloaded = false;
                Refresh(shell);
            };
            Unloaded += (_, _) => _unloaded = true;
        }

        private void Refresh(string? shell)
        {
            if (string.IsNullOrWhiteSpace(shell))
            {
                TxtEmpty.Visibility = System.Windows.Visibility.Visible;
                TxtMods.Text = "";
                return;
            }

            var entries = Render(shell);
            var missingGbIds = new List<int>();
            lock (_attemptedGbIds)
            {
                foreach (var e in entries)
                {
                    if (e.GameBananaModId > 0 && !e.HasFullGbCredits && _attemptedGbIds.Add(e.GameBananaModId))
                        missingGbIds.Add(e.GameBananaModId);
                }
            }
            if (missingGbIds.Count > 0)
                _ = BackfillGameBananaCreditsAsync(shell, missingGbIds);
        }

        private List<CreditEntry> Render(string shell)
        {
            CreditsService.Update(shell);
            var entries = CreditsService.Scan(shell)
                .Where(e => e.Enabled)
                .Where(e => !e.Section.Equals("essentials", StringComparison.OrdinalIgnoreCase))
                .ToList();

            TxtEmpty.Visibility = entries.Count == 0
                ? System.Windows.Visibility.Visible
                : System.Windows.Visibility.Collapsed;

            var sb = new StringBuilder();
            foreach (var e in entries)
            {
                var creator = string.IsNullOrWhiteSpace(e.Creator) ? "Unknown" : e.Creator;
                sb.Append("- ").Append(e.Name).Append(" — ").Append(creator)
                    .Append("  [").Append(e.Type).Append("]  (")
                    .Append(e.RelativePath).AppendLine(")");
            }
            TxtMods.Text = sb.ToString().TrimEnd();
            return entries;
        }

        private async Task BackfillGameBananaCreditsAsync(string shell, List<int> modIds)
        {
            var api = new GameBananaApiClient();
            var anyUpdated = false;
            foreach (var modId in modIds)
            {
                try
                {
                    var line = await api.GetModCreditsLineAsync(modId).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(line) && CreditsService.SaveGameBananaCredits(shell, modId, line))
                        anyUpdated = true;
                }
                catch { }
            }
            if (anyUpdated && !_unloaded)
                _ = Dispatcher.BeginInvoke(() => { if (!_unloaded) Render(shell); });
        }
    }
}
