using MudRider.Bike;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.UI
{
    /// <summary>
    /// Shows a bike's 3D model in menus (main menu, garage) on a slow turntable. The model is
    /// rendered by the scene camera in world space; keep it away from the UI canvas.
    /// </summary>
    public class BikePreview : MonoBehaviour
    {
        [SerializeField] private Transform mount;
        [SerializeField] private float turnSpeed = 18f;
        [SerializeField] private float bobAmplitude = 0.03f;
        [SerializeField] private float baseYaw = -30f;

        private GameObject _current;
        private BikeSpecification _spec;
        private float _yaw;

        private void Awake()
        {
            if (mount == null) mount = transform;
            _yaw = baseYaw;
        }

        public void ShowBike(BikeSpecification spec, BikeRuntimeStats stats = null)
        {
            if (spec == null) return;
            if (_spec == spec && _current != null) return;
            _spec = spec;

            if (_current != null) Destroy(_current);
            if (spec.visualPrefab == null) return;

            _current = Instantiate(spec.visualPrefab, mount);
            _current.transform.localPosition = Vector3.zero;
            _current.transform.localRotation = Quaternion.identity;
            GameLayers.SetLayerRecursively(_current, 0);

            var rig = _current.GetComponent<BikeVisualRig>();
            if (rig != null)
            {
                rig.ApplyColors(spec.bodyColor, spec.accentColor, spec.riderColor);
                // Place wheels at their rest offsets (the rig stores them in the chassis frame).
                float radius = spec.wheelRadius;
                if (rig.frontWheel != null) rig.frontWheel.localPosition = new Vector3(spec.frontWheelOffset.x, spec.frontWheelOffset.y, 0f);
                if (rig.rearWheel != null) rig.rearWheel.localPosition = new Vector3(spec.rearWheelOffset.x, spec.rearWheelOffset.y, 0f);
                if (rig.frontForkLower != null) rig.frontForkLower.localPosition = new Vector3(spec.frontWheelOffset.x, spec.frontWheelOffset.y, 0f);
                if (rig.swingArm != null && rig.swingArmPivot != null)
                {
                    Vector3 dir = new Vector3(spec.rearWheelOffset.x, spec.rearWheelOffset.y, 0f) - rig.swingArmPivot.localPosition;
                    rig.swingArm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    rig.swingArm.localPosition = rig.swingArmPivot.localPosition;
                }
                _ = radius;
            }
            // Remove any physics bits that may be on the visual prefab.
            foreach (var c in _current.GetComponentsInChildren<Collider2D>()) Destroy(c);
            foreach (var r in _current.GetComponentsInChildren<Rigidbody2D>()) Destroy(r);
        }

        private void Update()
        {
            if (mount == null) return;
            _yaw += turnSpeed * Time.unscaledDeltaTime;
            mount.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            var p = mount.localPosition;
            p.y = Mathf.Sin(Time.unscaledTime * 1.5f) * bobAmplitude;
            mount.localPosition = p;
        }

        public void Clear()
        {
            if (_current != null) Destroy(_current);
            _current = null;
            _spec = null;
        }
    }
}
