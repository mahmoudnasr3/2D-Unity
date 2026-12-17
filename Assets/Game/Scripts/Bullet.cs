using UnityEngine;

/// <summary>Player bullet: flies straight, damages enemies, pushes crates, stops at walls.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    public int damage = 1;
    public float lifetime = 2f;
    public float knockback = 1.5f;

    Rigidbody2D rb;
    Vector2 velocity;
    GameObject owner;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    public void Launch(Vector2 v, GameObject shooter)
    {
        velocity = v;
        owner = shooter;
        rb.linearVelocity = v;
        transform.right = v;
        Destroy(gameObject, lifetime);
    }

    // keep a constant speed even inside the floor's drag zones
    void FixedUpdate() => rb.linearVelocity = velocity;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return; // floor zones, fruit, other bullets
        Rigidbody2D body = other.attachedRigidbody;
        if (owner != null && body != null && body.gameObject == owner) return;

        Health h = other.GetComponentInParent<Health>();
        if (h != null)
        {
            if (h.isPlayer) return;
            h.TakeDamage(damage, velocity.normalized * knockback);
        }
        else if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
        {
            body.AddForce(velocity.normalized * 0.3f, ForceMode2D.Impulse);
        }
        Destroy(gameObject);
    }
}
