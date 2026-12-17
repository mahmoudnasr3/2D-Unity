using UnityEngine;

public enum EnemyMove { None, Chase, PatrolVertical, PatrolHorizontal }

/// <summary>
/// Enemy behaviour: movement (chase / patrol, or None when something else moves it),
/// run/hit animations, facing, contact damage and optional stomp-to-kill.
/// </summary>
public class EnemyBrain : MonoBehaviour
{
    public EnemyMove move = EnemyMove.Chase;
    public float speed = 1.2f;
    [Tooltip("Patrol: how far from the start point to walk each way.")]
    public float patrolDistance = 0.8f;
    [Tooltip("Chase: start chasing when the player is this close.")]
    public float chaseRange = 3.5f;
    [Tooltip("Seconds to wait before moving when the level starts.")]
    public float startDelay = 1.5f;

    [Header("Contact damage")]
    public int contactDamage = 1;
    public float knockback = 3f;
    public float knockUp = 0f;
    [Tooltip("Platformer: jumping on its head kills it.")]
    public bool stompable;
    public float stompBounce = 4.5f;

    [Header("Animator states")]
    public string runState = "Run";
    public string hitState = "Hit";

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    Health health;
    Transform player;
    Vector2 origin;
    int dir = 1;
    float hitUntil, pauseUntil;
    string current;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        origin = transform.position;
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        if (health != null)
        {
            health.Damaged += _ => hitUntil = Time.time + 0.3f;
            health.Died += _ => hitUntil = float.MaxValue;
        }
        Play(runState);
    }

    void FixedUpdate()
    {
        if (rb == null || move == EnemyMove.None || (health != null && health.IsDead)) return;
        if (Time.timeSinceLevelLoad < startDelay || Time.time < hitUntil || Time.time < pauseUntil || GameManager.InputLocked)
        {
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 20f * Time.fixedDeltaTime);
            return;
        }

        Vector2 pos = rb.position;
        Vector2 v = Vector2.zero;
        switch (move)
        {
            case EnemyMove.Chase:
                if (player != null && Vector2.Distance(pos, player.position) < chaseRange)
                    v = ((Vector2)player.position - pos).normalized * speed;
                break;
            case EnemyMove.PatrolVertical:
                if (pos.y > origin.y + patrolDistance) dir = -1;
                else if (pos.y < origin.y - patrolDistance) dir = 1;
                v = new Vector2(0f, dir * speed);
                break;
            case EnemyMove.PatrolHorizontal:
                if (pos.x > origin.x + patrolDistance) dir = -1;
                else if (pos.x < origin.x - patrolDistance) dir = 1;
                v = new Vector2(dir * speed, 0f);
                break;
        }
        rb.linearVelocity = v;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        // a patrolling enemy that bumps into a wall turns around
        if ((move == EnemyMove.PatrolVertical || move == EnemyMove.PatrolHorizontal) && c.collider.GetComponentInParent<Health>() == null)
            dir = -dir;
        Contact(c);
    }

    void OnCollisionStay2D(Collision2D c) => Contact(c);

    void Contact(Collision2D c)
    {
        if (health != null && health.IsDead) return;
        Health target = c.collider.GetComponentInParent<Health>();
        if (target == null || !target.isPlayer || target.IsDead) return;

        Rigidbody2D prb = c.rigidbody;
        bool fromAbove = c.transform.position.y > transform.position.y + 0.12f &&
                         (prb == null || prb.linearVelocity.y <= 0.5f);
        if (stompable && fromAbove && health != null)
        {
            health.Kill();
            SoundBank.Play(Sfx.Stomp);
            var platformer = prb != null ? prb.GetComponent<PlatformerPlayer>() : null;
            if (platformer != null) platformer.Bounce(stompBounce);
            else if (prb != null) prb.linearVelocity = new Vector2(prb.linearVelocity.x, stompBounce);
            return;
        }
        if (target.TakeDamage(contactDamage, DamageOnContact.KnockbackFor(c.transform.position, transform.position, knockback, knockUp))
            && rb != null && move != EnemyMove.None)
        {
            // back off for a moment so the player can get away
            pauseUntil = Time.time + 1f;
            rb.linearVelocity = DamageOnContact.KnockbackFor(transform.position, c.transform.position, 2f, 0f);
        }
    }

    void Update()
    {
        Vector2 v = rb != null ? rb.linearVelocity : Vector2.zero;
        if (sr != null && Mathf.Abs(v.x) > 0.05f) sr.flipX = v.x < 0f;
        Play(Time.time < hitUntil ? hitState : runState);
    }

    void Play(string state)
    {
        if (anim == null || state == current || string.IsNullOrEmpty(state)) return;
        current = state;
        anim.Play(state);
    }
}
