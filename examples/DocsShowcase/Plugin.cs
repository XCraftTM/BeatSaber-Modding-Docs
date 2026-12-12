#nullable enable
using DocsShowcase.Installers;
using IPA;
using SiraUtil.Zenject;
using IPALogger = IPA.Logging.Logger;

namespace DocsShowcase
{
    [Plugin(RuntimeOptions.DynamicInit)]
    public sealed class Plugin
    {
        [Init]
        public Plugin(IPALogger logger, Zenjector zenjector)
        {
            zenjector.UseLogger(logger);
            zenjector.Install<DocsShowcaseMenuInstaller>(Location.Menu);

            logger.Info("Docs Showcase v1.0.0 initialized.");
        }

        [OnEnable]
        public void OnEnable()
        {
        }

        [OnDisable]
        public void OnDisable()
        {
        }
    }
}
