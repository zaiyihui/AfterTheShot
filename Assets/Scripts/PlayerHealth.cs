using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;
    [SerializeField] private int medkits;

    private PlayerController player;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public int Medkits => medkits;
    public bool IsDead => currentHealth <= 0;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void Initialize(PlayerController owner)
    {
        player = owner;
    }

    public bool TryUseMedkit()
    {
        if (medkits <= 0 || currentHealth >= maxHealth || IsDead)
        {
            return false;
        }

        medkits--;
        Heal(40);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySound(AudioManager.Instance.healSound);
        }

        return true;
    }

    public void AddMedkit(int amount = 1)
    {
        if (amount > 0)
        {
            medkits += amount;
        }
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || IsDead)
        {
            return;
        }

        player.NotifyDamage();
        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log($"{gameObject.name} 受到 {damage} 点伤害，当前生命值：{currentHealth}", this);
        if (IsDead)
        {
            player.HandleDeath();
        }
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
        {
            return;
        }

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }
}
