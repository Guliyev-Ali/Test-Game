using System;
using TestGame.Core;
using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// A hitscan firearm held by the player: one shot per click (or a stream while held, for automatic weapons), a magazine, reloading with R and spare ammo
    /// from picked-up ammo boxes. Damages anything with <see cref="IDamageable"/>.
    /// Reports to the HUD through <see cref="GameEvents.AmmoChanged"/>.
    /// </summary>
    public sealed class Gun : MonoBehaviour
    {
        [SerializeField] private WeaponConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Shots go from this transform's position along its forward axis. Usually the player camera.")]
        [SerializeField] private Transform _aim;
        [Tooltip("Where ammo boxes are kept. Optional.")]
        [SerializeField] private Inventory _items;

        private readonly PlayerRaycast _shots = new();
        private Transform _owner;
        private int _inMagazine;
        private int _looseReserve;
        private float _nextShotTime;
        private float _reloadEndTime;
        private bool _cursorWasLocked;

        /// <summary>Raised after a shot. The bool says whether it hit something that takes damage.</summary>
        public event Action<Gun, bool> Fired;

        /// <summary>Raised when the trigger is pulled on an empty magazine.</summary>
        public event Action<Gun> DryFired;

        public event Action<Gun> ReloadStarted;
        public event Action<Gun> ReloadFinished;

        /// <summary>Raised when a reload is cut short: the weapon was put away or the player died.</summary>
        public event Action<Gun> ReloadCanceled;

        public WeaponConfig Config => _config;
        public int InMagazine => _inMagazine;
        public int Reserve => _looseReserve + Boxes * _config.RoundsPerBox;
        public bool IsReloading { get; private set; }

        /// <summary>0 hip, 1 fully aimed down the sights. Set by <see cref="WeaponAim"/>.</summary>
        public float AimAmount { get; internal set; }

        /// <summary>0 at the start of a reload, 1 at the end.</summary>
        public float ReloadProgress =>
            IsReloading && _config.ReloadTime > 0f
                ? 1f - Mathf.Clamp01((_reloadEndTime - Time.time) / _config.ReloadTime)
                : 0f;

        /// <summary>Spare rounds already out of their boxes.</summary>
        public int LooseReserve => _looseReserve;

        private int Boxes => _items != null ? _items.CountOf(_config.AmmoItemId) : 0;

        private void Awake()
        {
            var holder = GetComponentInParent<WeaponHolder>();
            _owner = holder != null ? holder.transform : _input != null ? _input.transform : null;
            _inMagazine = _config.StartInMagazine;
            _looseReserve = _config.StartReserve;
        }

        private void OnEnable()
        {
            if (_items != null)
                _items.Changed += OnItemsChanged;

            // Drawing the weapon shows its ammo. Before Start the HUD may not listen yet; Start reports again.
            Report();
        }

        private void OnDisable()
        {
            if (_items != null)
                _items.Changed -= OnItemsChanged;

            CancelReload();
        }

        // Start, not Awake: HUD listeners subscribe in their OnEnable.
        private void Start() => Report();

        private void Update()
        {
            if (IsReloading && Time.time >= _reloadEndTime)
                FinishReload();

            // Nothing starts in the pause menu.
            if (_input != null && Time.timeScale > 0f)
            {
                if (_input.WasReloadPressed)
                    StartReload();

                // The click that locks the cursor again must not fire.
                bool trigger = _config.Automatic ? _input.IsAttackHeld : _input.WasAttackPressed;
                if (trigger && _cursorWasLocked)
                    TryFire();
            }
        }

        private void LateUpdate() => _cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;

        /// <summary>Fires one shot if the gun is ready. Returns true when a round was fired.</summary>
        public bool TryFire()
        {
            if (!isActiveAndEnabled || IsReloading || Time.time < _nextShotTime)
                return false;

            if (_inMagazine <= 0)
            {
                // A held automatic trigger clicks once, not every frame.
                _nextShotTime = Time.time + Mathf.Max(_config.FireInterval, 0.3f);
                DryFired?.Invoke(this);
                if (_config.AutoReloadWhenEmpty)
                    StartReload();
                return false;
            }

            _inMagazine--;
            _nextShotTime = Time.time + _config.FireInterval;
            bool hitTarget = Shoot();
            Fired?.Invoke(this, hitTarget);
            Report();
            return true;
        }

        /// <summary>Starts a reload when the magazine is not full and spare ammo exists.</summary>
        public bool StartReload()
        {
            if (!isActiveAndEnabled || IsReloading || _inMagazine >= _config.MagazineSize || Reserve <= 0)
                return false;

            IsReloading = true;
            _reloadEndTime = Time.time + _config.ReloadTime;
            ReloadStarted?.Invoke(this);
            return true;
        }

        /// <summary>Adds loose spare rounds, for example from the inventory.</summary>
        public void AddRounds(int rounds)
        {
            if (rounds <= 0)
                return;

            _looseReserve += rounds;
            Report();
        }

        /// <summary>Puts back saved ammo, for loading a checkpoint.</summary>
        internal void Restore(int inMagazine, int looseReserve)
        {
            CancelReload();
            _inMagazine = Mathf.Clamp(inMagazine, 0, _config.MagazineSize);
            _looseReserve = Mathf.Max(0, looseReserve);
            Report();
        }

        private void CancelReload()
        {
            if (!IsReloading)
                return;

            IsReloading = false;
            ReloadCanceled?.Invoke(this);
        }

        private void FinishReload()
        {
            IsReloading = false;
            int needed = _config.MagazineSize - _inMagazine;

            // Open new boxes only when the loose rounds are not enough.
            while (_looseReserve < needed && _items != null && _items.TryRemove(_config.AmmoItemId))
                _looseReserve += _config.RoundsPerBox;

            int loaded = Mathf.Min(needed, _looseReserve);
            _looseReserve -= loaded;
            _inMagazine += loaded;
            ReloadFinished?.Invoke(this);
            Report();
        }

        private bool Shoot()
        {
            Vector3 direction = _aim.forward;
            float spread = _config.SpreadAngle * Mathf.Lerp(1f, _config.AimSpreadShare, AimAmount);
            if (spread > 0f)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spread * Mathf.Deg2Rad);
                direction = (direction + _aim.right * offset.x + _aim.up * offset.y).normalized;
            }

            if (!_shots.TryHit(new Ray(_aim.position, direction), _owner, _config.Range, _config.HitLayers,
                    out RaycastHit hit))
                return false;

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive)
                return false;

            float damage = _config.Damage;
            if (hit.collider.TryGetComponent(out WeakSpot weakSpot))
                damage *= weakSpot.DamageMultiplier;

            target.TakeDamage(new DamageInfo(damage, gameObject));
            return true;
        }

        private void OnItemsChanged(string itemId)
        {
            if (itemId == _config.AmmoItemId)
                Report();
        }

        /// <summary>Sends the current ammo to the HUD again, for example when this weapon is drawn.</summary>
        public void ReportAmmo() => Report();

        private void Report() => GameEvents.RaiseAmmoChanged(new AmmoChangedEvent(_inMagazine, Reserve));
    }
}
