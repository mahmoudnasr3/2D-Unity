using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Side-view player: run, jump, double jump. Ground friction is read from the floor's physics
/// material, so ice is slippery and mud is slow.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlatformerPlayer : MonoBehaviour
{
    [Header("Running")]
    public float maxSpeed = 2.2f;
    public float groundAcceleration = 30f;
    public float airAcceleration = 16f;
    [Tooltip("Friction of a normal floor. Lower friction = slipperier.")]
    public float normalFriction = 0.6f;
    [Tooltip("Floors with more friction than this slow the player down (mud).")]
    public float mudFriction = 2f;
    public float mudSpeedFactor = 0.45f;

    [Header("Jumping")]
    public float jumpSpeed = 5.6f;
    public float doubleJumpSpeed = 4.8f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.12f;

    Rigidbody2D rb;
    Collider2D col;
    Animator anim;
    SpriteRenderer sr;
    Health health;
    ContactFilter2D groundFilter;
    readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    bool grounded;
    float groundFriction;
    float lastGroundedTime = -10f, lastJumpPressed = -10f;
    int airJumps;
    float stunUntil, hitAnimUntil, doubleJumpAnimUntil;
    bool jumpHeld;
    string current;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        groundFilter = new ContactFilter2D { useTriggers = false };
        groundFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        if (health != null)
        {
            health.Damaged += _ => { stunUntil = Time.time + 0.3f; hitAnimUntil = Time.time + 0.35f; };
            health.Died += _ => hitAnimUntil = float.MaxValue;
        }
    }

    bool CanControl => !GameManager.InputLocked && (health == null || !health.IsDead);

    float InputX()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return 0f;
        float x = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        return x;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (CanControl && kb != null)
        {
            bool pressed = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            jumpHeld = kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
            if (pressed) lastJumpPressed = Time.time;

            float x = InputX();
            if (sr != null && x != 0f) sr.flipX = x < 0f;
        }
        Animate();
    }

    void FixedUpdate()
    {
        CheckGround();
        if (grounded)
        {
            lastGroundedTime = Time.time;
            airJumps = 1;
        }
        if (!CanControl || Time.time < stunUntil) return;

        Vector2 v = rb.linearVelocity;

        bool onMud = grounded && groundFriction > mudFriction;
        float target = InputX() * maxSpeed * (onMud ? mudSpeedFactor : 1f);
        float grip = grounded ? Mathf.Clamp(groundFriction / normalFriction, 0.04f, 1f) : 1f;
        float accel = (grounded ? groundAcceleration : airAcceleration) * grip;
        v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);

        if (Time.time - lastJumpPressed <= jumpBuffer)
        {
            if (Time.time - lastGroundedTime <= coyoteTime)
            {
                v.y = jumpSpeed;
                lastGroundedTime = -10f;
                lastJumpPressed = -10f;
                SoundBank.Play(Sfx.Jump);
            }
            else if (airJumps > 0)
            {
                airJumps--;
                v.y = doubleJumpSpeed;
                lastJumpPressed = -10f;
                doubleJumpAnimUntil = Time.time + 0.3f;
                SoundBank.Play(Sfx.Jump, 0.8f);
            }
        }

        // short hop when the jump key is released early
        if (!jumpHeld && v.y > 0f && !grounded) v.y = Mathf.MoveTowards(v.y, 0f, 30f * Time.fixedDeltaTime);

        rb.linearVelocity = v;
    }

    void CheckGround()
    {
        grounded = false;
        groundFriction = normalFriction;
        if (col == null || rb.linearVelocity.y > 0.1f) return;
        int n = col.Cast(Vector2.down, groundFilter, hits, 0.04f);
        for (int i = 0; i < n; i++)
        {
            if (hits[i].normal.y < 0.6f) continue;
            grounded = true;
            groundFriction = hits[i].collider.friction;
            break;
        }
    }

    /// <summary>Called by trampolines and stomped enemies.</summary>
    public void Bounce(float speed)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, speed);
        airJumps = 1;
        lastGroundedTime = -10f;
    }

    void Animate()
    {
        string state;
        float vy = rb.linearVelocity.y;
        if (Time.time < hitAnimUntil) state = "Hit";
        else if (!grounded && Time.time < doubleJumpAnimUntil) state = "DoubleJump";
        else if (!grounded) state = vy > 0.05f ? "Jump" : "Fall";
        else state = Mathf.Abs(rb.linearVelocity.x) > 0.15f ? "Run" : "Idle";

        if (anim != null && state != current)
        {
            current = state;
            anim.Play(state);
        }
    }
}
