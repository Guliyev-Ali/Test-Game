using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// First-person motion of one gun: recoil on each shot, a short muzzle flash, a dip while reloading and the move
    /// to the middle of the view when aiming down the sights.
    /// If the model has an Animator with a controller, its states "Idle", "Shoot" and "Reload" (first layer) are
    /// played instead of the code recoil and the reload dip. The code picks the states, so the controller needs no
    /// parameters or transitions. A missing state falls back to the code motion.
    /// </summary>
    public sealed class GunView : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int ShootState = Animator.StringToHash("Shoot");
        private static readonly int ReloadState = Animator.StringToHash("Reload");

        [SerializeField] private Gun _gun;
        [Tooltip("The gun model. It moves around its starting local pose.")]
        [SerializeField] private Transform _model;
        [Tooltip("Short light at the muzzle on each shot. Optional.")]
        [SerializeField] private Light _muzzleLight;

        [Header("Aim pose")]
        [Tooltip("Local position of the model while aiming: the sights on the line of sight.")]
        [SerializeField] private Vector3 _aimPosition = new Vector3(0f, -0.06f, 0.32f);
        [Tooltip("Share of the recoil left while aiming.")]
        [SerializeField, Range(0f, 1f)] private float _aimRecoilShare = 0.5f;

        [Header("Reload pose")]
        [SerializeField] private Vector3 _reloadOffset = new Vector3(0.02f, -0.12f, -0.03f);
        [SerializeField] private Vector3 _reloadTilt = new Vector3(25f, 0f, 35f);

        [Header("Animations (used when the model has an Animator)")]
        [Tooltip("Share of the code recoil and reload dip kept on top of the clips.")]
        [SerializeField, Range(0f, 1f)] private float _codeMotionShare;
        [Tooltip("Seconds to blend into a reload and back to idle.")]
        [SerializeField, Min(0f)] private float _blendTime = 0.1f;

        private Animator _animator;
        private bool _animatorChecked;
        private bool _hasShoot;
        private bool _hasReload;
        private float _reloadClipLength;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private float _recoil;
        private float _flashEndTime;
        private Quaternion _switchRotation = Quaternion.identity;
        private Vector3 _switchOffset;

        private void Awake()
        {
            _restPosition = _model.localPosition;
            _restRotation = _model.localRotation;
            if (_muzzleLight != null)
                _muzzleLight.enabled = false;
        }

        private void OnEnable()
        {
            _gun.Fired += OnFired;
            _gun.ReloadStarted += OnReloadStarted;
            _gun.ReloadFinished += OnReloadEnded;
            _gun.ReloadCanceled += OnReloadEnded;

            // A hidden Animator forgets its state, so it is set up again each time the weapon is drawn.
            _animatorChecked = false;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            _gun.ReloadStarted -= OnReloadStarted;
            _gun.ReloadFinished -= OnReloadEnded;
            _gun.ReloadCanceled -= OnReloadEnded;
            if (_muzzleLight != null)
                _muzzleLight.enabled = false;
        }

        private void LateUpdate()
        {
            if (!_animatorChecked)
                SetUpAnimator();
            ReturnToIdleAfterShot();

            WeaponConfig config = _gun.Config;
            _recoil = Mathf.MoveTowards(_recoil, 0f, config.RecoilRecovery * Time.deltaTime);

            // Smooth in and out over the reload.
            float reload = Mathf.Sin(_gun.ReloadProgress * Mathf.PI) * (_hasReload ? _codeMotionShare : 1f);
            float aim = Mathf.SmoothStep(0f, 1f, _gun.AimAmount);
            float kick = _recoil * _recoil * Mathf.Lerp(1f, _aimRecoilShare, aim)
                * (_hasShoot ? _codeMotionShare : 1f);
            Vector3 pose = Vector3.Lerp(_restPosition, _aimPosition, aim);

            _model.localPosition = _switchRotation * (pose + Vector3.back * (kick * config.RecoilBack)
                + _reloadOffset * reload) + _switchOffset;
            _model.localRotation = _switchRotation * _restRotation
                * Quaternion.Euler(-kick * config.RecoilKick, 0f, 0f)
                * Quaternion.Euler(_reloadTilt * reload);

            if (_muzzleLight != null)
                _muzzleLight.enabled = Time.time < _flashEndTime;
        }

        // Both hands stay on their grips. Swing around the camera, not the mesh origin:
        // rotating the long gun around its receiver would lift the stock into the lens.
        internal void SetSwitchPose(float progress, bool drawing)
        {
            bool longGun = _gun.Config.Automatic;
            float t = Mathf.Clamp01(progress);
            // Pass through the lower edge at speed, easing only near the ready pose.
            float travel = drawing ? 1f - Mathf.Clamp01(t / 0.86f) : t;
            float down = travel * travel * (drawing ? travel : 1f);
            float arc = 4f * down * (1f - down);
            float settle = drawing ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.49f, 1f, t)) : 0f;
            settle *= settle;
            float side = longGun ? -1f : 1f;
            float pitch = 43f * down - (longGun ? 1.8f : 1.1f) * settle;
            float yaw = side * (9f * down + (drawing ? 4f : 2f) * arc);
            float roll = (longGun ? 18f : -22f) * down + (drawing ? 6f : -5f) * arc;
            _switchRotation = Quaternion.Euler(pitch, yaw, roll);
            _switchOffset = new Vector3(side * 0.026f * arc, -0.065f * down,
                -0.035f * arc + 0.007f * settle);
        }

        /// <summary>Shows or hides the model, when the weapon is drawn or put away.</summary>
        public void SetVisible(bool visible)
        {
            if (!visible)
            {
                _switchRotation = Quaternion.identity;
                _switchOffset = Vector3.zero;
            }
            _model.gameObject.SetActive(visible);
            enabled = visible;
        }

        private void OnFired(Gun gun, bool hit)
        {
            _recoil = 1f;
            _flashEndTime = Time.time + gun.Config.MuzzleFlashTime;

            // Play, not a blend: fast shots restart the clip from its first frame.
            if (_hasShoot && CanAnimate)
                _animator.Play(ShootState, 0, 0f);
        }

        private bool CanAnimate => _animator != null && _animator.isActiveAndEnabled;

        private void OnReloadStarted(Gun gun)
        {
            if (!_hasReload || !CanAnimate)
                return;

            // The clip may have any length: it is played so that it ends together with the reload.
            float time = gun.Config.ReloadTime;
            _animator.speed = time > 0f && _reloadClipLength > 0f ? _reloadClipLength / time : 1f;
            _animator.CrossFadeInFixedTime(ReloadState, _blendTime, 0, 0f);
        }

        private void OnReloadEnded(Gun gun)
        {
            if (!_hasReload || !CanAnimate)
                return;

            _animator.speed = 1f;
            _animator.CrossFadeInFixedTime(IdleState, _blendTime, 0);
        }

        private void ReturnToIdleAfterShot()
        {
            if (!_hasShoot || !CanAnimate || _animator.IsInTransition(0))
                return;

            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == ShootState && state.normalizedTime >= 1f)
                _animator.CrossFadeInFixedTime(IdleState, _blendTime, 0);
        }

        // Runs in LateUpdate: by then the Animator of a just shown model is ready.
        private void SetUpAnimator()
        {
            _animatorChecked = true;
            _hasShoot = false;
            _hasReload = false;
            _animator = null;

            foreach (Animator animator in _model.GetComponentsInChildren<Animator>())
            {
                if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null
                    && animator.HasState(0, IdleState))
                {
                    _animator = animator;
                    break;
                }
            }

            if (_animator == null)
                return;

            // The player moves the arms, the clips must not.
            _animator.applyRootMotion = false;
            _animator.speed = 1f;
            _hasShoot = _animator.HasState(0, ShootState);
            _hasReload = _animator.HasState(0, ReloadState);
            if (_hasReload)
            {
                _animator.Play(ReloadState, 0, 0f);
                _animator.Update(0f);
                _reloadClipLength = _animator.GetCurrentAnimatorStateInfo(0).length;
            }

            _animator.Play(IdleState, 0, 0f);
            _animator.Update(0f);

            // A reload started before the first frame of the view.
            if (_gun.IsReloading)
                OnReloadStarted(_gun);
        }
    }
}
