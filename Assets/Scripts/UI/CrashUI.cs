using MudRider.Bike;
using MudRider.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    public class CrashUI : UIScreen
    {
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI reasonLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button respawnButton;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button mainMenuButton;

        private LevelManager _manager;

        public void Bind(LevelManager manager)
        {
            _manager = manager;
            restartButton?.onClick.AddListener(() => _manager.Restart());
            respawnButton?.onClick.AddListener(() => _manager.RespawnAtCheckpoint());
            reviveButton?.onClick.AddListener(() => _manager.TryReviveWithAd());
            mainMenuButton?.onClick.AddListener(() => _manager.GoToMainMenu());
        }

        public void Show(CrashReason reason, bool canRespawn, bool canRevive)
        {
            if (titleLabel != null) titleLabel.text = "CRASHED!";
            if (reasonLabel != null) reasonLabel.text = Describe(reason);
            if (respawnButton != null) respawnButton.gameObject.SetActive(canRespawn);
            if (reviveButton != null) reviveButton.gameObject.SetActive(canRevive);
            Show();
        }

        private static string Describe(CrashReason reason)
        {
            switch (reason)
            {
                case CrashReason.HeadImpact: return "Your rider hit their head. Keep the bike level when you land!";
                case CrashReason.UpsideDown: return "The bike flipped over. Use lean to level out in the air.";
                case CrashReason.HardLanding:
                case CrashReason.BodyImpact: return "That landing was too hard. Try landing on both wheels.";
                case CrashReason.Hazard: return "You hit a dangerous obstacle. Jump over it next time!";
                case CrashReason.FellOffTrack: return "You fell off the track. Build more speed before the gap.";
                default: return "Better luck next time!";
            }
        }
    }
}
