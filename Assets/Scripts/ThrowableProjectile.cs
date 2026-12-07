using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class ThrowableProjectile : MonoBehaviour
{
    private const float ExplosionRadius = 2.5f;
    private const float FireZoneDuration = 5f;
    private const float FireZoneTick = 1f;

    private Rigidbody2D rb;
    private CircleCollider2D projectileCollider;
    private SpriteRenderer spriteRenderer;
    private WeaponType type;
    private int damage;
    private bool landed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<CircleCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(
        WeaponType projectileType,
        int projectileDamage,
        Vector2 direction,
        float speed,
        float flightDuration)
    {
        type = projectileType;
        damage = projectileDamage;
        rb.gravityScale = 0f;
        rb.velocity = direction.normalized * speed;
        projectileCollider.radius = 0.5f;
        transform.localScale = Vector3.one * 0.22f;

        bool isGrenade = type == WeaponType.Grenade;
        spriteRenderer.sprite = isGrenade
            ? CombatSpriteFactory.GetCircle(new Color(0.1f, 0.85f, 0.2f, 1f))
            : CombatSpriteFactory.GetSquare(new Color(1f, 0.45f, 0.05f, 1f));
        spriteRenderer.color = Color.white;
        spriteRenderer.sortingOrder = 15;

        StartCoroutine(LandAfterFlight(flightDuration));
    }

    private IEnumerator LandAfterFlight(float duration)
    {
        yield return new WaitForSeconds(duration);
        Land();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") ||
            collision.transform.root.CompareTag("Player"))
        {
            return;
        }

        Land();
    }

    private void Land()
    {
        if (landed)
        {
            return;
        }

        landed = true;
        rb.velocity = Vector2.zero;
        rb.simulated = false;
        projectileCollider.enabled = false;

        if (type == WeaponType.Grenade)
        {
            Explode();
        }
        else
        {
            StartCoroutine(Burn());
        }
    }

    private void Explode()
    {
        DamageZombies(ExplosionRadius, damage);
        spriteRenderer.sprite = CombatSpriteFactory.GetCircle(new Color(1f, 0.1f, 0.1f, 0.35f));
        spriteRenderer.color = Color.white;
        transform.localScale = Vector3.one * (ExplosionRadius * 2f);
        Destroy(gameObject, 0.15f);
    }

    private IEnumerator Burn()
    {
        spriteRenderer.sprite = CombatSpriteFactory.GetCircle(new Color(1f, 0.35f, 0.05f, 0.35f));
        spriteRenderer.color = Color.white;
        transform.localScale = Vector3.one * (ExplosionRadius * 2f);

        float elapsed = 0f;
        while (elapsed < FireZoneDuration)
        {
            DamageZombies(ExplosionRadius, damage);
            yield return new WaitForSeconds(FireZoneTick);
            elapsed += FireZoneTick;
        }

        Destroy(gameObject);
    }

    private void DamageZombies(float radius, int damage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        HashSet<ZombieAI> damagedZombies = new HashSet<ZombieAI>();
        for (int i = 0; i < hits.Length; i++)
        {
            ZombieAI zombie = hits[i].GetComponentInParent<ZombieAI>();
            if (zombie == null || !damagedZombies.Add(zombie))
            {
                continue;
            }

            Vector2 knockbackDirection = (Vector2)zombie.transform.position - (Vector2)transform.position;
            if (knockbackDirection.sqrMagnitude > 0f)
            {
                zombie.TakeDamage(damage, knockbackDirection.normalized);
            }
            else
            {
                zombie.TakeDamage(damage);
            }
        }
    }
}
