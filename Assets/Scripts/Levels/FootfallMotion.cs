using UnityEngine;

namespace TestGame.Levels
{
    /// <summary>Local camera and first-person rig motion for the corridor sequence.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class FootfallMotion : MonoBehaviour
    {
        [SerializeField] private CharacterController _controller;
        [SerializeField] private Transform[] _rigs = System.Array.Empty<Transform>();
        [SerializeField, Range(0f, 2f)] private float _cameraStrength = 1f;
        [SerializeField, Range(0f, 2f)] private float _handStrength = 1f;

        private Camera _camera;
        private Pose _cameraRest;
        private Pose[] _rest;
        private float _phase;
        private float _weight;
        private float _run;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _cameraRest = new Pose(transform.localPosition, transform.localRotation);
            _rest = new Pose[_rigs.Length];
            for (int i = 0; i < _rigs.Length; i++)
            {
                Transform rig = _rigs[i];
                if (rig != null)
                    _rest[i] = new Pose(rig.localPosition, rig.localRotation);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _controller == null)
                return;

            Vector3 velocity = _controller.velocity;
            float speed = _controller.isGrounded ? new Vector2(velocity.x, velocity.z).magnitude : 0f;
            float stride = Mathf.InverseLerp(0.12f, 4f, speed);
            float sprint = Mathf.InverseLerp(4f, 6.5f, speed);
            float blend = 1f - Mathf.Exp(-15f * dt);
            _weight = Mathf.Lerp(_weight, stride, blend);
            _run = Mathf.Lerp(_run, sprint, blend);

            // One left/right cycle spans two footfalls. No drift against a wall or in the air.
            float steps = 1.68f * Mathf.Sqrt(stride) + 0.72f * sprint;
            _phase = Mathf.Repeat(_phase + Mathf.PI * steps * dt, 2f * Mathf.PI);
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
            Quaternion tilt = Quaternion.Euler(0.28f * drop * hands, 0.42f * sway * hands, -0.8f * sway * hands);
            for (int i = 0; i < _rigs.Length; i++)
            {
                if (_rigs[i] != null && _rigs[i].gameObject.activeInHierarchy)
                    _rigs[i].SetLocalPositionAndRotation(_rest[i].position + offset, _rest[i].rotation * tilt);
            }
        }

        private void OnDisable()
        {
            _weight = _run = _phase = 0f;
            transform.SetLocalPositionAndRotation(_cameraRest.position, _cameraRest.rotation);
            for (int i = 0; i < _rigs.Length; i++)
                if (_rigs[i] != null)
                    _rigs[i].SetLocalPositionAndRotation(_rest[i].position, _rest[i].rotation);
        }
    }
}
