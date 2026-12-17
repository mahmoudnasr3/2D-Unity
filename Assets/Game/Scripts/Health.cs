using System;
using System.Collections;
using UnityEngine;

/// <summary>Hit points for the player or an enemy: damage, healing, invincibility blink, death.</summary>
public class Health : MonoBehaviour
{
    [Min(1)] public int maxHealth = 3;
    [Tooltip("Seconds of invincibility after taking a hit.")]
    public float invincibleTime = 1f;
    public bool isPlayer;
    [Tooltip("Enemies only: seconds before the dead object is removed (lets the hit animation play).")]
    public float destroyDelay = 0.5f;

    public int Current { get; private set; }
    public bool IsDead => Current <= 0;
    public bool IsInvincible => Time.time < invincibleUntil;

    public event Action<Health> Damaged;
    public event Action<Health> Died;

    SpriteRenderer sr;
    Rigidbody2D rb;
    float invincibleUntil;

    void Awake()
    {
        Current = maxHealth;
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>Returns true if the damage was applied.</summary>
    public bool TakeDamage(int amount, Vector2 knockback)
    {
        if (IsDead || IsInvincible || amount <= 0) return false;

        Current = Mathf.Max(0, Current - amount);
        invincibleUntil = Time.time + invincibleTime;
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic && knockback != Vector2.zero)
            rb.linearVelocity = knockback;

        if (IsDead)
        {
            Die();
        }
        else
        {
            SoundBank.Play(isPlayer ? Sfx.Hurt : Sfx.EnemyHit);
            Damaged?.Invoke(this);
            if (invincibleTime > 0.2f) StartCoroutine(Blink());
        }
        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
    }

    public void Kill()
    {
        if (IsDead) return;
        Current = 0;
        Die();
    }

    void Die()
    {
        StopAllCoroutines();
        if (sr != null) sr.color = Color.white;
        SoundBank.Play(isPlayer ? Sfx.Death : Sfx.EnemyDeath);
        Died?.Invoke(this);

        if (!isPlayer)
        {
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            if (rb != null) rb.simulated = false;
            Destroy(gameObject, destroyDelay);
        }
    }

    IEnumerator Blink()
    {
        while (IsInvincible && !IsDead)
        {
            if (sr != null) sr.color = new Color(1f, 0.45f, 0.45f, 0.35f);
            yield return new WaitForSeconds(0.08f);
            if (sr != null) sr.color = Color.white;
            yield return new WaitForSeconds(0.08f);
        }
        if (sr != null) sr.color = Color.white;
    }
}
