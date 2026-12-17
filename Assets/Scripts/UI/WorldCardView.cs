using System.Collections.Generic;
using MudRider.Core;
using MudRider.Progression;
using MudRider.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{

    /// <summary>One world card.</summary>
    public class WorldCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image artwork;
        [SerializeField] private Image tint;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI descriptionLabel;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private TextMeshProUGUI starsLabel;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private TextMeshProUGUI lockLabel;
        [SerializeField] private GameObject comingSoonBadge;
        [SerializeField] private Image progressFill;

        public Button Button => button;

        public void Setup(WorldData world, bool unlocked, string lockReason, int completed, int total, int stars, int maxStars)
        {
            if (nameLabel != null) nameLabel.text = world.displayName.ToUpperInvariant();
            if (descriptionLabel != null) descriptionLabel.text = world.description;
            if (artwork != null)
            {
                if (world.artwork != null) artwork.sprite = world.artwork;
                artwork.color = world.artwork != null ? Color.white : world.primaryColor;
            }
            if (tint != null) tint.color = new Color(world.primaryColor.r, world.primaryColor.g, world.primaryColor.b, tint.color.a);
            if (progressLabel != null) progressLabel.text = world.comingSoon ? "10 levels" : $"{completed}/{total} levels";
            if (starsLabel != null) starsLabel.text = world.comingSoon ? "" : $"{stars}/{maxStars}";
            if (progressFill != null) progressFill.fillAmount = total > 0 ? completed / (float)total : 0f;
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (lockLabel != null) lockLabel.text = lockReason;
            if (comingSoonBadge != null) comingSoonBadge.SetActive(world.comingSoon);
            if (button != null) button.interactable = true;
        }
    }
}
