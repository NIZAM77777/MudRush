using System.Collections.Generic;
using MudRider.Audio;
using MudRider.Bike;
using MudRider.Effects;
using MudRider.Utilities;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Builds the shared physics chassis prefab and one visual prefab per bike from the Blender FBX models.
    /// </summary>
    public static class BikePrefabBuilder
    {
        public const string PrefabFolder = "Assets/Prefabs/Bike";
        public const string ChassisPath = PrefabFolder + "/BikeChassis.prefab";

        public struct BikeVisualSpec
        {
            public string id;
            public string fbxName;
            public Color body;
            public Color accent;
            public Color rider;
        }

        public static readonly BikeVisualSpec[] Bikes =
        {
            new BikeVisualSpec { id = "trail_starter", fbxName = "Bike_TrailStarter", body = new Color(0.90f, 0.35f, 0.05f), accent = new Color(0.10f, 0.10f, 0.11f), rider = new Color(0.20f, 0.40f, 0.90f) },
            new BikeVisualSpec { id = "dirt_pro", fbxName = "Bike_DirtPro", body = new Color(0.12f, 0.55f, 0.85f), accent = new Color(0.95f, 0.85f, 0.15f), rider = new Color(0.90f, 0.20f, 0.20f) },
            new BikeVisualSpec { id = "extreme_rider", fbxName = "Bike_ExtremeRider", body = new Color(0.20f, 0.80f, 0.30f), accent = new Color(0.08f, 0.08f, 0.08f), rider = new Color(0.10f, 0.10f, 0.12f) },
        };

        [MenuItem("MudRider/Build/Bike Prefabs")]
        public static void BuildAll()
        {
            EditorHelpers.EnsureFolder(PrefabFolder);
            BuildChassis();
            foreach (var spec in Bikes) BuildVisual(spec);
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Bike prefabs built.");
        }

        public static GameObject BuildChassis()
        {
            var root = new GameObject("BikeChassis");
            root.layer = GameLayers.BikeChassis;
            root.tag = GameLayers.TagBike;
            var body = root.AddComponent<Rigidbody2D>();
            body.mass = 36f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            // Chassis collision: frame + tank/seat. Uses a capsule for the frame so it slides over lips.
            var frame = root.AddComponent<CapsuleCollider2D>();
            frame.direction = CapsuleDirection2D.Horizontal;
            frame.size = new Vector2(1.5f, 0.55f);
            frame.offset = new Vector2(0.02f, 0.08f);
            frame.sharedMaterial = MaterialGenerator.Physics("Chassis");
            var top = root.AddComponent<BoxCollider2D>();
            top.size = new Vector2(0.9f, 0.3f);
            top.offset = new Vector2(-0.1f, 0.42f);
            top.sharedMaterial = MaterialGenerator.Physics("Chassis");

            var controller = root.AddComponent<BikeController>();
            var balance = root.AddComponent<BikeBalanceController>();
            var crash = root.AddComponent<BikeCrashController>();
            var physics = root.AddComponent<BikePhysics>();
            var suspension = root.AddComponent<SuspensionController>();
            root.AddComponent<BikeVisuals>();
            root.AddComponent<BikeAudioController>();
            root.AddComponent<BikeEffectsController>();

            var front = CreateWheel(root.transform, "FrontWheel", new Vector2(0.78f, -0.32f));
            var rear = CreateWheel(root.transform, "RearWheel", new Vector2(-0.72f, -0.32f));
            var visuals = new GameObject("Visuals").transform;
            visuals.SetParent(root.transform, false);

            EditorHelpers.Set(controller, "frontWheel", front);
            EditorHelpers.Set(controller, "rearWheel", rear);
            EditorHelpers.Set(controller, "balance", balance);
            EditorHelpers.Set(controller, "crash", crash);
            EditorHelpers.Set(controller, "physics", physics);
            EditorHelpers.Set(controller, "suspension", suspension);
            EditorHelpers.Set(controller, "visualRoot", visuals);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChassisPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static WheelController CreateWheel(Transform parent, string name, Vector2 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = GameLayers.Wheel;
            var body = go.AddComponent<Rigidbody2D>();
            body.mass = 4f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = 0.38f;
            circle.sharedMaterial = MaterialGenerator.Physics("Wheel");
            var joint = go.AddComponent<WheelJoint2D>();
            joint.connectedBody = parent.GetComponent<Rigidbody2D>();
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector2.zero;
            joint.connectedAnchor = localPos;
            var sus = joint.suspension;
            sus.angle = 90f;
            sus.frequency = 4.5f;
            sus.dampingRatio = 0.7f;
            joint.suspension = sus;
            return go.AddComponent<WheelController>();
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var r = Find(child, name);
                if (r != null) return r;
            }
            return null;
        }

        public static GameObject BuildVisual(BikeVisualSpec spec)
        {
            string fbxPath = $"Assets/Art/Bikes/{spec.fbxName}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
            {
                Debug.LogError($"[BikePrefabBuilder] Missing model {fbxPath}");
                return null;
            }

            var root = new GameObject($"BikeVisual_{spec.id}");
            var rig = root.AddComponent<BikeVisualRig>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            // Unpack so the moving parts can be re-parented under the rig root.
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.transform.SetParent(root.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            var swing = Find(instance.transform, "SwingArm");
            var fork = Find(instance.transform, "ForkLower");
            var wheelF = Find(instance.transform, "WheelFront");
            var wheelR = Find(instance.transform, "WheelRear");
            var rider = Find(instance.transform, "Rider");
            var torso = Find(instance.transform, "RiderTorso");
            var head = Find(instance.transform, "RiderHead");
            var exhaust = Find(instance.transform, "ExhaustPoint");

            // Pivot marker where the swing arm attaches to the frame.
            Transform pivot = null;
            if (swing != null)
            {
                var pivotGo = new GameObject("SwingArmPivot");
                pivotGo.transform.SetParent(root.transform, false);
                pivotGo.transform.position = swing.position;
                pivot = pivotGo.transform;
                // Re-parent moving parts straight under the rig root so chassis-relative transforms are simple.
                swing.SetParent(root.transform, true);
            }
            if (fork != null) fork.SetParent(root.transform, true);
            if (wheelF != null) wheelF.SetParent(root.transform, true);
            if (wheelR != null) wheelR.SetParent(root.transform, true);
            if (rider != null) rider.SetParent(root.transform, true);
            // The FBX is exported flat (nested children lose the axis conversion); rebuild the rider chain here.
            var arms = Find(instance.transform, "RiderArms");
            if (torso != null && rider != null) torso.SetParent(rider, true);
            if (arms != null && torso != null) arms.SetParent(torso, true);
            if (head != null && torso != null) head.SetParent(torso, true);
            if (exhaust == null)
            {
                var ex = new GameObject("ExhaustPoint");
                ex.transform.SetParent(root.transform, false);
                ex.transform.localPosition = new Vector3(-0.82f, 0.3f, 0.15f);
                exhaust = ex.transform;
            }

            rig.swingArm = swing;
            rig.swingArmPivot = pivot;
            rig.frontForkLower = fork;
            rig.frontWheel = wheelF;
            rig.rearWheel = wheelR;
            rig.rider = rider;
            rig.riderTorso = torso;
            rig.riderHead = head;
            rig.exhaustPoint = exhaust;
            rig.headTriggerRadius = 0.22f;
            rig.bodyRenderers = new Renderer[0];
            rig.accentRenderers = new Renderer[0];
            rig.riderRenderers = new Renderer[0];

            // Per-bike colours are baked into dedicated materials so the multi-material meshes keep metal/rubber parts intact.
            var bodyMat = TintedMaterial("MR_Body", spec.id, spec.body, 0.55f, 0.1f);
            var accentMat = TintedMaterial("MR_Accent", spec.id, spec.accent, 0.35f, 0.05f);
            var riderMat = TintedMaterial("MR_Rider", spec.id, spec.rider, 0.4f, 0f);
            var baseBody = MaterialGenerator.Prop("MR_Body");
            var baseAccent = MaterialGenerator.Prop("MR_Accent");
            var baseRider = MaterialGenerator.Prop("MR_Rider");
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (mats[i] == baseBody || mats[i].name == "MR_Body") { mats[i] = bodyMat; changed = true; }
                    else if (mats[i] == baseAccent || mats[i].name == "MR_Accent") { mats[i] = accentMat; changed = true; }
                    else if (mats[i] == baseRider || mats[i].name == "MR_Rider") { mats[i] = riderMat; changed = true; }
                }
                if (changed) renderer.sharedMaterials = mats;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = false;
            }

            string path = $"{PrefabFolder}/BikeVisual_{spec.id}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material TintedMaterial(string baseName, string bikeId, Color color, float smoothness, float metallic)
        {
            var mat = EditorHelpers.LoadOrCreateMaterial($"{MaterialGenerator.PropFolder}/{baseName}_{bikeId}.mat", EditorHelpers.UrpLit);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            return mat;
        }

        public static GameObject Chassis => AssetDatabase.LoadAssetAtPath<GameObject>(ChassisPath);
        public static GameObject Visual(string id) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/BikeVisual_{id}.prefab");
    }
}
