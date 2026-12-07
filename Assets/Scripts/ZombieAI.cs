using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ZombieAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.6f;
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float knockbackForce = 2f;
    [SerializeField] private float knockbackDuration = 0.12f;
    [SerializeField] private float flashDuration = 0.1f;
    public GameObject bloodFXPrefab;

    public int currentHealth { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Collider2D[] colliders;
    private Color originalSpriteColor;
    private Transform player;
    private float nextAttackTime;
    private float knockbackEndTime;
    private Coroutine flashCoroutine;
    private bool isDead;
    private bool isTouchingPlayer;
    private string currentAnimation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        colliders = GetComponentsInChildren<Collider2D>();
        currentHealth = maxHealth;
    }

    private void Start()
    {
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalSpriteColor = spriteRenderer.color;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        PlayAnimation("Zombie_Idle");
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        bool hasTargetInRange = false;
        if (player != null)
        {
            Vector2 directionToPlayer = (Vector2)player.position - rb.position;
            hasTargetInRange = directionToPlayer.sqrMagnitude > 0f &&
                directionToPlayer.sqrMagnitude <= detectionRange * detectionRange;

            if (spriteRenderer != null && directionToPlayer.x != 0f)
            {
                spriteRenderer.flipX = directionToPlayer.x < 0f;
            }
        }

        if (isTouchingPlayer)
        {
            PlayAnimation("Zombie_Attack");
        }
        else if (hasTargetInRange && Time.time >= knockbackEndTime)
        {
            PlayAnimation("Zombie_Walk");
        }
        else
        {
            PlayAnimation("Zombie_Idle");
        }
    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            return;
        }

        if (Time.time < knockbackEndTime)
        {
            return;
        }

        if (player == null)
        {
            return;
        }

        Vector2 direction = (Vector2)player.position - rb.position;
        if (direction.sqrMagnitude <= detectionRange * detectionRange && direction.sqrMagnitude > 0f)
        {
            float nightSpeedMultiplier = DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight ? 1.3f : 1f;
            rb.MovePosition(rb.position + direction.normalized * moveSpeed * nightSpeedMultiplier * Time.fixedDeltaTime);
        }
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, Vector2.zero);
    }

    public void TakeDamage(int damage, Vector2 hitDirection)
    {
        if (damage <= 0 || isDead || currentHealth <= 0)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (bloodFXPrefab != null)
        {
            Instantiate(bloodFXPrefab, transform.position, Quaternion.identity);
        }

        if (currentHealth == 0)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySound(AudioManager.Instance.deathSound);
            }

            Die();
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySound(AudioManager.Instance.hitSound);
        }

        if (spriteRenderer != null)
        {
            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
            }

            flashCoroutine = StartCoroutine(FlashWhite());
        }

        if (hitDirection.sqrMagnitude > 0f)
        {
            rb.AddForce(hitDirection.normalized * knockbackForce, ForceMode2D.Impulse);
            knockbackEndTime = Time.time + knockbackDuration;
        }
    }

    private void Die()
    {
        isDead = true;
        isTouchingPlayer = false;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;

        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalSpriteColor;
            }
        }

        PlayAnimation("Zombie_Dead");
        StartCoroutine(DestroyAfterDeathAnimation());
    }

    private IEnumerator DestroyAfterDeathAnimation()
    {
        yield return new WaitForSeconds(2f);
        Destroy(gameObject);
    }

    private void PlayAnimation(string stateName)
    {
        if (anim == null || currentAnimation == stateName)
        {
            return;
        }

        currentAnimation = stateName;
        anim.Play(stateName);
    }

    private IEnumerator FlashWhite()
    {
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(flashDuration);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        flashCoroutine = null;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        GameObject hitObject = collision.gameObject;
        bool isPlayer = hitObject.CompareTag("Player") || hitObject.transform.root.CompareTag("Player");
        if (!isPlayer || isDead)
        {
            return;
        }

        isTouchingPlayer = true;
        if (Time.time < nextAttackTime)
        {
            return;
        }

        PlayerController playerController = hitObject.GetComponent<PlayerController>();
        if (playerController == null)
        {
            playerController = hitObject.GetComponentInParent<PlayerController>();
        }

        if (playerController == null)
        {
            return;
        }

        playerController.TakeDamage(10);
        nextAttackTime = Time.time + attackCooldown;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        GameObject hitObject = collision.gameObject;
        if (hitObject.CompareTag("Player") || hitObject.transform.root.CompareTag("Player"))
        {
            isTouchingPlayer = false;
        }
    }
}