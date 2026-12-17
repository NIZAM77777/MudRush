using System;
using MudRider.Bike;
using MudRider.Economy;
using MudRider.Save;
using MudRider.World;

namespace MudRider.Garage
{
    /// <summary>
    /// Buys and queries upgrade levels per bike. The resulting <see cref="BikeRuntimeStats"/> feed the
    /// physics directly, so every upgrade changes how the bike drives.
    /// </summary>
    public class BikeUpgradeManager
    {
        private readonly SaveManager _save;
        private readonly CurrencyManager _currency;
        private readonly GameCatalog _catalog;

        public event Action<BikeSpecification, UpgradeCategory, int> OnUpgradePurchased;

        public BikeUpgradeManager(SaveManager save, CurrencyManager currency, GameCatalog catalog)
        {
            _save = save;
            _currency = currency;
            _catalog = catalog;
        }

        public int GetLevel(BikeSpecification bike, UpgradeCategory category)
        {
            var record = _save.Data.GetBikeUpgrades(bike.id, false);
            return record?.Get(category) ?? 0;
        }

        public int GetMaxLevel(UpgradeCategory category)
        {
            var data = _catalog.GetUpgrade(category);
            return data != null ? data.maxLevel : 0;
        }

        public bool IsMaxed(BikeSpecification bike, UpgradeCategory category)
        {
            return GetLevel(bike, category) >= GetMaxLevel(category);
        }

        public int GetNextCost(BikeSpecification bike, UpgradeCategory category)
        {
            var data = _catalog.GetUpgrade(category);
            if (data == null) return 0;
            return data.GetCost(GetLevel(bike, category));
        }

        public bool CanAffordNext(BikeSpecification bike, UpgradeCategory category)
        {
            return !IsMaxed(bike, category) && _currency.CanAfford(GetNextCost(bike, category));
        }

        public bool TryPurchase(BikeSpecification bike, UpgradeCategory category)
        {
            if (bike == null || IsMaxed(bike, category))
            {
                return false;
            }

            int cost = GetNextCost(bike, category);
            if (!_currency.TrySpend(cost))
            {
                return false;
            }

            var record = _save.Data.GetBikeUpgrades(bike.id, true);
            int newLevel = record.Get(category) + 1;
            record.Set(category, newLevel);
            _save.MarkDirty();
            _save.Save();
            OnUpgradePurchased?.Invoke(bike, category, newLevel);
            return true;
        }

        public BikeRuntimeStats BuildStats(BikeSpecification bike)
        {
            var record = _save.Data.GetBikeUpgrades(bike.id, false);
            return bike.BuildRuntimeStats(record);
        }

        public BikeUpgradeRecord GetRecord(BikeSpecification bike)
        {
            return _save.Data.GetBikeUpgrades(bike.id, false) ?? new BikeUpgradeRecord { bikeId = bike.id };
        }
    }
}
