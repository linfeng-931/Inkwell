using UnityEngine;
using System.Collections;
using MonsterLove.StateMachine;
using System;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody))]
public class Flower : MonoBehaviour, IEnemy
{
    public enum States { Idle, Attack, Hurt, Death }
    private StateMachine<States> fsm;

    [Header("Detect Setting")]
    public float attackRange = 1.5f;

    private Transform player;

    [Header("Attack Setting")]
    public float attackDetectDelayTime = 0.3f;
    public float attackInterval = 1f;

    [Header("Animate")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public string idleAni = "Flower_Idle";
    public string attackAni = "Flower_Attack";
    public string attackEndAni = "Flower_Attack_End";

    [Header("Hurt and Death Effect")]
    public ParticleSystem hurtParticle;
    public ParticleSystem deadParticle;
    public Material hurtMaterial;

    private Material originalMaterial;

    [Header("SFX")]
    public AudioManager audioManager;
    public AudioClip atkSfx;

    [Header("Event")]
    public UnityEvent afterDead;
    public event Action<Flower> OnDied; // for story

    private Rigidbody rig;
    private PlayerHealth playerHealth;

    void Awake()
    {
        rig = GetComponent<Rigidbody>();

        originalMaterial = spriteRenderer.material;

        Vector3 currentScale = transform.localScale;
        currentScale.x = Mathf.Abs(currentScale.x);
        transform.localScale = currentScale;

        fsm = StateMachine<States>.Initialize(this, States.Idle);
        if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
    }

    void Start()
    {
        player = MapManager.Instance.player.transform;
        playerHealth = player.GetComponent<PlayerHealth>();
        audioManager = MapManager.Instance.audioManager;
        fsm.ChangeState(States.Idle);
    }

    void Update()
    {
        if (playerHealth.currentHealth == 0)
        {
            if(fsm.State != States.Idle) fsm.ChangeState(States.Idle);
            return;
        }
        if (fsm.State == States.Death) return;
    }

    private bool IsPlayerInAttackRange()
    {
        float sqrDistance =
            (player.position - transform.position).sqrMagnitude;

        return sqrDistance <= attackRange * attackRange;
    }

    public void TakeDamage(int damage)
    {
        if (fsm.State == States.Death) return;
        fsm.ChangeState(States.Hurt, StateTransition.Overwrite);
    }

    #region State

    // Idle (stop)
    void Idle_Enter()
    {
        animator.Play(idleAni, 0);
    }

    void Idle_Update()
    {
        if (IsPlayerInAttackRange())
        {
            fsm.ChangeState(States.Attack);
        }
    }

    // Attack
    IEnumerator Attack_Enter()
    {
        animator.Play(attackAni, 0);
        audioManager.PlaySFX(atkSfx);
        yield return new WaitForSeconds(attackDetectDelayTime);

        if (fsm.State == States.Attack && IsPlayerInAttackRange())
        {
            playerHealth.TakeDamage(1, transform.position);
        }

        yield return new WaitForSeconds(0.25f);
        animator.Play(attackEndAni, 0);
        yield return new WaitForSeconds(attackInterval);
        if (fsm.State == States.Attack)
        {
            fsm.ChangeState(States.Idle);
        }
    }

    // Hurt
    IEnumerator Hurt_Enter()
    {
        spriteRenderer.material = hurtMaterial;
        hurtParticle.Play();

        yield return new WaitForSeconds(0.1f);

        spriteRenderer.material = originalMaterial;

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

        deadParticle.transform.SetParent(null, true);
        deadParticle.Play();

        var main = deadParticle.main;
        float lifeTime = main.duration + main.startLifetime.constantMax;
        Destroy(deadParticle.gameObject, lifeTime);

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = false;
        }

        afterDead?.Invoke();
        Destroy(gameObject);
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    #endregion
}