using TMPro;
using UnityEngine;

namespace MudRider.UI
{
    /// <summary>
    /// Shared colours, fonts and sprites for every screen so the UI stays consistent.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/UI/UI Theme", fileName = "UITheme")]
    public class UITheme : ScriptableObject
    {
        [Header("Colours")]
        public Color background = new Color(0.07f, 0.11f, 0.07f);
        public Color panel = new Color(0.12f, 0.18f, 0.11f, 0.96f);
        public Color panelLight = new Color(0.18f, 0.26f, 0.16f, 1f);
        public Color primary = new Color(0.96f, 0.55f, 0.11f);
        public Color primaryDark = new Color(0.75f, 0.38f, 0.05f);
        public Color secondary = new Color(0.98f, 0.82f, 0.2f);
        public Color success = new Color(0.45f, 0.78f, 0.3f);
        public Color danger = new Color(0.86f, 0.25f, 0.2f);
        public Color text = new Color(0.97f, 0.96f, 0.9f);
        public Color textMuted = new Color(0.7f, 0.72f, 0.62f);
        public Color locked = new Color(0.35f, 0.38f, 0.33f);
        public Color starOn = new Color(1f, 0.85f, 0.2f);
        public Color starOff = new Color(0.25f, 0.28f, 0.24f);
        public Color coin = new Color(1f, 0.8f, 0.15f);

        [Header("Fonts")]
        public TMP_FontAsset titleFont;
        public TMP_FontAsset bodyFont;

        [Header("Sprites")]
        public Sprite roundedRect;
        public Sprite roundedRectSmall;
        public Sprite circle;
        public Sprite coinIcon;
        public Sprite starIcon;
        public Sprite lockIcon;
        public Sprite playIcon;
        public Sprite pauseIcon;
        public Sprite restartIcon;
        public Sprite homeIcon;
        public Sprite settingsIcon;
        public Sprite garageIcon;
        public Sprite giftIcon;
        public Sprite arrowLeftIcon;
        public Sprite arrowRightIcon;
        public Sprite throttleIcon;
        public Sprite brakeIcon;
        public Sprite leanBackIcon;
        public Sprite leanForwardIcon;
        public Sprite clockIcon;
        public Sprite flagIcon;
        public Sprite musicIcon;
        public Sprite soundIcon;
        public Sprite logo;
        public Sprite bikeIcon;
        public Sprite checkIcon;
        public Sprite closeIcon;
        public Sprite videoIcon;
        public Sprite trophyIcon;
    }
}
