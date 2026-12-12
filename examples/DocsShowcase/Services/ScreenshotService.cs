#nullable enable
using System;
using System.Collections;
using System.IO;
using DocsShowcase.UI;
using IPA.Utilities;
using SiraUtil.Logging;
using UnityEngine;
using Zenject;

namespace DocsShowcase.Services
{
    internal sealed class ScreenshotService : ITickable, IDisposable
    {
        private readonly ScreenshotRunner _runner;
        private readonly SiraLog _log;
        private readonly GameplaySetupViewController? _gameplaySetupViewController;

        private DocsShowcaseViewController? _activeShowcase;
        private Coroutine? _activeCoroutine;
        private bool _isCapturing;

        public string OutputDirectory { get; }

        public ScreenshotService(
            ScreenshotRunner runner,
            SiraLog log,
            [InjectOptional] GameplaySetupViewController? gameplaySetupViewController = null)
        {
            _runner = runner;
            _log = log;
            _gameplaySetupViewController = gameplaySetupViewController;
            OutputDirectory = Path.Combine(UnityGame.UserDataPath, "DocsShowcase", "screenshots");
        }

        public void SetActiveShowcase(DocsShowcaseViewController? showcase)
        {
            _activeShowcase = showcase;
        }

        public void Tick()
        {
            if (_isCapturing)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                CaptureSingleHotkey();
            }
            else if (Input.GetKeyDown(KeyCode.F10))
            {
                if (_activeShowcase != null && _activeShowcase.isActiveAndEnabled)
                {
                    CaptureAllShowcaseTabs(_activeShowcase);
                }
                else
                {
                    _log.Info("Open 'Docs Showcase' from the Main Menu before pressing F10 to auto-capture all 3 tabs.");
                }
            }
        }

        public void CaptureSingleFromShowcase(DocsShowcaseViewController showcase)
        {
            if (_isCapturing || _runner == null)
            {
                return;
            }

            string fileName = $"capture-{DateTime.Now:yyyyMMdd-HHmmss}.png";
            _activeCoroutine = _runner.StartCoroutine(CaptureSingleCoroutine(fileName, showcase, hideFooter: true));
        }

        public void CaptureAllShowcaseTabs(DocsShowcaseViewController showcase)
        {
            if (_isCapturing || _runner == null)
            {
                return;
            }

            _activeCoroutine = _runner.StartCoroutine(CaptureAllShowcaseCoroutine(showcase));
        }

        public void Dispose()
        {
            if (_activeCoroutine != null && _runner != null)
            {
                _runner.StopCoroutine(_activeCoroutine);
                _activeCoroutine = null;
            }

            _isCapturing = false;
            _activeShowcase = null;
        }

        private void CaptureSingleHotkey()
        {
            if (_runner == null)
            {
                return;
            }

            if (_activeShowcase != null && _activeShowcase.isActiveAndEnabled)
            {
                CaptureSingleFromShowcase(_activeShowcase);
                return;
            }

            bool inGameplaySetup = _gameplaySetupViewController != null && _gameplaySetupViewController.isActiveAndEnabled;
            string fileName = inGameplaySetup
                ? "04-gameplay-setup-tab.png"
                : $"shot-{DateTime.Now:yyyyMMdd-HHmmss}.png";

            _activeCoroutine = _runner.StartCoroutine(CaptureSingleCoroutine(fileName, showcase: null, hideFooter: false));
        }

        private IEnumerator CaptureSingleCoroutine(string fileName, DocsShowcaseViewController? showcase, bool hideFooter)
        {
            _isCapturing = true;

            try
            {
                if (hideFooter && showcase != null)
                {
                    showcase.SetCaptureFooterVisible(false);
                    // Allow Unity to finish redrawing without the capture toolbar
                    yield return null;
                    yield return null;
                }

                yield return new WaitForEndOfFrame();

                string? savedPath = CaptureFrameToPng(fileName);

                if (hideFooter && showcase != null)
                {
                    showcase.SetCaptureFooterVisible(true);
                }

                if (savedPath != null && showcase != null)
                {
                    showcase.SetCaptureStatus($"Saved {fileName} -> {OutputDirectory}");
                }
            }
            finally
            {
                if (hideFooter && showcase != null)
                {
                    showcase.SetCaptureFooterVisible(true);
                }

                _isCapturing = false;
                _activeCoroutine = null;
            }
        }

        private IEnumerator CaptureAllShowcaseCoroutine(DocsShowcaseViewController showcase)
        {
            _isCapturing = true;

            try
            {
                showcase.CloseDemoModal();
                showcase.SetCaptureFooterVisible(false);

                // Shot 1: Tab 0 — Controls Gallery (HUD hidden for spotless center shot)
                showcase.SetHudVisible(false);
                showcase.SelectTab(0);
                yield return WaitFrames(4);
                yield return new WaitForEndOfFrame();
                CaptureFrameToPng("01-bsml-controls.png");

                // Shot 2: Tab 1 — Layout Before/After
                showcase.SelectTab(1);
                yield return WaitFrames(4);
                yield return new WaitForEndOfFrame();
                CaptureFrameToPng("02-bsml-layouts.png");

                // Shot 3: Tab 2 — Floating HUD (with real FloatingScreen spawned)
                showcase.SelectTab(2);
                showcase.SetHudVisible(true);
                yield return WaitFrames(6);
                yield return new WaitForEndOfFrame();
                CaptureFrameToPng("03-floating-hud.png");

                showcase.SetCaptureFooterVisible(true);
                showcase.SetCaptureStatus($"Saved 01..03 PNGs -> {OutputDirectory}");
                _log.Info($"Auto-Capture complete! All 3 screenshots saved to: {OutputDirectory}");
            }
            finally
            {
                if (showcase != null)
                {
                    showcase.SetCaptureFooterVisible(true);
                }

                _isCapturing = false;
                _activeCoroutine = null;
            }
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private string? CaptureFrameToPng(string fileName)
        {
            Texture2D? texture = null;
            try
            {
                Directory.CreateDirectory(OutputDirectory);
                string fullPath = Path.Combine(OutputDirectory, fileName);

                texture = ScreenCapture.CaptureScreenshotAsTexture();
                if (texture == null)
                {
                    // Fallback to direct ReadPixels if ScreenCaptureAsTexture returns null
                    texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    texture.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
                    texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                }

                byte[] pngBytes = ImageConversion.EncodeToPNG(texture);
                File.WriteAllBytes(fullPath, pngBytes);

                _log.Info($"Saved screenshot ({texture.width}x{texture.height}): {fullPath}");
                return fullPath;
            }
            catch (Exception ex)
            {
                _log.Error($"Failed to capture screenshot '{fileName}': {ex}");
                return null;
            }
            finally
            {
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
            }
        }
    }
}
