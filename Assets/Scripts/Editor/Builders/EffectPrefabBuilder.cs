using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Builds the pooled particle prefabs: dust, mud, sand, snow, splash, crash, coin, sparkle (one-shots)
    /// and exhaust / spray (continuous, rate driven by BikeEffectsController).
    /// </summary>
    public static class EffectPrefabBuilder
    {
        public const string Folder = "Assets/Prefabs/Effects";
        public static readonly string[] Ids = { "dust", "mud", "sand", "snow", "splash", "crash", "coin", "sparkle", "exhaust", "spray" };

        [MenuItem("MudRider/Build/Effect Prefabs")]
        public static void BuildAll()
        {
            EditorHelpers.EnsureFolder(Folder);
            foreach (var id in Ids) Build(id);
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Effect prefabs built.");
        }

        public static GameObject Load(string id) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/FX_{id}.prefab");

        private static GameObject Build(string id)
        {
            var go = new GameObject("FX_" + id);
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var main = ps.main;
            var emission = ps.emission;
            var shape = ps.shape;
            var velocity = ps.velocityOverLifetime;
            var col = ps.colorOverLifetime;
            var size = ps.sizeOverLifetime;
            var rot = ps.rotationOverLifetime;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Soft");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = -10f;
            emission.rateOverTime = 0f;

            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(fade);

            switch (id)
            {
                case "dust":
                case "sand":
                case "snow":
                case "mud":
                {
                    bool chunky = id == "mud";
                    main.duration = 0.4f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, chunky ? 0.8f : 1.1f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, chunky ? 5f : 3.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(chunky ? 0.15f : 0.4f, chunky ? 0.35f : 0.9f);
                    main.startColor = id == "sand" ? new Color(0.85f, 0.7f, 0.45f) : id == "snow" ? new Color(0.95f, 0.97f, 1f) : id == "mud" ? new Color(0.3f, 0.2f, 0.1f) : new Color(0.5f, 0.38f, 0.22f);
                    main.gravityModifier = chunky ? 1.6f : 0.15f;
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(chunky ? 10 : 12), (short)(chunky ? 16 : 18)) });
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 40f;
                    shape.radius = 0.15f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, chunky ? AnimationCurve.Linear(0f, 1f, 1f, 0.6f) : AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                    renderer.sharedMaterial = MaterialGenerator.Effect(chunky ? "Particle_Splat" : "Particle_Soft");
                    break;
                }
                case "splash":
                {
                    main.duration = 0.5f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
                    main.startColor = new Color(0.7f, 0.85f, 0.95f, 0.9f);
                    main.gravityModifier = 2.2f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)18, (short)26) });
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 30f;
                    shape.radius = 0.3f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Splat");
                    break;
                }
                case "crash":
                {
                    main.duration = 0.6f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 1.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 9f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.5f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.35f, 0.25f), new Color(1f, 0.75f, 0.3f));
                    main.gravityModifier = 1.8f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)26, (short)34) });
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.4f;
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Streak");
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale = 0.08f;
                    renderer.lengthScale = 1.5f;
                    break;
                }
                case "coin":
                {
                    main.duration = 0.3f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 1f, 0.7f));
                    main.gravityModifier = 0.4f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)10, (short)14) });
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.2f;
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Additive");
                    break;
                }
                case "sparkle":
                {
                    main.duration = 0.6f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 1f, 0.5f), Color.white);
                    main.gravityModifier = -0.2f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)14, (short)20) });
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.6f;
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0f, 0.3f, 1f));
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Additive");
                    break;
                }
                case "exhaust":
                {
                    main.loop = true;
                    main.playOnAwake = true;
                    main.duration = 1f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                    main.startColor = new Color(0.6f, 0.6f, 0.62f, 0.5f);
                    main.gravityModifier = -0.15f;
                    main.maxParticles = 40;
                    emission.rateOverTime = 10f;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 18f;
                    shape.radius = 0.04f;
                    shape.rotation = new Vector3(0f, -90f, 0f); // backwards along -X
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Soft");
                    break;
                }
                case "spray":
                {
                    main.loop = true;
                    main.playOnAwake = true;
                    main.duration = 1f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
                    main.startColor = new Color(0.45f, 0.33f, 0.2f);
                    main.gravityModifier = 1.2f;
                    main.maxParticles = 80;
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    emission.rateOverTime = 0f;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 22f;
                    shape.radius = 0.1f;
                    shape.position = new Vector3(0f, -0.3f, 0f);
                    // Default aim: back and up (set each frame by BikeEffectsController through shape.rotation z).
                    shape.rotation = new Vector3(0f, 0f, 150f);
                    size.enabled = true;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));
                    rot.enabled = true;
                    rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                    renderer.sharedMaterial = MaterialGenerator.Effect("Particle_Splat");
                    break;
                }
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/FX_{id}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
