using UnityEngine;

/// <summary>Hurts the player when it touches this object (saws, spikes, spiked balls, enemies).</summary>
public class DamageOnContact : MonoBehaviour
{
    public int damage = 1;
    [Tooltip("Speed the player is pushed away with.")]
    public float knockback = 3f;
    [Tooltip("Extra upward push (useful in the platformer).")]
    public float knockUp = 0f;

    void OnCollisionEnter2D(Collision2D c) => Hit(c.collider);
    void OnCollisionStay2D(Collision2D c) => Hit(c.collider);
    void OnTriggerEnter2D(Collider2D c) => Hit(c);
    void OnTriggerStay2D(Collider2D c) => Hit(c);

    void Hit(Collider2D other)
    {
        if (!enabled) return;
        Health target = other.GetComponentInParent<Health>();
        if (target == null || !target.isPlayer) return;
        target.TakeDamage(damage, KnockbackFor(other.transform.position, transform.position, knockback, knockUp));
    }

    public static Vector2 KnockbackFor(Vector2 victim, Vector2 source, float force, float up)
    {
        Vector2 away = victim - source;
        if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
        away.Normalize();
        Vector2 v = away * force;
        if (up > 0f) v.y = Mathf.Max(v.y, 0f) + up;
        return v;
    }
}
