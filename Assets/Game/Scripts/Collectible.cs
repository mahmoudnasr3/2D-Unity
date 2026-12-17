using UnityEngine;

/// <summary>Fruit: the player picks it up on touch, it plays the "Collected" animation and disappears.</summary>
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    [Tooltip("Hearts restored when picked up (never above the maximum).")]
    public int heal = 1;

    bool taken;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        Health h = other.GetComponentInParent<Health>();
        if (h == null || !h.isPlayer || h.IsDead) return;

        taken = true;
        h.Heal(heal);
        SoundBank.Play(Sfx.Pickup);
        if (GameManager.Instance != null) GameManager.Instance.FruitCollected();

        GetComponent<Collider2D>().enabled = false;
        Animator anim = GetComponent<Animator>();
        if (anim != null) anim.Play("Collected");
        Destroy(gameObject, 0.35f);
    }
}
