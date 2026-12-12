#nullable enable
using System.Collections.Generic;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.FloatingScreen;
using BeatSaberMarkupLanguage.ViewControllers;
using DocsShowcase.Services;
using HMUI;
using SiraUtil.Logging;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace DocsShowcase.UI
{
    [ViewDefinition("DocsShowcase.UI.DocsShowcaseViewController.bsml")]
    internal sealed class DocsShowcaseViewController : BSMLAutomaticViewController
    {
        private static readonly Vector2 FloatingHudSize = new Vector2(68f, 22f);
        private static readonly Vector3 DefaultHudPosition = new Vector3(1.85f, 2.05f, 3.10f);
        private static readonly Quaternion DefaultHudRotation = Quaternion.Euler(6f, 24f, 0f);
        private static readonly Color DefaultAccentColor = new Color(0f, 0.898f, 1f, 1f);

        private FloatingHudViewController _floatingHudViewController = null!;
        private ScreenshotService _screenshotService = null!;
        private SiraLog _log = null!;

        [UIComponent("tab-selector")]
        private readonly TabSelector _tabSelector = null!;

        [UIObject("tab-controls")]
        private readonly GameObject _tabControls = null!;

        [UIObject("tab-layouts")]
        private readonly GameObject _tabLayouts = null!;

        [UIObject("tab-hud")]
        private readonly GameObject _tabHud = null!;

        [UIObject("capture-footer")]
        private readonly GameObject _captureFooter = null!;

        [UIComponent("demo-modal")]
        private readonly ModalView _demoModal = null!;

        private FloatingScreen? _floatingScreen;

        // Tab 1: Controls Gallery state
        private bool _demoEnabled = true;
        private int _demoSlider = 75;
        private int _demoIncrement = 25;
        private string _demoPreset = "Balanced";
        private string _demoTag = "BS-1.40.8";
        private Color _demoColor = DefaultAccentColor;

        // Tab 3: Floating HUD state
        private bool _hudVisible;
        private bool _hudShowHandle = true;
        private bool _hudFlatMode = true;
        private Vector3 _hudPosition = DefaultHudPosition;
        private Quaternion _hudRotation = DefaultHudRotation;

        // Bottom Capture Footer state
        private string _captureStatusTitle = "Ready (F9 Shot · F10 All)";
        private string _captureStatusPath = string.Empty;

        [Inject]
        public void Construct(
            FloatingHudViewController floatingHudViewController,
            ScreenshotService screenshotService,
            SiraLog log)
        {
            _floatingHudViewController = floatingHudViewController;
            _screenshotService = screenshotService;
            _log = log;
            _captureStatusPath = screenshotService.OutputDirectory;
        }

        // --- Tab 1 Bindings ---

        [UIValue("controls-summary")]
        public string ControlsSummary => _demoEnabled
            ? $"<color=#7CFC8A>ON</color> · {_demoPreset} · {_demoSlider}% · Every {_demoIncrement}x"
            : "<color=#FF6B6B>OFF</color> · Showcase Effect Disabled";

        [UIValue("demo-enabled")]
        public bool DemoEnabled
        {
            get => _demoEnabled;
            set
            {
                if (_demoEnabled == value) return;
                _demoEnabled = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(ControlsSummary));
            }
        }

        [UIValue("demo-slider")]
        public int DemoSlider
        {
            get => _demoSlider;
            set
            {
                if (_demoSlider == value) return;
                _demoSlider = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(ControlsSummary));
            }
        }

        [UIValue("demo-increment")]
        public int DemoIncrement
        {
            get => _demoIncrement;
            set
            {
                if (_demoIncrement == value) return;
                _demoIncrement = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(ControlsSummary));
            }
        }

        [UIValue("preset-options")]
        public List<object> PresetOptions { get; } = new List<object>
        {
            "Balanced",
            "Low Latency",
            "High Quality",
            "Cinematic"
        };

        [UIValue("demo-preset")]
        public string DemoPreset
        {
            get => _demoPreset;
            set
            {
                if (_demoPreset == value) return;
                _demoPreset = value;
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(ControlsSummary));
            }
        }

        [UIValue("demo-tag")]
        public string DemoTag
        {
            get => _demoTag;
            set
            {
                string sanitized = string.IsNullOrWhiteSpace(value) ? "BS-1.40.8" : value.Trim();
                if (_demoTag == sanitized) return;
                _demoTag = sanitized;
                NotifyPropertyChanged();
            }
        }

        [UIValue("demo-color")]
        public Color DemoColor
        {
            get => _demoColor;
            set
            {
                if (_demoColor == value) return;
                _demoColor = value;
                NotifyPropertyChanged();
            }
        }

        [UIAction("format-percent")]
        private string FormatPercent(int value) => value == 0 ? "Off" : $"{value}%";

        [UIAction("apply-controls")]
        private void OnApplyControls()
        {
            SetCaptureStatus($"Applied preset '{_demoPreset}' ({_demoSlider}%)");
        }

        [UIAction("reset-controls")]
        private void OnResetControls()
        {
            _demoEnabled = true;
            _demoSlider = 75;
            _demoIncrement = 25;
            _demoPreset = "Balanced";
            _demoTag = "BS-1.40.8";
            _demoColor = DefaultAccentColor;

            NotifyPropertyChanged(nameof(DemoEnabled));
            NotifyPropertyChanged(nameof(DemoSlider));
            NotifyPropertyChanged(nameof(DemoIncrement));
            NotifyPropertyChanged(nameof(DemoPreset));
            NotifyPropertyChanged(nameof(DemoTag));
            NotifyPropertyChanged(nameof(DemoColor));
            NotifyPropertyChanged(nameof(ControlsSummary));

            SetCaptureStatus("Controls Gallery reset to defaults");
        }

        // --- Tab 2 Bindings ---

        [UIAction("layout-demo-noop")]
        private void OnLayoutDemoNoop()
        {
            SetCaptureStatus("Before panel demonstrates unfixed BSML pitfalls");
        }

        [UIAction("layout-demo-apply")]
        private void OnLayoutDemoApply()
        {
            SetCaptureStatus("Fixed layout: child-expand-height=false + scroll-view");
        }

        [UIAction("layout-demo-reset")]
        private void OnLayoutDemoReset()
        {
            SetCaptureStatus("Fixed layout buttons stay compact & centered");
        }

        // --- Tab 3 Bindings ---

        [UIValue("hud-visible")]
        public bool HudVisible
        {
            get => _hudVisible;
            set => SetHudVisible(value);
        }

        [UIValue("hud-show-handle")]
        public bool HudShowHandle
        {
            get => _hudShowHandle;
            set
            {
                if (_hudShowHandle == value) return;
                _hudShowHandle = value;
                ApplyFloatingScreenOptions();
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(HudStatusLine));
            }
        }

        [UIValue("hud-flat-mode")]
        public bool HudFlatMode
        {
            get => _hudFlatMode;
            set
            {
                if (_hudFlatMode == value) return;
                _hudFlatMode = value;
                ApplyFloatingScreenOptions();
                NotifyPropertyChanged();
                NotifyPropertyChanged(nameof(HudStatusLine));
            }
        }

        [UIValue("hud-status-line")]
        public string HudStatusLine => _hudVisible
            ? $"<color=#7CFC8A>Floating HUD Active</color> · Handle {(_hudShowHandle ? "ON" : "OFF")} · {(_hudFlatMode ? "Radius 0 (Flat)" : "Radius 140 (Curved)")}"
            : "<color=#A8B6C8>Floating HUD Hidden</color> · Toggle on to spawn to the upper-right";

        [UIValue("hud-pose-readout")]
        public string HudPoseReadout =>
            $"World Pos: ({_hudPosition.x:F2}, {_hudPosition.y:F2}, {_hudPosition.z:F2}) · Rot: ({_hudRotation.eulerAngles.x:F0}, {_hudRotation.eulerAngles.y:F0}, {_hudRotation.eulerAngles.z:F0})";

        [UIValue("hud-toggle-btn-text")]
        public string HudToggleButtonText => _hudVisible ? "Hide Floating HUD" : "Spawn Floating HUD";

        [UIAction("toggle-hud-clicked")]
        private void OnToggleHudClicked()
        {
            SetHudVisible(!_hudVisible);
        }

        [UIAction("reset-hud-pose")]
        private void OnResetHudPose()
        {
            _hudPosition = DefaultHudPosition;
            _hudRotation = DefaultHudRotation;

            if (_floatingScreen != null)
            {
                _floatingScreen.ScreenPosition = _hudPosition;
                _floatingScreen.ScreenRotation = _hudRotation;
            }

            _floatingHudViewController.UpdateState(_hudShowHandle, _hudFlatMode, _hudPosition);
            NotifyPropertyChanged(nameof(HudPoseReadout));
            SetCaptureStatus("Reset Floating HUD to default upper-right pose");
        }

        // --- Bottom Footer Bindings ---

        [UIValue("capture-status-title")]
        public string CaptureStatusTitle => _captureStatusTitle;

        [UIValue("capture-status-path")]
        public string CaptureStatusPath => _captureStatusPath;

        [UIAction("capture-single")]
        private void OnCaptureSingleClicked()
        {
            _screenshotService.CaptureSingleFromShowcase(this);
        }

        [UIAction("capture-all")]
        private void OnCaptureAllClicked()
        {
            _screenshotService.CaptureAllShowcaseTabs(this);
        }

        // --- Lifecycle ---

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);

            _screenshotService.SetActiveShowcase(this);

            if (_tabSelector != null && _tabSelector.TextSegmentedControl != null)
            {
                _tabSelector.TextSegmentedControl.didSelectCellEvent -= OnTabSelected;
                _tabSelector.TextSegmentedControl.didSelectCellEvent += OnTabSelected;
            }

            if (_floatingScreen != null)
            {
                _floatingScreen.gameObject.SetActive(_hudVisible);
            }

            _captureStatusPath = _screenshotService.OutputDirectory;
            NotifyPropertyChanged(nameof(CaptureStatusTitle));
            NotifyPropertyChanged(nameof(CaptureStatusPath));
            ForceRebuildLayout();
        }

        protected override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling)
        {
            if (_tabSelector != null && _tabSelector.TextSegmentedControl != null)
            {
                _tabSelector.TextSegmentedControl.didSelectCellEvent -= OnTabSelected;
            }

            CloseDemoModal();
            SetCaptureFooterVisible(true);

            if (_floatingScreen != null)
            {
                _floatingScreen.gameObject.SetActive(false);
            }

            _screenshotService.SetActiveShowcase(null);

            base.DidDeactivate(removedFromHierarchy, screenSystemDisabling);
        }

        protected override void OnDestroy()
        {
            if (_floatingScreen != null)
            {
                _floatingScreen.HandleReleased -= OnFloatingScreenHandleReleased;
                Destroy(_floatingScreen.gameObject);
                _floatingScreen = null;
            }

            base.OnDestroy();
        }

        // --- Public Control Helpers (used by ScreenshotService Auto-Capture) ---

        public void SelectTab(int index)
        {
            if (_tabSelector != null && _tabSelector.TextSegmentedControl != null)
            {
                _tabSelector.TextSegmentedControl.SelectCellWithNumber(index);
            }

            if (_tabControls != null) _tabControls.SetActive(index == 0);
            if (_tabLayouts != null) _tabLayouts.SetActive(index == 1);
            if (_tabHud != null) _tabHud.SetActive(index == 2);

            ForceRebuildLayout();
        }

        public void SetHudVisible(bool visible)
        {
            _hudVisible = visible;

            if (visible)
            {
                EnsureFloatingScreenCreated();
            }

            if (_floatingScreen != null)
            {
                _floatingScreen.gameObject.SetActive(visible);
                ApplyFloatingScreenOptions();
            }

            NotifyPropertyChanged(nameof(HudVisible));
            NotifyPropertyChanged(nameof(HudStatusLine));
            NotifyPropertyChanged(nameof(HudToggleButtonText));
        }

        public void SetCaptureFooterVisible(bool visible)
        {
            if (_captureFooter != null)
            {
                _captureFooter.SetActive(visible);
            }
        }

        public void CloseDemoModal()
        {
            if (_demoModal != null && _demoModal.isShown)
            {
                _demoModal.Hide(animated: false);
            }
        }

        public void SetCaptureStatus(string title)
        {
            _captureStatusTitle = title;
            _captureStatusPath = _screenshotService.OutputDirectory;
            NotifyPropertyChanged(nameof(CaptureStatusTitle));
            NotifyPropertyChanged(nameof(CaptureStatusPath));
        }

        private void EnsureFloatingScreenCreated()
        {
            if (_floatingScreen != null)
            {
                return;
            }

            _floatingScreen = FloatingScreen.CreateFloatingScreen(
                screenSize: FloatingHudSize,
                createHandle: true,
                position: _hudPosition,
                rotation: _hudRotation,
                curvatureRadius: _hudFlatMode ? 0f : 140f,
                hasBackground: false);

            _floatingScreen.name = "DocsShowcase.FloatingHudScreen";
            _floatingScreen.HandleSide = FloatingScreen.Side.Bottom;
            _floatingScreen.HighlightHandle = true;
            _floatingScreen.ShowHandle = _hudShowHandle;
            _floatingScreen.HandleReleased += OnFloatingScreenHandleReleased;

            _floatingHudViewController.UpdateState(_hudShowHandle, _hudFlatMode, _hudPosition);
            _floatingScreen.SetRootViewController(_floatingHudViewController, AnimationType.None);

            _log.Info($"Spawned FloatingScreen HUD at {_hudPosition} (size={FloatingHudSize}).");
        }

        private void ApplyFloatingScreenOptions()
        {
            if (_floatingScreen != null)
            {
                _floatingScreen.ShowHandle = _hudShowHandle;
                _floatingScreen.HandleSide = FloatingScreen.Side.Bottom;

                if (_floatingScreen.TryGetComponent(out CurvedCanvasSettings curved))
                {
                    curved.SetRadius(_hudFlatMode ? 0f : 140f);
                }
            }

            _floatingHudViewController.UpdateState(_hudShowHandle, _hudFlatMode, _hudPosition);
        }

        private void OnFloatingScreenHandleReleased(object sender, FloatingScreenHandleEventArgs args)
        {
            _hudPosition = args.Position;
            _hudRotation = args.Rotation;
            _floatingHudViewController.UpdateState(_hudShowHandle, _hudFlatMode, _hudPosition);
            NotifyPropertyChanged(nameof(HudPoseReadout));
        }

        private void OnTabSelected(SegmentedControl segmentedControl, int index)
        {
            ForceRebuildLayout();
        }

        private void ForceRebuildLayout()
        {
            if (rectTransform != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
            }
        }
    }
}
