using MudRider.Save;
using UnityEngine;

namespace MudRider.Garage
{
    /// <summary>
    /// Configuration for one upgrade category: how many levels exist and what each costs.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Garage/Upgrade Data", fileName = "Upgrade_")]
    public class UpgradeData : ScriptableObject
    {
        public UpgradeCategory category;
        public string displayName = "Engine Power";
        [TextArea] public string description = "Stronger motor torque for faster acceleration and hill climbing.";
        public Sprite icon;
        public int maxLevel = 5;
        public int baseCost = 150;
        [Tooltip("Cost multiplier applied for every level already bought.")]
        public float costGrowth = 1.55f;

        public int GetCost(int currentLevel)
        {
            if (currentLevel >= maxLevel)
            {
                return 0;
            }

            float cost = baseCost * Mathf.Pow(costGrowth, currentLevel);
            return Mathf.RoundToInt(cost / 10f) * 10;
        }
    }
}
