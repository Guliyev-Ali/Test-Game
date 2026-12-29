using UnityEngine;

namespace TestGame.Levels
{
    /// <summary>Local camera and first-person rig motion for the corridor sequence.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class FootfallMotion : MonoBehaviour
    {
        [SerializeField] private CharacterController _controller;
        [SerializeField] private UnityEngine.Events.UnityEvent<float> _footPlant = new();
        [SerializeField] private Transform[] _rigs = System.Array.Empty<Transform>();
        [SerializeField, Range(0f, 2f)] private float _cameraStrength = 1f;
        [SerializeField, Range(0f, 2f)] private float _handStrength = 1f;

        private Camera _camera;
        private float _nearClip;
        private Pose _cameraRest;
        private Pose[] _rest;
        private Vector3[] _scale;
        private (Light light, float intensity, float range)[] _fill;
        private float _phase;
        private float _weight;
        private float _run;
        private Vector3 _lastPosition;
        private Quaternion _lastLook;
        private Vector3 _lag;
        private float _obstruction;
        private readonly RaycastHit[] _hits = new RaycastHit[12];

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _nearClip = _camera.nearClipPlane;
            _cameraRest = new Pose(transform.localPosition, transform.localRotation);
            _rest = new Pose[_rigs.Length];
            _scale = new Vector3[_rigs.Length];
            _fill = new (Light, float, float)[_rigs.Length];
            for (int i = 0; i < _rigs.Length; i++)
            {
                Transform rig = _rigs[i];
                if (rig != null)
                {
                    _rest[i] = new Pose(rig.localPosition, rig.localRotation);
                    _scale[i] = rig.localScale;
                    Light fill = rig.Find("SoftBounce")?.GetComponent<Light>();
                    if (fill != null)
                        _fill[i] = (fill, fill.intensity, fill.range);
                }
            }
        }

        private void OnEnable()
        {
            _lastPosition = _controller != null ? _controller.transform.position : Vector3.zero;
            _lastLook = transform.parent.rotation;
            _phase = 0.56f * Mathf.PI;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _controller == null)
                return;

            Vector3 position = _controller.transform.position;
            Vector3 velocity = (position - _lastPosition) / dt;
            _lastPosition = position;
            velocity.y = 0f;
            float speed = _controller.isGrounded ? velocity.magnitude : 0f;
            if (speed < 0.35f || speed > 12f || dt > 0.2f)
                speed = 0f;
            float stride = Mathf.InverseLerp(0.12f, 4f, speed);
            float sprint = Mathf.InverseLerp(4f, 6.5f, speed);
            float blend = 1f - Mathf.Exp(-15f * dt);
            _weight = Mathf.Lerp(_weight, stride, blend);
            _run = Mathf.Lerp(_run, sprint, blend);

            // One left/right cycle spans two footfalls. No drift against a wall or in the air.
            float steps = 1.68f * Mathf.Sqrt(stride) + 0.72f * sprint;
            float nextPhase = _phase + Mathf.PI * steps * dt;
            if (nextPhase >= (_phase < Mathf.PI ? Mathf.PI : 2f * Mathf.PI) && speed > 0.75f)
                _footPlant.Invoke(speed);
            _phase = Mathf.Repeat(nextPhase, 2f * Mathf.PI);
            float side = Mathf.Sin(_phase);
            float beat = 2f * _phase;
            float impact = Mathf.Cos(beat) + 0.26f * Mathf.Cos(2f * beat - 0.45f);

            // Roll only: leave the player's look direction and the centre ray unchanged.
            float hip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 70f, _camera.fieldOfView));
            float head = _cameraStrength * _weight * (1f + 0.55f * _run) * Mathf.Lerp(0.25f, 1f, hip);
            transform.SetLocalPositionAndRotation(
                _cameraRest.position + head * new Vector3(0.016f * side, -0.019f * impact, 0f),
                _cameraRest.rotation * Quaternion.Euler(0f, 0f, -0.38f * side * head));

            // At foot plant the rig is near its lateral limit. Sprint adds a delayed, sharper dip.
            float hands = _handStrength * _weight * hip;
            float sway = Mathf.Cos(_phase - 0.14f) * (1f + 0.75f * _run);
            float plant = beat - 0.08f - 0.8f * _run;
            float dip = Mathf.Cos(plant) + (0.1f + 0.1f * _run) * Mathf.Cos(2f * plant);
            float drop = dip * (1f + 1.9f * _run);
            Vector3 offset = hands * new Vector3(
                0.0043f * sway + 0.0011f * impact,
                0.0017f * sway - 0.0034f * drop,
                0.0025f * Mathf.Sin(plant));
            Quaternion look = transform.parent.rotation;
            Vector3 turn = Quaternion.Inverse(_lastLook) * look * Vector3.forward;
            _lastLook = look;
            float strafe = Vector3.Dot(velocity, transform.right);
            Vector3 target = Vector3.ClampMagnitude(new Vector3(turn.y, -turn.x, -turn.x * 1.7f) / dt, 4f);
            target.z -= Mathf.Clamp(strafe * 0.58f, -3f, 3f);
            _lag = Vector3.Lerp(_lag, target, 1f - Mathf.Exp(-10f * dt));
            Vector3 angles = new Vector3(0.28f * drop, 0.42f * sway, -0.8f * sway) * hands;
            Quaternion tilt = Quaternion.Euler(angles + _lag * hip * _handStrength);
            float near = WallProximity();
            _obstruction = Mathf.MoveTowards(_obstruction, near, dt * (near > _obstruction ? 14f : 5f));
            float lower = Mathf.SmoothStep(0f, 1f, _obstruction);
            Quaternion tuck = Quaternion.Euler(16f * lower, -17f * lower, 24f * lower);
            float scale = Mathf.Lerp(1f, 0.34f, lower);
            // Keep the tucked stock in front of the near plane, including during reloads.
            _camera.nearClipPlane = Mathf.Lerp(_nearClip, Mathf.Min(_nearClip, 0.01f), lower);
            for (int i = 0; i < _rigs.Length; i++)
            {
                if (_rigs[i] != null && _rigs[i].gameObject.activeInHierarchy)
                {
                    // Pull the entire visual root inward around the eye. Keep the aim ray untouched.
                    Transform model = _rigs[i].parent;
                    Vector3 eye = model.InverseTransformPoint(transform.position);
                    Vector3 pivot = eye + tuck * ((_rest[i].position - eye) * scale);
                    SetRigScale(i, scale);
                    _rigs[i].SetLocalPositionAndRotation(pivot + offset * scale, tuck * _rest[i].rotation * tilt);
                }
            }
        }

        private void SetRigScale(int index, float scale)
        {
            _rigs[index].localScale = _scale[index] * scale;
            var fill = _fill[index];
            if (fill.light == null)
                return;

            // Light distance shrinks with the rig. Compensate for inverse-square falloff.
            fill.light.intensity = fill.intensity * scale * scale;
            fill.light.range = fill.range * scale;
        }

        private float WallProximity()
        {
            const float radius = 0.18f;
            Vector3 origin = transform.position - transform.up * 0.08f;
            int count = Physics.SphereCastNonAlloc(origin, radius, transform.forward, _hits, 1.12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = 1.3f;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider.transform.IsChildOf(_controller.transform))
                    continue;
                nearest = Mathf.Min(nearest, _hits[i].distance + radius);
            }
            return Mathf.InverseLerp(1.18f, 0.38f, nearest);
        }

        private void OnDisable()
        {
            _weight = _run = _obstruction = 0f;
            _lag = Vector3.zero;
            _camera.nearClipPlane = _nearClip;
            transform.SetLocalPositionAndRotation(_cameraRest.position, _cameraRest.rotation);
            for (int i = 0; i < _rigs.Length; i++)
                if (_rigs[i] != null)
                {
                    SetRigScale(i, 1f);
                    _rigs[i].SetLocalPositionAndRotation(_rest[i].position, _rest[i].rotation);
                }
        }
    }
}
