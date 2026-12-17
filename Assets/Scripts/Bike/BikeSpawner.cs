using MudRider.Audio;
using MudRider.Effects;
using MudRider.Input;
using MudRider.Terrain;
using MudRider.Utilities;
using MudRider.World;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Assembles a playable bike: physics prefab + the selected bike's visual model + stats + input,
    /// then wires audio and effects.
    /// </summary>
    public static class BikeSpawner
    {
        public static BikeController Spawn(GameCatalog catalog, BikeSpecification spec, BikeRuntimeStats stats, IBikeInput input,
            Vector2 position, Transform parent, TerrainEffectController terrainEffects)
        {
            if (catalog.bikeChassisPrefab == null)
            {
                Debug.LogError("[BikeSpawner] GameCatalog.bikeChassisPrefab is missing.");
                return null;
            }

            var bikeGo = Object.Instantiate(catalog.bikeChassisPrefab, parent);
            bikeGo.name = "Bike_" + spec.id;
            bikeGo.transform.position = position;
            bikeGo.tag = GameLayers.TagBike;

            var bike = bikeGo.GetComponent<BikeController>();
            if (bike == null)
            {
                Debug.LogError("[BikeSpawner] Chassis prefab has no BikeController.");
                return null;
            }

            // Visual model.
            BikeVisualRig rig = null;
            if (spec.visualPrefab != null && bike.VisualRoot != null)
            {
                var visual = Object.Instantiate(spec.visualPrefab, bike.VisualRoot);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                rig = visual.GetComponent<BikeVisualRig>();
                GameLayers.SetLayerRecursively(visual, GameLayers.BikeChassis);
                if (rig != null)
                {
                    rig.ApplyColors(spec.bodyColor, spec.accentColor, spec.riderColor);
                    if (rig.rider != null) GameLayers.SetLayerRecursively(rig.rider.gameObject, GameLayers.Rider);
                }
            }

            // Rider head crash trigger.
            RiderHeadTrigger head = null;
            if (rig != null && rig.riderHead != null)
            {
                var headGo = new GameObject("RiderHeadTrigger");
                headGo.transform.SetParent(rig.riderHead, false);
                headGo.transform.localPosition = Vector3.zero;
                headGo.layer = GameLayers.Rider;
                var circle = headGo.AddComponent<CircleCollider2D>();
                circle.isTrigger = true;
                circle.radius = rig.headTriggerRadius;
                head = headGo.AddComponent<RiderHeadTrigger>();
            }

            bike.SetReferences(bike.FrontWheel, bike.RearWheel, bike.VisualRoot, rig != null ? rig.rider : null, head);

            var visuals = bikeGo.GetComponent<BikeVisuals>();
            if (visuals == null) visuals = bikeGo.AddComponent<BikeVisuals>();
            if (rig != null)
            {
                visuals.Configure(bike, rig.swingArm, rig.swingArmPivot, rig.frontForkLower, rig.frontWheel, rig.rearWheel,
                    rig.rider, rig.riderTorso, rig.riderHead, rig.handlebars);
            }

            bike.Initialize(stats, input);
            bike.Physics.Teleport(position, 0f);

            var audio = bikeGo.GetComponent<BikeAudioController>();
            if (audio == null) audio = bikeGo.AddComponent<BikeAudioController>();
            audio.Initialize(bike);

            var effects = bikeGo.GetComponent<BikeEffectsController>();
            if (effects == null) effects = bikeGo.AddComponent<BikeEffectsController>();
            var exhaustPrefab = catalog.GetEffect("exhaust");
            var sprayPrefab = catalog.GetEffect("spray");
            effects.Initialize(bike, terrainEffects,
                exhaustPrefab != null ? exhaustPrefab.GetComponent<ParticleSystem>() : null,
                sprayPrefab != null ? sprayPrefab.GetComponent<ParticleSystem>() : null,
                rig != null && rig.exhaustPoint != null ? rig.exhaustPoint : bike.transform);

            return bike;
        }
    }
}
