#nullable enable
using DocsShowcase.Services;
using DocsShowcase.UI;
using Zenject;

namespace DocsShowcase.Installers
{
    internal sealed class DocsShowcaseMenuInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.Bind<DocsShowcaseViewController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<FloatingHudViewController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<DocsShowcaseFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();

            Container.Bind<ScreenshotRunner>().FromNewComponentOnNewGameObject().AsSingle();
            Container.BindInterfacesAndSelfTo<ScreenshotService>().AsSingle();

            Container.BindInterfacesAndSelfTo<ComboMilestoneTab>().AsSingle();
            Container.BindInterfacesTo<DocsShowcaseMenuHost>().AsSingle();
        }
    }
}
