#nullable enable
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using UnityEngine;

namespace DocsShowcase.UI
{
    [ViewDefinition("DocsShowcase.UI.FloatingHudViewController.bsml")]
    internal sealed class FloatingHudViewController : BSMLAutomaticViewController
    {
        private bool _handleEnabled = true;
        private bool _flatMode = true;
        private Vector3 _worldPosition = new Vector3(1.85f, 2.05f, 3.10f);

        [UIValue("hud-detail-line")]
        public string HudDetailLine =>
            $"FloatingScreen HUD · Grab handle {(_handleEnabled ? "<color=#7CFC8A>enabled</color>" : "<color=#FFB86C>hidden</color>")} · {(_flatMode ? "Radius 0 (Flat)" : "Radius 140 (Curved)")}";

        [UIValue("hud-coords-line")]
        public string HudCoordsLine =>
            $"World Pos ({_worldPosition.x:F2}, {_worldPosition.y:F2}, {_worldPosition.z:F2}) · Size 68 x 22";

        public void UpdateState(bool handleEnabled, bool flatMode, Vector3 worldPosition)
        {
            _handleEnabled = handleEnabled;
            _flatMode = flatMode;
            _worldPosition = worldPosition;

            NotifyPropertyChanged(nameof(HudDetailLine));
            NotifyPropertyChanged(nameof(HudCoordsLine));
        }
    }
}
