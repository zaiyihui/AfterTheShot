using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 10f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Camera mainCamera;
    private Vector2 direction = Vector2.right;
    private int damage = 15;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        mainCamera = Camera.main;
    }

    public void Initialize(Vector2 initialDirection, WeaponType weaponType, int bulletDamage)
    {
        if (initialDirection.sqrMagnitude > 0f)
        {
            direction = initialDirection.normalized;
        }

        damage = bulletDamage;
        ConfigurePlaceholder(weaponType);
    }

    private void ConfigurePlaceholder(WeaponType weaponType)
    {
        Color color;
        Vector3 size;
        bool circle;

        switch (weaponType)
        {
            case WeaponType.Rifle:
                color = new Color(0.1f, 0.55f, 1f);
                size = new Vector3(0.32f, 0.1f, 1f);
                circle = false;
                break;
            case WeaponType.Sniper:
                color = Color.white;
                size = new Vector3(0.48f, 0.09f, 1f);
                circle = false;
                break;
            case WeaponType.Shotgun:
                color = new Color(1f, 0.45f, 0.05f);
                size = Vector3.one * 0.13f;
                circle = true;
                break;
            default:
                color = new Color(1f, 0.85f, 0.1f);
                size = Vector3.one * 0.11f;
                circle = true;
                break;
        }

        spriteRenderer.sprite = circle
            ? CombatSpriteFactory.GetCircle(color)
            : CombatSpriteFactory.GetSquare(color);
        spriteRenderer.color = Color.white;
        transform.localScale = size;
    }

    private void FixedUpdate()
    {
        rb.MovePosition(rb.position + direction * speed * Time.fixedDeltaTime);
    }

    private void Update()
    {
        if (mainCamera == null)
        {
            return;
        }

        Vector3 viewportPosition = mainCamera.WorldToViewportPoint(transform.position);
        if (viewportPosition.z < 0f || viewportPosition.x < 0f || viewportPosition.x > 1f ||
            viewportPosition.y < 0f || viewportPosition.y > 1f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleImpact(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleImpact(collision.gameObject);
    }

    private void HandleImpact(GameObject hitObject)
    {
        if (hitObject.CompareTag("Player") || hitObject.transform.root.CompareTag("Player"))
        {
            return;
        }

        if (hitObject.CompareTag("Zombie") || hitObject.transform.root.CompareTag("Zombie"))
        {
            ZombieAI zombie = hitObject.GetComponent<ZombieAI>();
            if (zombie == null)
            {
                zombie = hitObject.GetComponentInParent<ZombieAI>();
            }

            if (zombie != null)
            {
                zombie.TakeDamage(damage, direction);
            }
        }

        Destroy(gameObject);
    }
}