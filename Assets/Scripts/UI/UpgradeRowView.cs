using System.Collections.Generic;
using MudRider.Audio;
using MudRider.Bike;
using MudRider.Core;
using MudRider.Economy;
using MudRider.Garage;
using MudRider.Save;
using MudRider.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{

    public class UpgradeRowView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private Image statFill;
        [SerializeField] private Image[] pips;
        [SerializeField] private Button buyButton;
        [SerializeField] private TextMeshProUGUI costLabel;
        [SerializeField] private Image buyBackground;
        [SerializeField] private Color pipOn = new Color(0.98f, 0.82f, 0.2f);
        [SerializeField] private Color pipOff = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private Color buyColor = new Color(0.96f, 0.55f, 0.11f);
        [SerializeField] private Color disabledColor = new Color(0.35f, 0.38f, 0.33f);

        public Button BuyButton => buyButton;
        public UpgradeData Upgrade { get; set; }

        public void Setup(UpgradeData upgrade, int level, int max, int cost, float rating, bool owned, bool affordable, bool maxed)
        {
            if (nameLabel != null) nameLabel.text = upgrade.displayName;
            if (levelLabel != null) levelLabel.text = $"Lv {level}/{max}";
            if (statFill != null) statFill.fillAmount = rating;
            if (pips != null)
            {
                for (int i = 0; i < pips.Length; i++)
                {
                    if (pips[i] == null) continue;
                    pips[i].gameObject.SetActive(i < max);
                    pips[i].color = i < level ? pipOn : pipOff;
                }
            }
            if (costLabel != null) costLabel.text = maxed ? "MAX" : (owned ? cost.ToString("N0") : "—");
            if (buyBackground != null) buyBackground.color = affordable ? buyColor : disabledColor;
            if (buyButton != null) buyButton.interactable = owned && !maxed;
        }
    }
}
