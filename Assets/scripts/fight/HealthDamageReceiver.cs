using UnityEngine;
using UnityEngine.Events;

public class HealthDamageReceiver : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public bool isDead = false;

    [Header("Owner")]
    public Transform ownerRoot;

    [Header("Death")]
    public bool destroyOnDeath = false;
    public bool disableOnDeath = true;

    [Header("Events")]
    public UnityEvent onDamaged;
    public UnityEvent onDeath;

    [Header("Debug")]
    public bool debugLogs = true;

    private void Awake()
    {
        if (ownerRoot == null)
            ownerRoot = transform;

        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    public void TakeDamage(float amount, GameObject damageSource)
    {
        if (isDead)
            return;

        if (amount <= 0f)
            return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        onDamaged?.Invoke();

        if (debugLogs)
        {
            string sourceName = damageSource != null ? damageSource.name : "unknown";
            Debug.Log(gameObject.name + " took " + amount + " damage from " + sourceName + ". Health: " + currentHealth);
        }

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead)
            return;

        if (amount <= 0f)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    public void ResetHealth()
    {
        isDead = false;
        currentHealth = maxHealth;

        if (disableOnDeath && !gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0f;

        onDeath?.Invoke();

        if (debugLogs)
            Debug.Log(gameObject.name + " died.");

        if (destroyOnDeath)
        {
            Destroy(gameObject);
            return;
        }

        if (disableOnDeath)
            gameObject.SetActive(false);
    }

    private void OnValidate()
    {
        if (maxHealth < 1f)
            maxHealth = 1f;

        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }
}