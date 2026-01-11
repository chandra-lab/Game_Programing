using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("References")]
    public Transform trans;
    public Transform projectileSeekPoint;

    [Header("Stats")]
    [Tooltip("Base health for this enemy at level 1.")]
    public float maxHealth = 10f;

    [Tooltip("Extra health added per player level above 1.")]
    public float healthGainPerLevel = 2f;

    [HideInInspector] public float health;
    [HideInInspector] public bool alive = true;

    // Methods:
    public void TakeDamage(float amount)
    {
        // Ignore damage if already dead
        if (!alive)
            return;

        // Only proceed if damage taken is more than 0:
        if (amount > 0f)
        {
            // Reduce health by 'amount' but don't go under 0:
            health = Mathf.Max(health - amount, 0f);

            // If all health is lost,
            if (health <= 0f)
            {
                // ...call Die:
                Die();
            }
        }
    }

    public void Die()
    {
        if (!alive)
            return;

        alive = false;
        Destroy(gameObject);
    }

    /// <summary>
    /// Called when the enemy reaches the leak/end point.
    /// Reduces player lives and destroys this enemy.
    /// </summary>
    public void Leak()
    {
        if (!alive)
            return;

        alive = false;

        // Assumes Player.remainingLives is a static int.
        // Player.remainingLives -= 1;
        Player.remainingLives = Mathf.Max(0, Player.remainingLives - 1);


        Destroy(gameObject);
    }

    // Unity events:
    protected virtual void Start()
    {
        // Optionally guard against Player.level not being set yet.
        // Assumes Player.level is a static int >= 1.
        if (Player.level > 1)
        {
            maxHealth = maxHealth + (healthGainPerLevel * (Player.level - 1));
        }

        health = maxHealth;

        // Optional: auto-assign trans if missing
        if (trans == null)
        {
            trans = transform;
        }
    }
}
