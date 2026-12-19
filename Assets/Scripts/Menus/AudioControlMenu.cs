using Assets.Scripts.System;

namespace Assets.Scripts.Menus
{
    internal class AudioControlMenu : IMenu
    {
        private MenuController _menuController;

        public MenuDefinition BuildMenu(MenuController menuController)
        {
            _menuController = menuController;
            GameAudioSettings.EnsureLoaded();

            return new MenuDefinition
            {
                BackgroundFilename = "6audcon1",
                MenuItems = new MenuItem[] {
                    new MenuBlank(),
                    new MenuButton("Music Level", GameAudioSettings.FormatLevel(GameAudioSettings.MusicLevel), CycleMusic),
                    new MenuBlank(),
                    new MenuBlank(),
                    new MenuButton("SFX Level", GameAudioSettings.FormatLevel(GameAudioSettings.SfxLevel), CycleSfx),
                    new MenuBlank(),
                    new MenuBlank(),
                    new MenuButton("Voice Level", GameAudioSettings.FormatLevel(GameAudioSettings.VoiceLevel), CycleVoice),
                    new MenuBlank(),
                    new MenuBlank(),
                    new MenuButton("Back", "", Back)
                }
            };
        }

        private void CycleMusic()
        {
            GameAudioSettings.CycleMusic();
            _menuController.Redraw();
        }

        private void CycleSfx()
        {
            GameAudioSettings.CycleSfx();
            _menuController.Redraw();
        }

        private void CycleVoice()
        {
            GameAudioSettings.CycleVoice();
            _menuController.Redraw();
        }

        public void Back()
        {
            _menuController.ShowMenu<OptionsMenu>();
        }
    }
}
