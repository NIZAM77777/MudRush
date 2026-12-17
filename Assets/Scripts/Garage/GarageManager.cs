using System;
using System.Collections.Generic;
using MudRider.Bike;
using MudRider.Economy;
using MudRider.Progression;
using MudRider.World;

namespace MudRider.Garage
{
    /// <summary>
    /// Facade used by the garage screen: browsing, buying, selecting and upgrading bikes.
    /// </summary>
    public class GarageManager
    {
        private readonly BikeSelectionManager _selection;
        private readonly BikeUpgradeManager _upgrades;
        private readonly CurrencyManager _currency;
        private readonly ProgressionManager _progression;
        private readonly GameCatalog _catalog;

        public event Action OnGarageChanged;

        public GarageManager(BikeSelectionManager selection, BikeUpgradeManager upgrades, CurrencyManager currency,
            ProgressionManager progression, GameCatalog catalog)
        {
            _selection = selection;
            _upgrades = upgrades;
            _currency = currency;
            _progression = progression;
            _catalog = catalog;

            _selection.OnSelectedBikeChanged += _ => OnGarageChanged?.Invoke();
            _selection.OnBikeUnlocked += _ => OnGarageChanged?.Invoke();
            _upgrades.OnUpgradePurchased += (_, __, ___) => OnGarageChanged?.Invoke();
        }

        public IReadOnlyList<BikeSpecification> Bikes => _catalog.bikes;
        public BikeSpecification SelectedBike => _selection.SelectedBike;
        public BikeUpgradeManager Upgrades => _upgrades;
        public BikeSelectionManager Selection => _selection;

        public bool IsUnlocked(BikeSpecification bike) => _selection.IsUnlocked(bike);

        public bool MeetsStarRequirement(BikeSpecification bike)
        {
            return bike != null && _progression.GetTotalStars() >= bike.starsRequired;
        }

        public string GetUnlockRequirementText(BikeSpecification bike)
        {
            if (bike == null) return string.Empty;
            if (IsUnlocked(bike)) return "Owned";
            if (!MeetsStarRequirement(bike))
            {
                int missing = bike.starsRequired - _progression.GetTotalStars();
                return $"Needs {bike.starsRequired} stars ({missing} more)";
            }
            return $"{bike.priceCoins} coins";
        }

        public bool CanBuy(BikeSpecification bike)
        {
            return bike != null && !IsUnlocked(bike) && MeetsStarRequirement(bike) && _currency.CanAfford(bike.priceCoins);
        }

        public bool TryBuy(BikeSpecification bike)
        {
            if (!CanBuy(bike))
            {
                return false;
            }

            if (!_currency.TrySpend(bike.priceCoins))
            {
                return false;
            }

            _selection.Unlock(bike);
            _selection.Select(bike);
            return true;
        }

        public bool TrySelect(BikeSpecification bike) => _selection.Select(bike);

        public BikeRuntimeStats GetStats(BikeSpecification bike) => _upgrades.BuildStats(bike);
    }
}
