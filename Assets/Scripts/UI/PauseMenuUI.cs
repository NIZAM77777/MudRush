using MudRider.Level;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    public class PauseMenuUI : UIScreen
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsUI settingsPanel;

        private LevelManager _manager;

        public void Bind(LevelManager manager)
        {
            _manager = manager;
            resumeButton?.onClick.AddListener(() => _manager.Resume());
            restartButton?.onClick.AddListener(() => _manager.Restart());
            mainMenuButton?.onClick.AddListener(() => _manager.GoToMainMenu());
            settingsButton?.onClick.AddListener(() => settingsPanel?.Show());
            if (settingsPanel != null) settingsPanel.Hide(true);
        }

        public bool SettingsOpen => settingsPanel != null && settingsPanel.IsVisible;

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.Hide();
        }

        protected override void OnShown()
        {
            if (settingsPanel != null) settingsPanel.Hide(true);
        }
    }
}
