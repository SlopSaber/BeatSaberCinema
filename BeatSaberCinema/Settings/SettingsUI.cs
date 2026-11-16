using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.MenuButtons;

namespace BeatSaberCinema
{
    internal static class SettingsUI
    {
        private static readonly MenuButton MenuButton = new MenuButton("Cinema", "Cinema Settings", ShowFlow);

        private static SettingsFlowCoordinator? _flowCoordinator;

        public static void CreateMenu()
        {
	        Legato.Presentation.BsmlMenuButtons.Register(MenuButton);
        }

        public static void RemoveMenu()
        {
	        Legato.Presentation.BsmlMenuButtons.Unregister(MenuButton);
        }

        private static void ShowFlow()
        {
            if (_flowCoordinator == null)
            {
                _flowCoordinator = BeatSaberUI.CreateFlowCoordinator<SettingsFlowCoordinator>();
            }

            BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(_flowCoordinator);
        }
    }
}