#nullable enable
using System;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using SiraUtil.Logging;
using Zenject;

namespace DocsShowcase.UI
{
    internal sealed class DocsShowcaseMenuHost : IInitializable, IDisposable
    {
        private const string ComboMilestoneTabName = "ComboMilestone";
        private const string ComboMilestoneResource = "DocsShowcase.UI.ComboMilestoneTab.bsml";

        private readonly MainFlowCoordinator _mainFlowCoordinator;
        private readonly DocsShowcaseFlowCoordinator _showcaseFlowCoordinator;
        private readonly ComboMilestoneTab _comboMilestoneTab;
        private readonly SiraLog _log;

        private MenuButton? _menuButton;

        public DocsShowcaseMenuHost(
            MainFlowCoordinator mainFlowCoordinator,
            DocsShowcaseFlowCoordinator showcaseFlowCoordinator,
            ComboMilestoneTab comboMilestoneTab,
            SiraLog log)
        {
            _mainFlowCoordinator = mainFlowCoordinator;
            _showcaseFlowCoordinator = showcaseFlowCoordinator;
            _comboMilestoneTab = comboMilestoneTab;
            _log = log;
        }

        public void Initialize()
        {
            _menuButton = new MenuButton(
                "Docs Showcase",
                "Open Beat Saber 1.40.8 BSML Showcase & Screenshot Tool (F9 / F10)",
                OnMenuButtonClicked,
                interactable: true);

            MenuButtons.Instance.RegisterButton(_menuButton);

            GameplaySetup.Instance.AddTab(
                ComboMilestoneTabName,
                ComboMilestoneResource,
                _comboMilestoneTab,
                MenuType.All);

            _log.Info("Registered 'Docs Showcase' menu button and 'ComboMilestone' Gameplay Setup tab.");
        }

        public void Dispose()
        {
            if (_menuButton != null && MenuButtons.Instance != null)
            {
                MenuButtons.Instance.UnregisterButton(_menuButton);
                _menuButton = null;
            }

            if (GameplaySetup.Instance != null)
            {
                GameplaySetup.Instance.RemoveTab(ComboMilestoneTabName);
            }
        }

        private void OnMenuButtonClicked()
        {
            if (!_mainFlowCoordinator.IsFlowCoordinatorInHierarchy(_showcaseFlowCoordinator))
            {
                _mainFlowCoordinator.PresentFlowCoordinator(_showcaseFlowCoordinator);
            }
        }
    }
}
