using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Lets the player feel a hit: the camera shakes and the screen edges flash red. At low health the edges
    /// stay faintly red. Drawn as a quad in front of the camera, so it needs no UI.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class DamageFeedback : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("Transparent unlit material; its base map is replaced by a generated red vignette.")]
        [SerializeField] private Material _flashMaterial;

        [Header("Shake")]
        [SerializeField, Min(0f)] private float _maxShakeAngle = 4f;
        [SerializeField, Min(0f)] private float _maxShakeOffset = 0.04f;
        [Tooltip("How fast the shake calms down, per second.")]
        [SerializeField, Min(0.01f)] private float _shakeRecovery = 1.8f;
        [SerializeField, Min(0.1f)] private float _shakeFrequency = 22f;

        [Header("Red flash")]
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = 0.75f;
        [SerializeField, Min(0.01f)] private float _flashFadeTime = 0.7f;
        [Tooltip("Below this share of max health the edges stay red.")]
        [SerializeField, Range(0f, 1f)] private float _lowHealthShare = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _lowHealthAlpha = 0.35f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private Health _health;
        private Transform _cameraTransform;
        private Vector3 _cameraRestPosition;
        private Quaternion _cameraRestRotation;
        private MeshRenderer _overlay;
        private Material _material;
        private Texture2D _vignette;
        private float _trauma;
        private float _flash;
        private float _seed;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _cameraTransform = _camera.transform;
            _cameraRestPosition = _cameraTransform.localPosition;
            _cameraRestRotation = _cameraTransform.localRotation;
            _seed = Random.value * 100f;
            CreateOverlay();
        }

        private void OnEnable() => _health.Damaged += OnDamaged;

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _cameraTransform.localPosition = _cameraRestPosition;
            _cameraTransform.localRotation = _cameraRestRotation;
            if (_overlay != null)
                _overlay.enabled = false;
        }

        private void OnDestroy()
        {
            if (_vignette != null)
                Destroy(_vignette);
            if (_material != null)
                Destroy(_material);
        }

        private void OnDamaged(DamageInfo damage)
        {
            float strength = Mathf.Clamp01(damage.Amount / (_health.Max * 0.25f));
            _trauma = Mathf.Clamp01(_trauma + Mathf.Lerp(0.45f, 1f, strength));
            _flash = Mathf.Max(_flash, Mathf.Lerp(0.6f, 1f, strength));
        }

        private void LateUpdate()
        {
            UpdateShake();
            UpdateOverlay();
        }

        private void UpdateShake()
        {
            _trauma = Mathf.Max(0f, _trauma - _shakeRecovery * Time.deltaTime);
            float amount = _trauma * _trauma;
            float t = Time.time * _shakeFrequency;

            _cameraTransform.localPosition = _cameraRestPosition + new Vector3(
                Noise(t, 0f), Noise(t, 1f), 0f) * (_maxShakeOffset * amount);
            _cameraTransform.localRotation = _cameraRestRotation * Quaternion.Euler(
                Noise(t, 2f) * _maxShakeAngle * amount,
                Noise(t, 3f) * _maxShakeAngle * amount,
                Noise(t, 4f) * _maxShakeAngle * amount);
        }

        private void UpdateOverlay()
        {
            _flash = Mathf.Max(0f, _flash - Time.deltaTime / _flashFadeTime);

            float lowHealth = 0f;
            float share = _health.Max > 0f ? _health.Current / _health.Max : 0f;
            if (_health.IsAlive && share < _lowHealthShare && _lowHealthShare > 0f)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                lowHealth = (1f - share / _lowHealthShare) * _lowHealthAlpha * pulse;
            }

            float alpha = Mathf.Max(_flash * _flashAlpha, lowHealth);
            _overlay.enabled = alpha > 0.001f;
            if (!_overlay.enabled)
                return;

            FitOverlayToView();
            _material.SetColor(BaseColorId, new Color(0.75f, 0f, 0f, alpha));
        }

        private float Noise(float t, float channel) => Mathf.PerlinNoise(_seed + channel * 10f, t) * 2f - 1f;

        private void CreateOverlay()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Damage Overlay";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(_cameraTransform, false);

            _overlay = quad.GetComponent<MeshRenderer>();
            // Own instance: the vignette texture and the fading colour belong to this player only.
            _material = new Material(_flashMaterial) { name = "Damage Overlay (instance)" };
            _overlay.sharedMaterial = _material;
            _overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _overlay.receiveShadows = false;
            _overlay.enabled = false;

            _vignette = CreateVignette(128);
            _material.SetTexture(BaseMapId, _vignette);
        }

        // Sits just past the near plane and covers the whole view.
        private void FitOverlayToView()
        {
            float distance = _camera.nearClipPlane + 0.01f;
            float height = 2f * distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Transform t = _overlay.transform;
            t.localPosition = new Vector3(0f, 0f, distance);
            t.localRotation = Quaternion.identity;
            t.localScale = new Vector3(height * _camera.aspect * 1.05f, height * 1.05f, 1f);
        }

        // Clear in the middle, opaque at the edges.
        private static Texture2D CreateVignette(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Damage Vignette",
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float t = Mathf.InverseLerp(0.35f, 1.25f, Mathf.Sqrt(dx * dx + dy * dy));
                    float edge = t * t * (3f - 2f * t);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(edge) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
