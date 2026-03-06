using System;
using UnityEngine;
using RedRunner.Characters;

public class PirateAnimator : MonoBehaviour
{
    [Header("Referencias")]
    public RedCharacter redCharacter;
    public Animator pirateAnimator;

    [Header("Umbrales")]
    public float runThreshold = 2f;

    private string currentState = "";
    private Rigidbody2D rb;
    private bool isPlayingOneShot = false;
    private float oneShotTimer = 0f;
    private bool isDead = false;

    void Start()
    {
        if (redCharacter != null)
        {
            rb = redCharacter.GetComponent<Rigidbody2D>();
            if (redCharacter.IsDead != null)
                redCharacter.IsDead.AddEvent(OnPlayerDied, this);
        }
    }

    void OnDestroy()
    {
        if (redCharacter != null && redCharacter.IsDead != null)
            redCharacter.IsDead.RemoveEvent((Action<bool>)OnPlayerDied);
    }

    void OnPlayerDied(bool dead)
    {
        if (dead)
        {
            isDead = true;
            pirateAnimator.enabled = true;
            pirateAnimator.Play("Human_Defeated");
            currentState = "Human_Defeated";
        }
        else
        {
            isDead = false;
            currentState = "";
        }
    }

    void Update()
    {
        if (redCharacter == null || pirateAnimator == null) return;

        if (rb == null)
            rb = redCharacter.GetComponent<Rigidbody2D>();

        if (rb == null) return;

        if (isPlayingOneShot)
        {
            oneShotTimer -= Time.deltaTime;
            if (oneShotTimer <= 0f)
                isPlayingOneShot = false;
            SyncOrientation();
            return;
        }

        UpdateAnimationState();
        SyncOrientation();
    }

    void UpdateAnimationState()
    {
        if (isDead)
        {
            PlayState("Human_Defeated");
            return;
        }

        if (redCharacter.IsDead != null && redCharacter.IsDead.Value)
        {
            isDead = true;
            if (!pirateAnimator.enabled) pirateAnimator.enabled = true;
            PlayState("Human_Defeated");
            return;
        }

        float inputX = Mathf.Abs(Input.GetAxis("Horizontal"));

        // Detectar salto por velocidad Y — más fiable que GroundCheck
        bool isInAir = Mathf.Abs(rb.linearVelocity.y) > 0.5f;

        if (isInAir)
        {
            PlayState("Pirat01_Jump");
            return;
        }

        if (inputX > 0.5f) { PlayState("Human_Running"); return; }
        if (inputX > 0.1f) { PlayState("Pirat01_Walking"); return; }
        PlayState("Pirat01_Idle");
    }

    void PlayState(string stateName)
    {
        if (currentState == stateName) return;
        currentState = stateName;
        pirateAnimator.Play(stateName);
    }

    public void PlayOnce(string stateName, float duration = 0.6f)
    {
        isPlayingOneShot = true;
        oneShotTimer = duration;
        currentState = stateName;
        pirateAnimator.Play(stateName);
    }

    void SyncOrientation()
    {
        float parentScaleX = redCharacter.transform.localScale.x;
        if (parentScaleX == 0) return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(parentScaleX);
        transform.localScale = scale;
    }
}