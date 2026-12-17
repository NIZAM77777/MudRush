using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Sits on a bike's visual model prefab and names the parts the gameplay code needs to animate
    /// and recolour. Filled in by the prefab builder; editable in the Inspector.
    /// </summary>
    public class BikeVisualRig : MonoBehaviour
    {
        [Header("Moving parts")]
        public Transform swingArm;
        public Transform swingArmPivot;
        public Transform frontForkLower;
        public Transform frontWheel;
        public Transform rearWheel;
        public Transform handlebars;

        [Header("Rider")]
        public Transform rider;
        public Transform riderTorso;
        public Transform riderHead;
        [Tooltip("Radius of the helmet crash trigger.")]
        public float headTriggerRadius = 0.24f;

        [Header("Points")]
        public Transform exhaustPoint;

        [Header("Recolourable renderers")]
        public Renderer[] bodyRenderers;
        public Renderer[] accentRenderers;
        public Renderer[] riderRenderers;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public void ApplyColors(Color body, Color accent, Color rider)
        {
            Tint(bodyRenderers, body);
            Tint(accentRenderers, accent);
            Tint(riderRenderers, rider);
        }

        private static void Tint(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                block.SetColor(ColorId, color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
