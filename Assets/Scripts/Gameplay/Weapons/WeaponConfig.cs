using UnityEngine;

namespace TestGame.Gameplay
{
    /// <summary>
    /// Tunable numbers for one firearm. Every gun uses the same code; only this asset differs
    /// (damage, magazine, rate of fire, ammo type).
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponConfig", menuName = "Test Game/Gameplay/Weapon Config")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [SerializeField] private string _displayName = "P9 Pistol";
        [Tooltip("Inventory item of this weapon. The player can draw it only while the item is in the inventory.")]
        [SerializeField] private string _itemId = "p9_pistol";

        [Header("Shot")]
        [SerializeField, Min(0f)] private float _damage = 35f;
        [Tooltip("Minimum seconds between shots. One shot per click.")]
        [SerializeField, Min(0.01f)] private float _fireInterval = 0.22f;
        [Tooltip("Keep firing while the button is held.")]
        [SerializeField] private bool _automatic;
        [SerializeField, Min(0.1f)] private float _range = 60f;
        [Tooltip("Random spread of a shot in degrees.")]
        [SerializeField, Min(0f)] private float _spreadAngle = 0.6f;
        [Tooltip("Layers a shot can hit.")]
        [SerializeField] private LayerMask _hitLayers = Physics.DefaultRaycastLayers;

        [Tooltip("Share of the spread left while aiming down the sights.")]
        [SerializeField, Range(0f, 1f)] private float _aimSpreadShare = 0.2f;

        [Header("Ammo")]
        [SerializeField, Min(1)] private int _magazineSize = 8;
        [SerializeField, Min(0)] private int _startInMagazine = 8;
        [Tooltip("Loose spare rounds at the start, besides ammo boxes picked up later.")]
        [SerializeField, Min(0)] private int _startReserve;
        [Tooltip("Item id of ammo boxes for this gun in the player's collected items.")]
        [SerializeField] private string _ammoItemId = "ammo_9mm";
        [SerializeField, Min(1)] private int _roundsPerBox = 8;
        [SerializeField, Min(0f)] private float _reloadTime = 1.5f;
        [Tooltip("Start reloading by itself when a shot is tried on an empty magazine.")]
        [SerializeField] private bool _autoReloadWhenEmpty = true;

        [Header("Feel")]
        [Tooltip("Degrees the gun model kicks up per shot.")]
        [SerializeField, Min(0f)] private float _recoilKick = 8f;
        [Tooltip("Metres the gun model moves back per shot.")]
        [SerializeField, Min(0f)] private float _recoilBack = 0.05f;
        [Tooltip("How fast the gun settles after a shot (per second).")]
        [SerializeField, Min(0.1f)] private float _recoilRecovery = 10f;
        [SerializeField, Min(0f)] private float _muzzleFlashTime = 0.05f;

        public string DisplayName => _displayName;
        public string ItemId => _itemId;
        public bool Automatic => _automatic;
        public float Damage => _damage;
        public float FireInterval => _fireInterval;
        public float Range => _range;
        public float SpreadAngle => _spreadAngle;
        public LayerMask HitLayers => _hitLayers;
        public float AimSpreadShare => _aimSpreadShare;
        public int MagazineSize => _magazineSize;
        public int StartInMagazine => Mathf.Min(_startInMagazine, _magazineSize);
        public int StartReserve => _startReserve;
        public string AmmoItemId => _ammoItemId;
        public int RoundsPerBox => _roundsPerBox;
        public float ReloadTime => _reloadTime;
        public bool AutoReloadWhenEmpty => _autoReloadWhenEmpty;
        public float RecoilKick => _recoilKick;
        public float RecoilBack => _recoilBack;
        public float RecoilRecovery => _recoilRecovery;
        public float MuzzleFlashTime => _muzzleFlashTime;
    }
}
