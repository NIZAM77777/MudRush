using System;
using MudRider.Audio;
using MudRider.Core;
using MudRider.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MudRider.UI
{

    /// <summary>Three star images toggled on/off.</summary>
    public class StarDisplay : MonoBehaviour
    {
        [SerializeField] private Image[] stars = new Image[3];
        [SerializeField] private Color onColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color offColor = new Color(0.25f, 0.28f, 0.24f);

        public void Set(int count)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                stars[i].color = i < count ? onColor : offColor;
            }
        }

        public void SetColors(Color on, Color off)
        {
            onColor = on;
            offColor = off;
        }

        public Image GetStar(int index) => index >= 0 && index < stars.Length ? stars[index] : null;
    }
}
