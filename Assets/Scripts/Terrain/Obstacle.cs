using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Marks a prop as a physical obstacle. Hazards crash the bike on chassis or rider contact;
    /// regular obstacles are solid terrain pieces (logs, rocks, ramps) that wheels can roll over.
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        [SerializeField] private bool isHazard;
        [SerializeField] private SurfaceType surfaceBehaviour = SurfaceType.Rock;
        [Tooltip("When true, Rigidbody2D obstacles can be pushed (rolling logs).")]
        [SerializeField] private bool dynamic;
        [SerializeField] private float mass = 20f;

        public bool IsHazard => isHazard;

        public void Configure(bool hazard, SurfaceType behaviour, bool isDynamic, float bodyMass)
        {
            isHazard = hazard;
            surfaceBehaviour = behaviour;
            dynamic = isDynamic;
            mass = bodyMass;
            Apply();
        }

        private void Awake()
        {
            Apply();
        }

        private void Apply()
        {
            gameObject.layer = GameLayers.Obstacle;
            tag = isHazard ? GameLayers.TagHazard : GameLayers.TagObstacle;

            var surface = GetComponent<TerrainSurface>();
            if (surface == null) surface = gameObject.AddComponent<TerrainSurface>();
            var catalog = World.GameCatalog.Instance;
            surface.Configure(catalog != null ? catalog.GetSurface(surfaceBehaviour) : null);

            var body = GetComponent<Rigidbody2D>();
            if (dynamic)
            {
                if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.mass = mass;
                body.linearDamping = 0.3f;
                body.angularDamping = 0.6f;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.constraints = RigidbodyConstraints2D.None;
            }
            else if (body != null)
            {
                body.bodyType = RigidbodyType2D.Static;
            }
        }
    }
}
