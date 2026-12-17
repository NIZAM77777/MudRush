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
    public class GarageUI : UIScreen
    {
        [Header("Navigation")]
        [SerializeField] private Button backButton;
        [SerializeField] private Button prevBikeButton;
        [SerializeField] private Button nextBikeButton;

        [Header("Bike")]
        [SerializeField] private BikePreview preview;
        [SerializeField] private TextMeshProUGUI bikeNameLabel;
        [SerializeField] private TextMeshProUGUI bikeDescriptionLabel;
        [SerializeField] private TextMeshProUGUI bikeIndexLabel;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private Image actionBackground;
        [SerializeField] private TextMeshProUGUI requirementLabel;
        [SerializeField] private GameObject selectedBadge;

        [Header("Upgrades")]
        [SerializeField] private RectTransform upgradeContainer;
        [SerializeField] private UpgradeRowView upgradeTemplate;

        [Header("Colours")]
        [SerializeField] private Color buyColor = new Color(0.96f, 0.55f, 0.11f);
        [SerializeField] private Color selectColor = new Color(0.45f, 0.78f, 0.3f);
        [SerializeField] private Color disabledColor = new Color(0.35f, 0.38f, 0.33f);

        private readonly List<UpgradeRowView> _rows = new List<UpgradeRowView>();
        private SceneLoader _sceneLoader;
        private GarageManager _garage;
        private CurrencyManager _currency;
        private GameCatalog _catalog;
        private AudioManager _audio;
        private int _index;

        protected override void Awake()
        {
            base.Awake();
            GameManager.EnsureExists();
            _sceneLoader = GameServices.Get<SceneLoader>();
            _garage = GameServices.Get<GarageManager>();
            _currency = GameServices.Get<CurrencyManager>();
            _catalog = GameServices.Get<GameCatalog>();
            _audio = GameServices.Get<AudioManager>();

            backButton?.onClick.AddListener(() => _sceneLoader.Load(SceneId.MainMenu));
            prevBikeButton?.onClick.AddListener(() => Step(-1));
            nextBikeButton?.onClick.AddListener(() => Step(1));
            actionButton?.onClick.AddListener(PrimaryAction);
        }

        private void Start()
        {
            GameServices.Get<GameStateManager>().SetState(GameState.Menu);
            _index = Mathf.Max(0, _catalog.bikes.IndexOf(_garage.SelectedBike));
            BuildUpgradeRows();
            Refresh();
            Show();
            _garage.OnGarageChanged += Refresh;
            _currency.OnBalanceChanged += _ => Refresh();
        }

        private void OnDestroy()
        {
            if (_garage != null) _garage.OnGarageChanged -= Refresh;
        }

        private BikeSpecification Current => _catalog.bikes.Count > 0 ? _catalog.bikes[Mathf.Clamp(_index, 0, _catalog.bikes.Count - 1)] : null;

        private void Step(int delta)
        {
            if (_catalog.bikes.Count == 0) return;
            _index = (_index + delta + _catalog.bikes.Count) % _catalog.bikes.Count;
            Refresh();
        }

        private void BuildUpgradeRows()
        {
            if (upgradeTemplate == null || upgradeContainer == null) return;
            upgradeTemplate.gameObject.SetActive(false);
            foreach (var r in _rows) Destroy(r.gameObject);
            _rows.Clear();

            foreach (var upgrade in _catalog.upgrades)
            {
                if (upgrade == null) continue;
                var row = Instantiate(upgradeTemplate, upgradeContainer);
                row.gameObject.SetActive(true);
                var captured = upgrade;
                row.BuyButton.onClick.AddListener(() => Buy(captured));
                row.Upgrade = upgrade;
                _rows.Add(row);
            }
        }

        private void Refresh()
        {
            var bike = Current;
            if (bike == null) return;

            bool owned = _garage.IsUnlocked(bike);
            bool selected = _garage.SelectedBike == bike;

            if (preview != null) preview.ShowBike(bike, _garage.GetStats(bike));
            if (bikeNameLabel != null) bikeNameLabel.text = bike.displayName.ToUpperInvariant();
            if (bikeDescriptionLabel != null) bikeDescriptionLabel.text = bike.description;
            if (bikeIndexLabel != null) bikeIndexLabel.text = $"{_index + 1} / {_catalog.bikes.Count}";
            if (selectedBadge != null) selectedBadge.SetActive(selected);

            if (owned)
            {
                if (actionLabel != null) actionLabel.text = selected ? "SELECTED" : "SELECT";
                if (actionBackground != null) actionBackground.color = selected ? disabledColor : selectColor;
                if (actionButton != null) actionButton.interactable = !selected;
                if (requirementLabel != null) requirementLabel.text = "";
            }
            else
            {
                bool canBuy = _garage.CanBuy(bike);
                if (actionLabel != null) actionLabel.text = $"BUY  {bike.priceCoins:N0}";
                if (actionBackground != null) actionBackground.color = canBuy ? buyColor : disabledColor;
                if (actionButton != null) actionButton.interactable = true;
                if (requirementLabel != null) requirementLabel.text = _garage.MeetsStarRequirement(bike) ? "" : _garage.GetUnlockRequirementText(bike);
            }

            var upgrades = _garage.Upgrades;
            foreach (var row in _rows)
            {
                int level = upgrades.GetLevel(bike, row.Upgrade.category);
                int max = row.Upgrade.maxLevel;
                int cost = upgrades.GetNextCost(bike, row.Upgrade.category);
                bool maxed = level >= max;
                bool affordable = owned && !maxed && _currency.CanAfford(cost);
                row.Setup(row.Upgrade, level, max, cost, bike.GetRating(row.Upgrade.category, level, max), owned, affordable, maxed);
            }
        }

        private void PrimaryAction()
        {
            var bike = Current;
            if (bike == null) return;
            if (_garage.IsUnlocked(bike))
            {
                if (_garage.TrySelect(bike)) _audio.PlayClick();
            }
            else if (_garage.TryBuy(bike))
            {
                _audio.PlayPurchase();
                _audio.PlaySfx(_audio.Library != null ? _audio.Library.unlock : null, 0.9f);
            }
            else
            {
                _audio.PlayError();
            }
            Refresh();
        }

        private void Buy(UpgradeData upgrade)
        {
            var bike = Current;
            if (bike == null || !_garage.IsUnlocked(bike)) { _audio.PlayError(); return; }
            if (_garage.Upgrades.TryPurchase(bike, upgrade.category)) _audio.PlayPurchase();
            else _audio.PlayError();
            Refresh();
        }
    }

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
