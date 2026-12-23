using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Sounds of one gun: a shot, a dry click and a reload. Sits next to its <see cref="Gun"/>, so every weapon has
    /// its own clips. The reload sound is stretched to the weapon's reload time, stops when the reload is cut short
    /// and waits while the game is paused. Empty clips are simply silent.
    /// </summary>
    [RequireComponent(typeof(Gun))]
    public sealed class GunAudio : MonoBehaviour
    {
        [Header("Clips")]
        [SerializeField] private AudioClip _shot;
        [Tooltip("Trigger pulled on an empty magazine. Optional.")]
        [SerializeField] private AudioClip _dryFire;
        [SerializeField] private AudioClip _reload;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float _shotVolume = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _dryFireVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _reloadVolume = 0.7f;

        [Header("Reload")]
        [Tooltip("Change the speed of the reload clip so it ends together with the reload.")]
        [SerializeField] private bool _fitReloadTime = true;
        [Tooltip("Slowest and fastest speed allowed for that. A clip that still does not fit is cut at the end.")]
        [SerializeField] private Vector2 _reloadPitchLimits = new Vector2(0.75f, 1.35f);

        [Header("Sources (optional, made by themselves when empty)")]
        [SerializeField] private AudioSource _shotSource;
        [SerializeField] private AudioSource _reloadSource;

        private Gun _gun;
        private bool _reloadPaused;

        private void Awake()
        {
            _gun = GetComponent<Gun>();
            if (_shotSource == null)
                _shotSource = CreateSource();
            if (_reloadSource == null)
                _reloadSource = CreateSource();
        }

        private void OnEnable()
        {
            _gun.Fired += OnFired;
            _gun.DryFired += OnDryFired;
            _gun.ReloadStarted += OnReloadStarted;
            _gun.ReloadFinished += OnReloadEnded;
            _gun.ReloadCanceled += OnReloadEnded;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            _gun.DryFired -= OnDryFired;
            _gun.ReloadStarted -= OnReloadStarted;
            _gun.ReloadFinished -= OnReloadEnded;
            _gun.ReloadCanceled -= OnReloadEnded;
            OnReloadEnded(_gun);
        }

        // Audio does not follow Time.timeScale, but the reload does.
        private void Update()
        {
            bool pause = _gun.IsReloading && Time.timeScale == 0f;
            if (pause == _reloadPaused)
                return;

            _reloadPaused = pause;
            if (pause)
                _reloadSource.Pause();
            else
                _reloadSource.UnPause();
        }

        // One-shots overlap, so fast automatic fire does not cut its own tail off.
        private void OnFired(Gun gun, bool hit)
        {
            if (_shot != null)
                _shotSource.PlayOneShot(_shot, _shotVolume);
        }

        private void OnDryFired(Gun gun)
        {
            if (_dryFire != null)
                _shotSource.PlayOneShot(_dryFire, _dryFireVolume);
        }

        private void OnReloadStarted(Gun gun)
        {
            if (_reload == null)
                return;

            float time = gun.Config.ReloadTime;
            _reloadSource.pitch = _fitReloadTime && time > 0f
                ? Mathf.Clamp(_reload.length / time, _reloadPitchLimits.x, _reloadPitchLimits.y)
                : 1f;
            _reloadSource.clip = _reload;
            _reloadSource.volume = _reloadVolume;
            _reloadSource.Play();
        }

        private void OnReloadEnded(Gun gun)
        {
            _reloadPaused = false;
            if (_reloadSource != null)
                _reloadSource.Stop();
        }

        // The gun is in the player's hands: plain 2D sound.
        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
