using StarterAssets;
using UnityEngine;

// Drives the Assassin Girl's own rig while Starter Assets moves the player root.
public sealed class ElysiaPlayerVisual : MonoBehaviour
{
    public StarterAssetsInputs input;
    public CharacterController characterController;

    Animator animator;
    string state;
    float attackUntil;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (!input) input = GetComponentInParent<StarterAssetsInputs>();
        if (!characterController) characterController = GetComponentInParent<CharacterController>();
    }

    void Update()
    {
        if (!animator || !input || !characterController || Time.timeScale == 0f) return;
        if (Time.time < attackUntil) return;
        string next = !characterController.isGrounded ? "Jump" :
            input.move.sqrMagnitude < 0.01f ? "Idle" : input.sprint ? "Run" : "Walk";
        Play(next);
    }

    public void PlayAttack()
    {
        if (!animator) return;
        animator.CrossFade("Attack", 0.08f);
        state = "Attack";
        attackUntil = Time.time + 1.0f;
    }

    void Play(string next)
    {
        if (state == next) return;
        animator.CrossFade(next, 0.12f);
        state = next;
    }
}
