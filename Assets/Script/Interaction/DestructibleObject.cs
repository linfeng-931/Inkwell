using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DestructibleObject : MonoBehaviour, IEnemy
{
    [Header("Attribute")]
    public int maxHealth = 3;
    private int currentHealth;
    private bool isDestroyed = false;

    [Header("Hurt and Destroy Effect")]
    public ParticleSystem hurtParticle;   // child object
    public ParticleSystem destroyParticle; // child object
    public Material hurtMaterial;
    public float flashTime = 0.1f;

    [Header("SFX")]
    public AudioManager audioManager;
    public AudioClip hurtSfx;
    public AudioClip destroySfx;

    [Header("Event")]
    public UnityEvent afterDestroyed;

    private Renderer objRenderer;
    private Material originalMaterial;
    private Coroutine flashRoutine;

    void Awake()
    {
        currentHealth = maxHealth;

        objRenderer = GetComponent<Renderer>();
        if (objRenderer != null) originalMaterial = objRenderer.sharedMaterial;

        if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
    }

    public void TakeDamage(int damage)
    {
        if (isDestroyed) return;

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Break();
        }
        else
        {
            Hurt();
        }
    }

    private void Hurt()
    {
        if (hurtParticle != null) hurtParticle.Play();
        PlaySound(hurtSfx);

        if (objRenderer != null && hurtMaterial != null)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }
    }

    private IEnumerator Flash()
    {
        objRenderer.sharedMaterial = hurtMaterial;
        yield return new WaitForSeconds(flashTime);
        objRenderer.sharedMaterial = originalMaterial;
    }

    private void Break()
    {
        PlayerController player = MapManager.Instance.player.GetComponent<PlayerController>();
        player.rig.linearVelocity = new Vector3(0, player.rig.linearVelocity.y, 0);
        
        isDestroyed = true;
        PlaySound(destroySfx);

        if (destroyParticle != null)
        {
            // detach so it survives after this object is destroyed
            destroyParticle.transform.SetParent(null, true);
            destroyParticle.Play();

            var main = destroyParticle.main;
            float lifeTime = main.duration + main.startLifetime.constantMax;
            Destroy(destroyParticle.gameObject, lifeTime);
        }

        StartCoroutine(PlayEventLater());
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        Destroy(gameObject, 1f); 
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioManager != null && clip != null) audioManager.PlaySFX(clip);
    }

    private IEnumerator PlayEventLater()
    {
        yield return new WaitForSeconds(0.8f);
        afterDestroyed?.Invoke();
    }
}