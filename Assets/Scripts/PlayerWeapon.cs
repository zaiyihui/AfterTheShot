using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerWeapon : MonoBehaviour
{
    private sealed class WeaponData
    {
        public readonly WeaponType Type;
        public readonly int MagazineCapacity;
        public readonly float FireInterval;
        public readonly float ReloadDuration;
        public readonly int Damage;
        public readonly int Pellets;
        public readonly float SpreadAngle;
        public readonly float Range;
        public int MagazineAmmo;
        public int ReserveAmmo;

        public WeaponData(
            WeaponType type,
            int magazineCapacity,
            int magazineAmmo,
            int reserveAmmo,
            float fireInterval,
            float reloadDuration,
            int damage,
            int pellets = 1,
            float spreadAngle = 0f,
            float range = 0f)
        {
            Type = type;
            MagazineCapacity = magazineCapacity;
            MagazineAmmo = magazineAmmo;
            ReserveAmmo = reserveAmmo;
            FireInterval = fireInterval;
            ReloadDuration = reloadDuration;
            Damage = damage;
            Pellets = pellets;
            SpreadAngle = spreadAngle;
            Range = range;
        }
    }

    private const float ThrowSpeed = 8f;
    private const int FireZoneDamage = 15;

    public GameObject muzzleFlashPrefab;

    private PlayerController player;
    private Transform weapon;
    private Transform muzzle;
    private Bullet bulletPrefab;
    private Coroutine reloadCoroutine;
    private float nextFireTime;
    private bool isReloading;
    private bool shotgunUnlocked;
    private bool shotgunUnlockGrantedThisRun;
    private readonly Dictionary<WeaponSlot, WeaponData> equippedWeapons =
        new Dictionary<WeaponSlot, WeaponData>();
    private readonly Dictionary<WeaponType, WeaponData> weaponDataByType =
        new Dictionary<WeaponType, WeaponData>();

    public WeaponSlot CurrentSlot { get; private set; } = WeaponSlot.Main1;
    public WeaponType CurrentWeapon => equippedWeapons[CurrentSlot].Type;
    public string CurrentWeaponName => GetWeaponName(CurrentWeapon);
    public string CurrentAmmoDisplay => GetAmmoDisplay(equippedWeapons[CurrentSlot]);
    public bool ShotgunUnlocked => shotgunUnlocked;
    public bool IsReloading => isReloading;
    public bool IsShooting { get; private set; }

    private void Awake()
    {
        InitializeWeapons();
    }

    public void Initialize(PlayerController owner, Transform weaponTransform, Transform muzzleTransform, Bullet bullet)
    {
        player = owner;
        weapon = weaponTransform;
        muzzle = muzzleTransform;
        bulletPrefab = bullet;
    }

    public void ProcessInput(Vector2 facingDirection)
    {
        IsShooting = false;
        if (player == null || player.IsDead || IsGameOver())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            TryStartReload();
        }

        WeaponData currentWeapon = equippedWeapons[CurrentSlot];
        bool isFirearm = IsFirearm(currentWeapon.Type);
        IsShooting = isFirearm && Input.GetMouseButton(0) && !isReloading &&
            currentWeapon.MagazineAmmo > 0;

        if (isFirearm && IsShooting && Time.time >= nextFireTime)
        {
            FireCurrentWeapon(currentWeapon, facingDirection);
        }
        else if (!isFirearm && Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            if (currentWeapon.Type == WeaponType.Melee)
            {
                PerformMeleeAttack(currentWeapon, facingDirection);
            }
            else
            {
                ThrowItem(currentWeapon, facingDirection);
            }
        }
    }

    public void SwitchWeaponSlot(WeaponSlot slot)
    {
        if (CurrentSlot == slot)
        {
            return;
        }

        CancelReload();
        CurrentSlot = slot;
        player.NotifyWeaponSwitch();
        PlaySwitchAnimation(CurrentWeapon);
    }

    public void ToggleThrowable()
    {
        WeaponType nextType = CurrentWeapon == WeaponType.Grenade
            ? WeaponType.Molotov
            : WeaponType.Grenade;
        EquipWeaponInSlot(WeaponSlot.Throwable, nextType);
    }

    public bool EquipWeaponInSlot(WeaponSlot slot, WeaponType type)
    {
        if (!IsValidWeaponForSlot(slot, type))
        {
            Debug.LogWarning($"无法将{GetWeaponName(type)}装备到{GetSlotName(slot)}槽位。", this);
            return false;
        }

        CancelReload();
        equippedWeapons[slot] = weaponDataByType[type];
        player.NotifyWeaponSwitch();

        if (CurrentSlot == slot)
        {
            PlaySwitchAnimation(type);
        }

        return true;
    }

    public int GetTotalAmmo(WeaponType type)
    {
        if (!weaponDataByType.TryGetValue(type, out WeaponData data))
        {
            return 0;
        }

        return IsFirearm(type)
            ? data.MagazineAmmo + data.ReserveAmmo
            : data.ReserveAmmo;
    }

    public void AddAmmo(WeaponType type, int amount)
    {
        if (weaponDataByType.TryGetValue(type, out WeaponData data))
        {
            data.ReserveAmmo += amount;
        }
    }

    public void UnlockShotgun()
    {
        if (shotgunUnlockGrantedThisRun || shotgunUnlocked)
        {
            return;
        }

        shotgunUnlockGrantedThisRun = true;
        shotgunUnlocked = true;
        WeaponData shotgun = weaponDataByType[WeaponType.Shotgun];
        shotgun.MagazineAmmo = Mathf.Min(shotgun.MagazineCapacity, shotgun.MagazineAmmo + 6);
        EquipWeaponInSlot(WeaponSlot.Main2, WeaponType.Shotgun);
    }

    public void CancelReload()
    {
        if (reloadCoroutine == null)
        {
            return;
        }

        StopCoroutine(reloadCoroutine);
        reloadCoroutine = null;
        isReloading = false;
    }

    private void InitializeWeapons()
    {
        weaponDataByType[WeaponType.Rifle] =
            new WeaponData(WeaponType.Rifle, 30, 30, 120, 0.12f, 1.2f, 20);
        weaponDataByType[WeaponType.Sniper] =
            new WeaponData(WeaponType.Sniper, 1, 1, 3, 1.2f, 1.5f, 100);
        weaponDataByType[WeaponType.Shotgun] =
            new WeaponData(WeaponType.Shotgun, 6, 0, 0, 0.8f, 1.5f, 15, 8, 45f);
        weaponDataByType[WeaponType.Pistol] =
            new WeaponData(WeaponType.Pistol, 12, 12, 24, 0.3f, 0.8f, 15);
        weaponDataByType[WeaponType.Melee] =
            new WeaponData(WeaponType.Melee, 0, 0, 0, 0.45f, 0f, 35, range: 1.25f);
        weaponDataByType[WeaponType.Grenade] =
            new WeaponData(WeaponType.Grenade, 0, 0, 1, 0.5f, 0f, 100);
        weaponDataByType[WeaponType.Molotov] =
            new WeaponData(WeaponType.Molotov, 0, 0, 2, 0.5f, 0f, FireZoneDamage);

        equippedWeapons[WeaponSlot.Main1] = weaponDataByType[WeaponType.Rifle];
        equippedWeapons[WeaponSlot.Main2] = weaponDataByType[WeaponType.Sniper];
        equippedWeapons[WeaponSlot.Sub] = weaponDataByType[WeaponType.Pistol];
        equippedWeapons[WeaponSlot.Melee] = weaponDataByType[WeaponType.Melee];
        equippedWeapons[WeaponSlot.Throwable] = weaponDataByType[WeaponType.Grenade];
    }

    private void TryStartReload()
    {
        WeaponData currentWeapon = equippedWeapons[CurrentSlot];
        if (!IsFirearm(currentWeapon.Type) || isReloading ||
            currentWeapon.ReserveAmmo <= 0 ||
            currentWeapon.MagazineAmmo >= currentWeapon.MagazineCapacity)
        {
            return;
        }

        reloadCoroutine = StartCoroutine(Reload(currentWeapon));
    }

    private IEnumerator Reload(WeaponData weaponData)
    {
        isReloading = true;
        yield return new WaitForSeconds(weaponData.ReloadDuration);
        if (player != null && !player.IsDead)
        {
            int amountToLoad = Mathf.Min(
                weaponData.MagazineCapacity - weaponData.MagazineAmmo,
                weaponData.ReserveAmmo);
            weaponData.MagazineAmmo += amountToLoad;
            weaponData.ReserveAmmo -= amountToLoad;
        }

        isReloading = false;
        reloadCoroutine = null;
    }

    private void FireCurrentWeapon(WeaponData data, Vector2 facingDirection)
    {
        if (IsGameOver())
        {
            return;
        }

        if (bulletPrefab == null)
        {
            Debug.LogError("无法开火：尚未指定子弹预制体。", this);
            return;
        }

        Vector3 spawnPosition = muzzle != null ? muzzle.position : transform.position;
        if (data.Type == WeaponType.Shotgun)
        {
            float startAngle = -data.SpreadAngle * 0.5f;
            float angleStep = data.Pellets > 1 ? data.SpreadAngle / (data.Pellets - 1) : 0f;
            for (int i = 0; i < data.Pellets; i++)
            {
                float angle = startAngle + angleStep * i;
                Vector2 direction = Quaternion.Euler(0f, 0f, angle) * facingDirection;
                FireBullet(spawnPosition, direction, data.Type, data.Damage);
            }
        }
        else
        {
            FireBullet(spawnPosition, facingDirection, data.Type, data.Damage);
        }

        if (muzzleFlashPrefab != null)
        {
            Quaternion flashRotation = muzzle != null ? muzzle.rotation : transform.rotation;
            GameObject flash = Instantiate(muzzleFlashPrefab, spawnPosition, flashRotation);
            Destroy(flash, 0.05f);
        }

        data.MagazineAmmo--;
        nextFireTime = Time.time + data.FireInterval;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySound(AudioManager.Instance.gunSound);
        }
    }

    private void FireBullet(Vector3 spawnPosition, Vector2 direction, WeaponType type, int damage)
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        Bullet bullet = Instantiate(bulletPrefab, spawnPosition, rotation);
        bullet.Initialize(direction, type, damage);
    }

    private void PerformMeleeAttack(WeaponData data, Vector2 facingDirection)
    {
        if (IsGameOver())
        {
            return;
        }

        Vector2 center = (Vector2)transform.position + facingDirection * data.Range * 0.55f;
        float hitRadius = data.Range * 0.7f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, hitRadius);
        HashSet<ZombieAI> hitZombies = new HashSet<ZombieAI>();
        for (int i = 0; i < hits.Length; i++)
        {
            ZombieAI zombie = hits[i].GetComponentInParent<ZombieAI>();
            if (zombie == null || !hitZombies.Add(zombie))
            {
                continue;
            }

            Vector2 knockbackDirection = (Vector2)zombie.transform.position - (Vector2)transform.position;
            if (knockbackDirection.sqrMagnitude == 0f)
            {
                knockbackDirection = facingDirection;
            }

            zombie.TakeDamage(data.Damage, knockbackDirection.normalized);
        }

        CreateMeleeEffect(center, new Color(1f, 0.15f, 0.15f, 0.4f),
            new Vector2(data.Range * 2f, data.Range * 2f), 0.1f);
        player.PlayActionAnimation("Attack", 0.15f);
        nextFireTime = Time.time + data.FireInterval;
    }

    private void ThrowItem(WeaponData data, Vector2 facingDirection)
    {
        if (IsGameOver() || data.ReserveAmmo <= 0)
        {
            return;
        }

        Vector2 origin = muzzle != null ? (Vector2)muzzle.position : (Vector2)transform.position;
        Vector2 toTarget = facingDirection * 5f;
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Vector3 mousePosition = Input.mousePosition;
            mousePosition.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
            toTarget = (Vector2)mainCamera.ScreenToWorldPoint(mousePosition) - origin;
        }

        Vector2 direction = toTarget.sqrMagnitude > 0f ? toTarget.normalized : facingDirection;
        float distance = Mathf.Clamp(toTarget.magnitude, 0.5f, 8f);
        float flightDuration = distance / ThrowSpeed;

        GameObject projectileObject = new GameObject(data.Type.ToString());
        projectileObject.transform.position = origin;
        projectileObject.AddComponent<SpriteRenderer>();
        ThrowableProjectile projectile = projectileObject.AddComponent<ThrowableProjectile>();
        projectile.Initialize(data.Type, data.Damage, direction, ThrowSpeed, flightDuration);

        data.ReserveAmmo--;
        player.PlayActionAnimation("Cast", 0.15f);
        nextFireTime = Time.time + data.FireInterval;
    }

    private void CreateMeleeEffect(Vector2 position, Color color, Vector2 size, float duration)
    {
        GameObject effect = new GameObject("MeleeEffect");
        effect.transform.position = position;
        effect.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sprite = CombatSpriteFactory.GetCircle(color);
        renderer.color = Color.white;
        renderer.sortingOrder = 20;
        Destroy(effect, duration);
    }

    private void PlaySwitchAnimation(WeaponType type)
    {
        string stateName = type == WeaponType.Melee
            ? "Attack"
            : IsThrowable(type) ? "Cast" : "Shoot";
        player.PlayActionAnimation(stateName, 0.15f);
    }

    private static bool IsValidWeaponForSlot(WeaponSlot slot, WeaponType type)
    {
        switch (slot)
        {
            case WeaponSlot.Main1:
            case WeaponSlot.Main2:
                return type == WeaponType.Rifle || type == WeaponType.Sniper || type == WeaponType.Shotgun;
            case WeaponSlot.Sub:
                return type == WeaponType.Pistol;
            case WeaponSlot.Melee:
                return type == WeaponType.Melee;
            case WeaponSlot.Throwable:
                return IsThrowable(type);
            default:
                return false;
        }
    }

    private static bool IsFirearm(WeaponType type)
    {
        return type == WeaponType.Rifle || type == WeaponType.Sniper ||
            type == WeaponType.Shotgun || type == WeaponType.Pistol;
    }

    private static bool IsThrowable(WeaponType type)
    {
        return type == WeaponType.Grenade || type == WeaponType.Molotov;
    }

    private static string GetWeaponName(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Rifle: return "步枪";
            case WeaponType.Sniper: return "狙击枪";
            case WeaponType.Shotgun: return "霰弹枪";
            case WeaponType.Pistol: return "手枪";
            case WeaponType.Melee: return "匕首";
            case WeaponType.Grenade: return "手雷";
            case WeaponType.Molotov: return "燃烧瓶";
            default: return type.ToString();
        }
    }

    private static string GetSlotName(WeaponSlot slot)
    {
        switch (slot)
        {
            case WeaponSlot.Main1: return "主武器 1";
            case WeaponSlot.Main2: return "主武器 2";
            case WeaponSlot.Sub: return "副武器";
            case WeaponSlot.Melee: return "近战";
            case WeaponSlot.Throwable: return "投掷物";
            default: return slot.ToString();
        }
    }

    private static string GetAmmoDisplay(WeaponData data)
    {
        if (IsFirearm(data.Type))
        {
            return $"{data.MagazineAmmo}/{data.ReserveAmmo}";
        }

        return data.Type == WeaponType.Melee ? "∞" : data.ReserveAmmo.ToString();
    }

    private static bool IsGameOver()
    {
        return GameManager.Instance != null && GameManager.Instance.IsGameOver;
    }
}
