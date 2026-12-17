using UnityEngine;

/// <summary>The trophy at the end of the platformer level: touching it wins.</summary>
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    bool reached;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (reached) return;
        Health h = other.GetComponentInParent<Health>();
        if (h == null || !h.isPlayer || h.IsDead) return;

        reached = true;
        Animator anim = GetComponent<Animator>();
        if (anim != null) anim.Play("Pressed");
        if (GameManager.Instance != null) GameManager.Instance.Win();
    }
}
