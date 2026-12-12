#nullable enable
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BeatSaberMarkupLanguage.Attributes;

namespace DocsShowcase.UI
{
    /// <summary>
    /// Matches the Gameplay Setup -> Mods tab from the 'Your First Mod' walkthrough guide.
    /// Open Solo -> Gameplay Setup -> Mods -> ComboMilestone and press F9 to capture 04-gameplay-setup-tab.png.
    /// </summary>
    internal sealed class ComboMilestoneTab : INotifyPropertyChanged
    {
        private bool _enabled = true;
        private int _milestoneInterval = 25;
        private bool _showMilestoneBanner = true;

        public event PropertyChangedEventHandler? PropertyChanged;

        [UIValue("enabled")]
        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(SummaryText));
            }
        }

        [UIValue("milestone-interval")]
        public int MilestoneInterval
        {
            get => _milestoneInterval;
            set
            {
                if (_milestoneInterval == value) return;
                _milestoneInterval = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(SummaryText));
            }
        }

        [UIValue("show-milestone-banner")]
        public bool ShowMilestoneBanner
        {
            get => _showMilestoneBanner;
            set
            {
                if (_showMilestoneBanner == value) return;
                _showMilestoneBanner = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(SummaryText));
            }
        }

        [UIValue("summary-text")]
        public string SummaryText => _enabled
            ? $"<color=#7CFC8A>Active</color> · Every {_milestoneInterval} combo · Banner {(_showMilestoneBanner ? "ON" : "OFF")}"
            : "<color=#FF6B6B>Paused</color> · Enable to announce milestones";

        private void NotifyPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
