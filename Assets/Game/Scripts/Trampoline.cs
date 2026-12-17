using UnityEngine;

/// <summary>Launches the player upward and plays the trampoline's spring animation.</summary>
public class Trampoline : MonoBehaviour
{
    public float playerBounceSpeed = 7.5f;

    Animator anim;

    void Awake() => anim = GetComponent<Animator>();

    void OnCollisionEnter2D(Collision2D c)
    {
        if (c.transform.position.y < transform.position.y) return; // only things landing on top
        if (anim != null) anim.Play("Jump", 0, 0f);

        PlatformerPlayer player = c.collider.GetComponentInParent<PlatformerPlayer>();
        if (player != null)
        {
            player.Bounce(playerBounceSpeed);
            SoundBank.Play(Sfx.Bounce);
        }
    }
}
