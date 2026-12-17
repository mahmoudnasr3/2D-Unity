using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down player: moves with forces (so the floor's drag zones make ice slippery and mud slow)
/// and shoots toward the mouse.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayer : MonoBehaviour
{
    [Header("Movement")]
    public float moveForce = 14f;
    public float maxSpeed = 3f;

    [Header("Shooting")]
    public Bullet bulletPrefab;
    public float fireInterval = 0.22f;
    public float bulletSpeed = 7f;

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    Health health;
    Vector2 move, aim = Vector2.right;
    float nextShot, stunUntil, hitAnimUntil;
    string current;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        if (health != null)
        {
            health.Damaged += _ => { stunUntil = Time.time + 0.2f; hitAnimUntil = Time.time + 0.35f; };
            health.Died += _ => hitAnimUntil = float.MaxValue;
        }
    }

    bool CanControl => !GameManager.InputLocked && (health == null || !health.IsDead);

    void Update()
    {
        move = Vector2.zero;
        Keyboard kb = Keyboard.current;
        if (CanControl && kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (move.sqrMagnitude > 1f) move.Normalize();
            if (move != Vector2.zero) aim = move;

            bool fire = kb.spaceKey.isPressed;
            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse != null && cam != null && mouse.leftButton.isPressed)
            {
                Vector3 m = mouse.position.ReadValue();
                m.z = -cam.transform.position.z;
                Vector2 dir = (Vector2)cam.ScreenToWorldPoint(m) - rb.position;
                if (dir.sqrMagnitude > 0.0001f) aim = dir.normalized;
                fire = true;
            }
            if (fire && Time.time >= nextShot) Shoot();
        }

        if (sr != null && Mathf.Abs(aim.x) > 0.01f) sr.flipX = aim.x < 0f;
        Animate();
    }

    void FixedUpdate()
    {
        if (!CanControl || Time.time < stunUntil) return;
        rb.AddForce(move * moveForce * rb.mass);
        if (rb.linearVelocity.magnitude > maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
    }

    void Shoot()
    {
        nextShot = Time.time + fireInterval;
        if (bulletPrefab == null) return;
        Bullet b = Instantiate(bulletPrefab, rb.position + aim * 0.18f, Quaternion.identity);
        b.Launch(aim * bulletSpeed, gameObject);
        SoundBank.Play(Sfx.Shoot, 0.7f);
    }

    void Animate()
    {
        string state;
        if (Time.time < hitAnimUntil) state = "Hit";
        else state = rb.linearVelocity.magnitude > 0.2f ? "Run" : "Idle";
        if (anim != null && state != current)
        {
            current = state;
            anim.Play(state);
        }
    }
}
