using System.Collections.Generic;
using MudRider.Core;
using MudRider.Level;
using MudRider.Progression;
using MudRider.Utilities;
using MudRider.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{

    public class LevelTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI numberLabel;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI bestTimeLabel;
        [SerializeField] private StarDisplay stars;
        [SerializeField] private Image[] difficultyPips;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject comingSoonLabel;
        [SerializeField] private Color unlockedColor = new Color(0.18f, 0.26f, 0.16f);
        [SerializeField] private Color lockedColor = new Color(0.12f, 0.14f, 0.12f);
        [SerializeField] private Color completedColor = new Color(0.22f, 0.36f, 0.18f);

        public Button Button => button;

        public void Setup(LevelData level, bool unlocked, int starCount, float bestTime, Color accent)
        {
            if (numberLabel != null) numberLabel.text = level.levelNumber.ToString();
            if (nameLabel != null) nameLabel.text = level.displayName;
            if (bestTimeLabel != null) bestTimeLabel.text = bestTime >= 0f ? MathUtil.FormatTime(bestTime) : "--:--.--";
            if (stars != null) stars.Set(starCount);
            if (lockIcon != null) lockIcon.SetActive(!unlocked && level.isAvailable);
            if (comingSoonLabel != null) comingSoonLabel.SetActive(!level.isAvailable);
            if (background != null)
            {
                background.color = !unlocked ? lockedColor : (starCount > 0 ? completedColor : unlockedColor);
            }
            if (difficultyPips != null)
            {
                int d = (int)level.difficulty;
                for (int i = 0; i < difficultyPips.Length; i++)
                {
                    if (difficultyPips[i] == null) continue;
                    difficultyPips[i].color = i < d ? accent : new Color(1f, 1f, 1f, 0.15f);
                }
            }
            if (nameLabel != null) nameLabel.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }
}
