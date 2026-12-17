using System;
using MudRider.Bike;
using MudRider.Save;
using MudRider.World;

namespace MudRider.Garage
{
    /// <summary>
    /// Which bikes are owned and which one is selected.
    /// </summary>
    public class BikeSelectionManager
    {
        private readonly SaveManager _save;
        private readonly GameCatalog _catalog;

        public event Action<BikeSpecification> OnSelectedBikeChanged;
        public event Action<BikeSpecification> OnBikeUnlocked;

        public BikeSelectionManager(SaveManager save, GameCatalog catalog)
        {
            _save = save;
            _catalog = catalog;

            foreach (var bike in catalog.bikes)
            {
                if (bike != null && bike.unlockedByDefault && !_save.Data.unlockedBikeIds.Contains(bike.id))
                {
                    _save.Data.unlockedBikeIds.Add(bike.id);
                }
            }
        }

        public BikeSpecification SelectedBike
        {
            get
            {
                var bike = _catalog.GetBike(_save.Data.selectedBikeId);
                if (bike == null && _catalog.bikes.Count > 0)
                {
                    bike = _catalog.bikes[0];
                }
                return bike;
            }
        }

        public bool IsUnlocked(BikeSpecification bike)
        {
            return bike != null && (bike.unlockedByDefault || _save.Data.unlockedBikeIds.Contains(bike.id));
        }

        public bool Select(BikeSpecification bike)
        {
            if (!IsUnlocked(bike))
            {
                return false;
            }

            if (_save.Data.selectedBikeId == bike.id)
            {
                return true;
            }

            _save.Data.selectedBikeId = bike.id;
            _save.MarkDirty();
            OnSelectedBikeChanged?.Invoke(bike);
            return true;
        }

        public void Unlock(BikeSpecification bike)
        {
            if (bike == null || IsUnlocked(bike))
            {
                return;
            }

            _save.Data.unlockedBikeIds.Add(bike.id);
            _save.MarkDirty();
            OnBikeUnlocked?.Invoke(bike);
        }
    }
}
