#nullable enable
using HMUI;
using Zenject;

namespace DocsShowcase.UI
{
    internal sealed class DocsShowcaseFlowCoordinator : FlowCoordinator
    {
        private MainFlowCoordinator _mainFlowCoordinator = null!;
        private DocsShowcaseViewController _mainViewController = null!;

        [Inject]
        public void Construct(
            MainFlowCoordinator mainFlowCoordinator,
            DocsShowcaseViewController mainViewController)
        {
            _mainFlowCoordinator = mainFlowCoordinator;
            _mainViewController = mainViewController;
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                SetTitle("Docs Showcase");
                showBackButton = true;
            }

            if (addedToHierarchy)
            {
                ProvideInitialViewControllers(_mainViewController);
            }
        }

        protected override void BackButtonWasPressed(ViewController topViewController)
        {
            _mainFlowCoordinator.DismissFlowCoordinator(this);
        }
    }
}
