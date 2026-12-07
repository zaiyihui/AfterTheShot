using UnityEngine;

public enum WeaponSlot
{
    Main1,
    Main2,
    Sub,
    Melee,
    Throwable
}

public enum WeaponType
{
    Rifle,
    Sniper,
    Shotgun,
    Pistol,
    Melee,
    Grenade,
    Molotov
}

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerWeapon), typeof(PlayerHealth))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2.4f;
    [SerializeField] private Transform weapon;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Bullet bulletPrefab;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Camera mainCamera;
    private PlayerWeapon playerWeapon;
    private PlayerHealth playerHealth;
    private Vector2 moveInput;
    private Vector2 facingDirection = Vector2.right;
    private float aimAngle;
    private float actionAnimationEndTime;
    private string actionAnimation;
    private string currentAnimationState;

    public int currentHealth => playerHealth != null ? playerHealth.CurrentHealth : 0;
    public int maxHealth => playerHealth != null ? playerHealth.MaxHealth : 0;
    public int medkits => playerHealth != null ? playerHealth.Medkits : 0;
    public WeaponSlot CurrentSlot => playerWeapon.CurrentSlot;
    public WeaponType CurrentWeapon => playerWeapon.CurrentWeapon;
    public string CurrentWeaponName => playerWeapon.CurrentWeaponName;
    public string CurrentAmmoDisplay => playerWeapon.CurrentAmmoDisplay;
    public bool ShotgunUnlocked => playerWeapon.ShotgunUnlocked;
    public bool IsDead => playerHealth != null && playerHealth.IsDead;
    public bool HasSearchedAnyBox { get; private set; }
    public int SearchInterruptionVersion { get; private set; }
    public PlayerBackpack Backpack { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;
        playerWeapon = GetComponent<PlayerWeapon>();
        playerHealth = GetComponent<PlayerHealth>();
        playerWeapon.Initialize(this, weapon, muzzle, bulletPrefab);
        playerHealth.Initialize(this);

        Backpack = GetComponent<PlayerBackpack>();
        if (Backpack == null)
        {
            Backpack = gameObject.AddComponent<PlayerBackpack>();
        }
    }

    private void Start()
    {
        Cursor.visible = false;
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (weapon != null)
        {
            SpriteRenderer[] weaponSprites = weapon.GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < weaponSprites.Length; i++)
            {
                weaponSprites[i].enabled = false;
            }
        }

        PlayAnimation("Idle");
    }

    private void Update()
    {
        if (IsDead || IsGameOver())
        {
            moveInput = Vector2.zero;
            return;
        }

        if (Time.timeScale <= 0f)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            playerHealth.TryUseMedkit();
        }

        HandleWeaponSlotInput();
        ReadMovementInput();
        UpdateAim();
        playerWeapon.ProcessInput(facingDirection);
        UpdateAnimation(playerWeapon.IsShooting);
    }

    private void FixedUpdate()
    {
        if (IsDead || IsGameOver() || Time.timeScale <= 0f)
        {
            moveInput = Vector2.zero;
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
            }

            return;
        }

        rb.MovePosition(rb.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    private void ReadMovementInput()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        moveInput = new Vector2(moveX, moveY).normalized;

        if (spriteRenderer != null)
        {
            if (moveX < 0f)
            {
                spriteRenderer.flipX = true;
            }
            else if (moveX > 0f)
            {
                spriteRenderer.flipX = false;
            }
        }
    }

    private void UpdateAim()
    {
        Vector2 aimDirection = facingDirection;
        if (mainCamera != null)
        {
            Vector3 mousePosition = Input.mousePosition;
            mousePosition.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
            Vector2 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mousePosition);
            aimDirection = mouseWorldPosition - rb.position;
        }

        if (aimDirection.sqrMagnitude <= 0f)
        {
            return;
        }

        facingDirection = aimDirection.normalized;
        aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        if (weapon != null)
        {
            weapon.rotation = Quaternion.Euler(0f, 0f, aimAngle);
        }
    }

    private void HandleWeaponSlotInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) playerWeapon.SwitchWeaponSlot(WeaponSlot.Main1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) playerWeapon.SwitchWeaponSlot(WeaponSlot.Main2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) playerWeapon.SwitchWeaponSlot(WeaponSlot.Sub);
        if (Input.GetKeyDown(KeyCode.Alpha4)) playerWeapon.SwitchWeaponSlot(WeaponSlot.Melee);

        if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            if (CurrentSlot == WeaponSlot.Throwable)
            {
                playerWeapon.ToggleThrowable();
            }
            else
            {
                playerWeapon.SwitchWeaponSlot(WeaponSlot.Throwable);
            }
        }
    }

    private void UpdateAnimation(bool isShooting)
    {
        if (IsDead)
        {
            PlayAnimation("Dead");
            return;
        }

        if (Time.time < actionAnimationEndTime)
        {
            PlayAnimation(actionAnimation);
            return;
        }

        if (playerWeapon.IsReloading)
        {
            PlayAnimation("Recharge");
        }
        else if (moveInput.sqrMagnitude > 0f)
        {
            PlayAnimation(isShooting ? "Walk_Shoot" : "Walk");
        }
        else
        {
            PlayAnimation(isShooting ? "Shoot" : "Idle");
        }
    }

    private void PlayAnimation(string stateName)
    {
        if (anim == null || currentAnimationState == stateName)
        {
            return;
        }

        anim.Play(stateName);
        currentAnimationState = stateName;
    }

    public void PlayActionAnimation(string stateName, float duration)
    {
        actionAnimation = stateName;
        actionAnimationEndTime = Time.time + duration;
        PlayAnimation(stateName);
    }

    public void TakeDamage(int damage)
    {
        playerHealth.TakeDamage(damage);
    }

    public void AddMedkit()
    {
        playerHealth.AddMedkit();
    }

    public void Heal(int amount)
    {
        playerHealth.Heal(amount);
    }

    public void HandleDeath()
    {
        moveInput = Vector2.zero;
        playerWeapon.CancelReload();
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        if (anim != null)
        {
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        PlayAnimation("Dead");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoseGame();
        }
        else
        {
            Debug.LogError("无法报告玩家失败：场景中没有 GameManager。", this);
        }
    }

    public bool ApplyLoot(LootDrop drop)
    {
        if (drop.amount <= 0)
        {
            return false;
        }

        switch (drop.itemType)
        {
            case LootItemType.PistolAmmo:
                playerWeapon.AddAmmo(WeaponType.Pistol, drop.amount);
                break;
            case LootItemType.ShotgunAmmo:
                playerWeapon.AddAmmo(WeaponType.Shotgun, drop.amount);
                break;
            case LootItemType.SniperAmmo:
                playerWeapon.AddAmmo(WeaponType.Sniper, drop.amount);
                break;
            case LootItemType.Medkit:
                playerHealth.AddMedkit(drop.amount);
                break;
            case LootItemType.Grenade:
                playerWeapon.AddAmmo(WeaponType.Grenade, drop.amount);
                break;
            case LootItemType.Molotov:
                playerWeapon.AddAmmo(WeaponType.Molotov, drop.amount);
                break;
            case LootItemType.ShotgunUnlockKit:
                playerWeapon.UnlockShotgun();
                break;
            case LootItemType.Scrap:
            case LootItemType.Cloth:
            case LootItemType.Battery:
                if (!Backpack.TryAddMaterial(drop.itemType, drop.amount))
                {
                    Debug.LogWarning($"背包已满，未能收纳 {drop.amount} 个{GetLootItemName(drop.itemType)}。", this);
                    return false;
                }

                break;
        }

        return true;
    }

    public void UnlockShotgun()
    {
        playerWeapon.UnlockShotgun();
    }

    public int GetTotalAmmo(WeaponType type)
    {
        return playerWeapon.GetTotalAmmo(type);
    }

    public bool EquipWeaponInSlot(WeaponSlot slot, WeaponType type)
    {
        return playerWeapon.EquipWeaponInSlot(slot, type);
    }

    public void MarkBoxSearched()
    {
        HasSearchedAnyBox = true;
    }

    public void NotifyDamage()
    {
        SearchInterruptionVersion++;
    }

    public void NotifyWeaponSwitch()
    {
        SearchInterruptionVersion++;
    }

    private static string GetLootItemName(LootItemType itemType)
    {
        switch (itemType)
        {
            case LootItemType.PistolAmmo: return "手枪弹药";
            case LootItemType.ShotgunAmmo: return "霰弹枪弹药";
            case LootItemType.SniperAmmo: return "狙击枪弹药";
            case LootItemType.Medkit: return "医疗包";
            case LootItemType.Grenade: return "手雷";
            case LootItemType.Molotov: return "燃烧瓶";
            case LootItemType.Scrap: return "废料";
            case LootItemType.Cloth: return "布料";
            case LootItemType.Battery: return "电池";
            case LootItemType.ShotgunUnlockKit: return "霰弹枪解锁套件";
            default: return itemType.ToString();
        }
    }

    private static bool IsGameOver()
    {
        return GameManager.Instance != null && GameManager.Instance.IsGameOver;
    }
}
