using UnityEngine;
using UnityEngine.Events;
using System;
using System.Collections;
using MonsterLove.StateMachine;

[RequireComponent(typeof(Rigidbody))]
public class Muk : MonoBehaviour, IEnemy
{
    public enum States { Idle, Attack, Hurt, Death }
    private StateMachine<States> fsm;

    [Header("Detect Setting")]
    public float sightRange = 10f;
    
    private Transform player;

    [Header("Attack Setting")]
    public float attackCooldown = 2.5f;
    public GameObject mudBulletPrefab;
    public Transform attackStartPoint;

    private float nextAttackTime = 0f;

    [Header("Attribute")]
    public int maxHealth = 4;
    private int currentHealth;

    [Header("Animate")]
    public Animator animator;
    public string idleAni = "Muk_Idle";
    public string attackAni = "Muk_Attack";
    public string damagedAni = "Muk_Damaged";

    [Header("Hurt and Death Effect")]
    public ParticleSystem hurtParticle;
    public ParticleSystem deadParticle;
    public Material hurtMaterial;
    public float flashTime = 0.1f; 

    private Material originalMaterial;
    private Coroutine flashRoutine;

    public UnityEvent afterDead;
    public event Action<Muk> OnDied;

    [Header("SFX")]
    public AudioManager audioManager;
    public AudioClip atkSfx;

    private Rigidbody rig;
    private SpriteRenderer spriteRenderer;
    private bool facingRight = false;

    void Awake()
    {
        rig = GetComponent<Rigidbody>();
        currentHealth = maxHealth;
        fsm = StateMachine<States>.Initialize(this, States.Idle);
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalMaterial = spriteRenderer.material;
    }

    void Start()
    {
        player = MapManager.Instance.player.transform;
        audioManager = MapManager.Instance.audioManager;
        fsm.ChangeState(States.Idle);
    }

    private void FlipTowards(float targetX, float deadZone = 0.05f)
    {
        float dirX = targetX - transform.position.x;

        if (Mathf.Abs(dirX) < deadZone) return;

        if ((dirX > 0 && !facingRight) || (dirX < 0 && facingRight))
        {
            facingRight = !facingRight;
            Vector3 currentScale = transform.localScale;
            currentScale.x *= -1;
            transform.localScale = currentScale;
        }
    }

    private void FacePlayer()
    {
        FlipTowards(player.position.x);
    }

    private bool IsPlayerInSight()
    {
        return Vector3.Distance(transform.position, player.position) <= sightRange;
    }

    public void TakeDamage(int damage)
    {
        if (fsm.State == States.Death) return;

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            fsm.ChangeState(States.Death, StateTransition.Overwrite);
            return;
        }

        PlayFlash(); 
        fsm.ChangeState(States.Hurt, StateTransition.Overwrite);
    }

    private void PlayFlash()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.material = hurtMaterial;
        yield return new WaitForSeconds(flashTime);
        spriteRenderer.material = originalMaterial;
        flashRoutine = null;
    }

    // Idle
    void Idle_Enter()
    {
        animator.Play(idleAni, 0);
    }

    void Idle_Update()
    {
        if (!IsPlayerInSight()) return;

        FacePlayer();

        if (Time.time >= nextAttackTime && Vector3.Distance(transform.position, player.position) <= sightRange)
        {
            fsm.ChangeState(States.Attack);
        }
    }

    // Attack
    IEnumerator Attack_Enter()
    {
        FacePlayer();

        // before attack
        animator.Play(attackAni, 0);
        
        yield return new WaitForSeconds(0.6f);

        // create new mud bullet
        GameObject bullet = Instantiate(mudBulletPrefab, attackStartPoint.position, Quaternion.identity);

        // set target at homing bullet script
        if (bullet.TryGetComponent<Homingbullet>(out Homingbullet homingScript))
        {
            audioManager.PlaySFX(atkSfx);
            homingScript.SetTarget(player);
        }

        yield return new WaitForSeconds(0.4f);

        nextAttackTime = Time.time + attackCooldown;
        fsm.ChangeState(States.Idle);
    }

    // Hurt
    IEnumerator Hurt_Enter()
    {
        FacePlayer();

        animator.Play(damagedAni, 0);
        hurtParticle.Play();
        yield return new WaitForSeconds(0.2f);

        fsm.ChangeState(States.Idle);
    }

    // Death
    void Death_Enter()
    {
        OnDied?.Invoke(this);

        StopAllCoroutines();
        rig.isKinematic = true;

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (deadParticle != null)
        {
            deadParticle.transform.SetParent(null, true);
            deadParticle.Play();

            var main = deadParticle.main;
            float lifeTime = main.duration + main.startLifetime.constantMax;
            Destroy(deadParticle.gameObject, lifeTime);
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = false;
        }

        afterDead?.Invoke();
        Destroy(gameObject);
    }
}
