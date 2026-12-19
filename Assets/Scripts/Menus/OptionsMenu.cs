using Assets.Scripts.Camera;
using Assets.Scripts.System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts.Menus
{
    internal class OptionsMenu : IMenu
    {
        private MenuController _menuController;

        public MenuDefinition BuildMenu(MenuController menuController)
        {
            _menuController = menuController;

            return new MenuDefinition
            {
                BackgroundFilename = "6mainmn1",
                MenuItems = new MenuItem[] {
                    new MenuButton("Abort Mission", "", AbortMission),
                    new MenuBlank(),
                    new MenuButton("Graphic Detail", "$8.98", menuController.ShowMenu<GraphicsMenu>),
                    new MenuButton("Audio Control", "$9.01", menuController.ShowMenu<AudioControlMenu>),
                    new MenuBlank(),
                    new MenuButton("Continue Mission", "", Back),
                }
            };
        }

        public void Back()
        {
            _menuController.CloseMenu();
        }

        private void AbortMission()
        {
            GameplayTime.Reset();
            Game.Instance.LevelName = null;

            CameraManager.Instance.Destroy();
            RoadManager.Reset();
            SpriteManager.Reset();
            EntityManager.Instance.Clear();

            SceneManager.LoadScene("MainMenu");
        }
    }
}
