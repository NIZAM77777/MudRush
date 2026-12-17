using System.Collections.Generic;
using UnityEngine;

namespace MudRider.CameraSystem
{
    /// <summary>
    /// Moves background layers at a fraction of the camera's motion and wraps them horizontally so
    /// they tile endlessly. Layers are generated per world by the environment builder.
    /// </summary>
    public class ParallaxController : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            public Transform root;
            [Range(0f, 1f)] public float factor = 0.3f;
            public float tileWidth = 60f;
            public float baseY;
            [Tooltip("Vertical parallax relative to the horizontal one.")]
            public float verticalFactor = 0.5f;
            public Transform[] tiles;
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private List<Layer> layers = new List<Layer>();

        private Vector3 _origin;
        private bool _initialized;

        public void Initialize(Transform cam)
        {
            cameraTransform = cam;
            _origin = cam.position;
            _initialized = true;
        }

        public void AddLayer(Transform root, float factor, float tileWidth, float baseY, float verticalFactor, Transform[] tiles)
        {
            layers.Add(new Layer { root = root, factor = factor, tileWidth = tileWidth, baseY = baseY, verticalFactor = verticalFactor, tiles = tiles });
        }

        public void ClearLayers()
        {
            layers.Clear();
        }

        private void LateUpdate()
        {
            if (!_initialized || cameraTransform == null) return;

            Vector3 cam = cameraTransform.position;
            Vector3 delta = cam - _origin;

            for (int i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (layer.root == null) continue;

                // factor 0 => fully attached to camera (sky); factor 1 => static in the world.
                float x = cam.x - delta.x * layer.factor;
                float y = layer.baseY + (cam.y - _origin.y) * (1f - layer.factor) * layer.verticalFactor;
                var pos = layer.root.position;
                pos.x = x;
                pos.y = y;
                layer.root.position = pos;

                if (layer.tiles != null && layer.tiles.Length > 0 && layer.tileWidth > 0f)
                {
                    // Scroll offset of the world relative to this layer: wrap tiles so one is always centred.
                    float scroll = delta.x * layer.factor;
                    float wrapped = Mathf.Repeat(scroll, layer.tileWidth);
                    int count = layer.tiles.Length;
                    float start = -wrapped - layer.tileWidth * ((count - 1) * 0.5f);
                    for (int t = 0; t < count; t++)
                    {
                        var tile = layer.tiles[t];
                        if (tile == null) continue;
                        var lp = tile.localPosition;
                        lp.x = start + t * layer.tileWidth;
                        tile.localPosition = lp;
                    }
                }
            }
        }
    }
}
