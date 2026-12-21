using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Code-driven motion for the first-person gun model until real animations exist: recoil on each shot,
    /// a short muzzle flash, and a dip down and to the side while reloading.
    /// </summary>
    public sealed class GunView : MonoBehaviour
    {
        [SerializeField] private Gun _gun;
        [Tooltip("The gun model. It moves around its starting local pose.")]
        [SerializeField] private Transform _model;
        [Tooltip("Short light at the muzzle on each shot. Optional.")]
        [SerializeField] private Light _muzzleLight;

        [Header("Reload pose")]
        [SerializeField] private Vector3 _reloadOffset = new Vector3(0.02f, -0.12f, -0.03f);
        [SerializeField] private Vector3 _reloadTilt = new Vector3(25f, 0f, 35f);

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private float _recoil;
        private float _flashEndTime;

        private void Awake()
        {
            _restPosition = _model.localPosition;
            _restRotation = _model.localRotation;
            if (_muzzleLight != null)
                _muzzleLight.enabled = false;
        }

        private void OnEnable() => _gun.Fired += OnFired;

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            if (_muzzleLight != null)
                _muzzleLight.enabled = false;
        }

        private void LateUpdate()
        {
            WeaponConfig config = _gun.Config;
            _recoil = Mathf.MoveTowards(_recoil, 0f, config.RecoilRecovery * Time.deltaTime);

            // Smooth in and out over the reload.
            float reload = Mathf.Sin(_gun.ReloadProgress * Mathf.PI);
            float kick = _recoil * _recoil;

            _model.localPosition = _restPosition + Vector3.back * (kick * config.RecoilBack) + _reloadOffset * reload;
            _model.localRotation = _restRotation
                * Quaternion.Euler(-kick * config.RecoilKick, 0f, 0f)
                * Quaternion.Euler(_reloadTilt * reload);

            if (_muzzleLight != null)
                _muzzleLight.enabled = Time.time < _flashEndTime;
        }

        /// <summary>Shows or hides the model, when the weapon is drawn or put away.</summary>
        public void SetVisible(bool visible)
        {
            _model.gameObject.SetActive(visible);
            enabled = visible;
        }

        private void OnFired(Gun gun, bool hit)
        {
            _recoil = 1f;
            _flashEndTime = Time.time + gun.Config.MuzzleFlashTime;
        }
    }
}
