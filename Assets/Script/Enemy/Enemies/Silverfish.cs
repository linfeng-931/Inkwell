using UnityEngine;
using System.Collections;
using MonsterLove.StateMachine;
using System;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody))]
public class Silverfish : MonoBehaviour, IEnemy
{
    public enum States { Idle, Patrol, Chase, Attack, Hurt, Death }
    private StateMachine<States> fsm;

    #if UNITY_EDITOR
    [SerializeField] private bool forceDead = false;
    #endif

    [Header("Attribute")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public int maxHealth = 3;
    private int currentHealth;

    [Header("Detect Setting")]
    public float sightRange = 6f;
    public float attackRange = 1.5f;

    private Transform player;

    [Header("Prevent Setting")]
    public Transform edgeCheckPoint;
    public float rayDistance = 0.5f;
    public LayerMask groundLayer;

    [Header("Separation Setting")]
    public float separationRadius = 0.65f; // detect enemy
    public LayerMask enemyLayer;

    [Header("Stuck Setting")]
    public float stuckTime = 2f;
    public float stuckMoveThreshold = 0.05f;
    public float stuckEscapeDuration = 0.8f;

    private float stuckTimer = 0f;
    private float escapeTimer = 0f;

    private float lastCheckX;
    private bool hasLastCheckPosition = false;
    private float patrolBlockedTimer = 0f;

    [Header("Attack Setting")]
    public float attackCastTime = 0.3f;
    public float attackInterval = 1f;

    [Header("Hurt Setting")]
    public float hurtForceH = 0.1f;
    public float hurtForceV = 0.1f;
    public float hurtStunTime = 0.3f;
    public float noTurnAfterHurt = 0f;
    private float noTurnUntil = 0f;

    [Header("Animate")]
    public Animator animator;
    public string idleAni = "Silverfish_Idle";
    public string walkAni = "Silverfish_Walk";
    public string attackAni = "Silverfish_Attack";
    public string attackEndAni = "Silverfish_Attack_End";
    public string damagedAni = "Silverfish_Damaged";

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
    public event Action<Silverfish> OnDied; // for story

    private Rigidbody rig;
    public bool facingRight = false;
    public bool startFacingRight = false;
    private SpriteRenderer spriteRenderer;
    private PlayerHealth playerHealth;

    private float edgeCheckOffsetX;

    void Awake()
    {
        rig = GetComponent<Rigidbody>();

        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalMaterial = spriteRenderer.material;

        // Prevent unwanted rotation
        rig.constraints = RigidbodyConstraints.FreezeRotation;

        facingRight = startFacingRight;

        Vector3 currentScale = transform.localScale;
        currentScale.x = Mathf.Abs(currentScale.x);
        transform.localScale = currentScale;

        if (edgeCheckPoint != null)
        {
            edgeCheckOffsetX = Mathf.Abs(edgeCheckPoint.localPosition.x);
        }

        spriteRenderer.flipX = facingRight;
        spriteRenderer.flipX = facingRight;
        UpdateEdgeCheckPoint();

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
        #if UNITY_EDITOR
        if(forceDead) TakeDamage(maxHealth);
        #endif
        if (playerHealth.currentHealth == 0)
        {
            if(fsm.State != States.Idle) fsm.ChangeState(States.Idle);
            return;
        }
        if (fsm.State == States.Death) return;
    }

    /// <summary>
    /// check if enemy will touch wall or edge
    /// </summary>
    /// <returns></returns>
    private bool IsPathBlockedOrEdge()
    {
        // Ground enemy only moves on X axis
        Vector3 forwardDirection = facingRight ? Vector3.right : Vector3.left;

        bool isWallAhead = Physics.Raycast(
            transform.position,
            forwardDirection,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        bool isEdgeAhead = false;

        isEdgeAhead = !Physics.Raycast(
            edgeCheckPoint.position,
            Vector3.down,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        // draw ray
        Debug.DrawRay(transform.position, forwardDirection * rayDistance, Color.red);
        Debug.DrawRay(edgeCheckPoint.position, Vector3.down * rayDistance, Color.green);

        return isWallAhead || isEdgeAhead;
    }

    private void Turn()
    {
        facingRight = !facingRight;
        spriteRenderer.flipX = facingRight;

        UpdateEdgeCheckPoint();
    }

    private void UpdateEdgeCheckPoint()
    {
        if (edgeCheckPoint == null) return;

        Vector3 localPos = edgeCheckPoint.localPosition;
        localPos.x = facingRight ? edgeCheckOffsetX : -edgeCheckOffsetX;
        edgeCheckPoint.localPosition = localPos;
    }

    private void FlipToward(float targetX)
    {
        float distanceX =
            targetX - transform.position.x;

        // too close, don't flip
        if (Mathf.Abs(distanceX) < 0.05f)
            return;

        bool targetFacingRight =
            distanceX > 0f;

        // already facing target direction
        if (targetFacingRight == facingRight) return;

        Turn();
    }

    private bool UpdateStuckRecovery(bool isTryingToMove)
    {
        if (escapeTimer > 0f)
        {
            escapeTimer -= Time.deltaTime;
            return true;
        }

        if (!isTryingToMove)
        {
            stuckTimer = 0f;
            lastCheckX = transform.position.x;
            hasLastCheckPosition = true;

            return false;
        }

        if (!hasLastCheckPosition)
        {
            lastCheckX = transform.position.x;
            hasLastCheckPosition = true;

            return false;
        }

        float movedDistance = Mathf.Abs(
            transform.position.x - lastCheckX
        );

        if (movedDistance < stuckMoveThreshold)
        {
            stuckTimer += Time.deltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        lastCheckX = transform.position.x;

        if (stuckTimer >= stuckTime)
        {

            Turn();

            stuckTimer = 0f;
            escapeTimer = stuckEscapeDuration;

            return true;
        }

        return false;
    }

    private bool IsPlayerInSight()
    {
        Vector3 dirToPlayer = player.position - transform.position;
        float distToPlayer = dirToPlayer.sqrMagnitude;

        bool checkY =
            player.position.y >= (transform.position.y - 0.5f);

        return (distToPlayer <= sightRange * sightRange) && checkY;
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

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            fsm.ChangeState(States.Death, StateTransition.Overwrite);
        }
        else
        {
            fsm.ChangeState(States.Hurt, StateTransition.Overwrite);
        }
    }

    /// <summary>
    /// detect other enemy
    /// </summary>
    /// <returns></returns>
    private bool IsAllyAhead()
    {
        Vector3 forwardDir =
            facingRight ? Vector3.right : Vector3.left;

        return Physics.Raycast(
            transform.position,
            forwardDir,
            separationRadius,
            enemyLayer
        );
    }

    #region State

    // Idle (stop)
    IEnumerator Idle_Enter()
    {
        animator.Play(idleAni, 0);
        StopMovement();

        yield return new WaitForSeconds(
            UnityEngine.Random.Range(2f, 3f)
        );

        if (fsm.State == States.Idle)
        {
            fsm.ChangeState(States.Patrol);
        }
    }

    void Idle_Update()
    {
        if (IsPlayerInSight())
        {
            fsm.ChangeState(States.Chase);
        }
    }

    // Idle (Patrol)
    void Patrol_Enter()
    {
        animator.Play(walkAni, 0);
        patrolBlockedTimer = 0f;
    }

    void Patrol_Update()
    {
        if (IsPlayerInSight())
        {
            fsm.ChangeState(States.Chase);
            return;
        }

        bool isBlocked = IsPathBlockedOrEdge();

        if (isBlocked)
        {
            StopHorizontalMovement();
            patrolBlockedTimer += Time.deltaTime;
            if (patrolBlockedTimer >= stuckTime)
            {
                Turn();

                patrolBlockedTimer = 0f;
            }

            return;
        }

        patrolBlockedTimer = 0f;

        rig.linearVelocity = new Vector3(
            (facingRight ? 1f : -1f) * patrolSpeed,
            rig.linearVelocity.y,
            0f
        );
    }

    private bool IsWallAhead()
    {
        Vector3 dir = facingRight ? Vector3.right : Vector3.left;

        bool hit = Physics.Raycast(
            transform.position,
            dir,
            out RaycastHit hitInfo,
            rayDistance,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        Debug.DrawRay(
            transform.position,
            dir * rayDistance,
            hit ? Color.red : Color.green
        );


        return hit;
    }

    private bool IsEdgeAhead()
    {
        return !Physics.Raycast(
            edgeCheckPoint.position,
            Vector3.down,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    // Chase
    void Chase_Enter()
    {
        animator.Play(walkAni, 0);
        StopHorizontalMovement();

        stuckTimer = 0f;
        escapeTimer = 0f;

        lastCheckX = transform.position.x;
        hasLastCheckPosition = true;
    }

    void Chase_Update()
    {
        if (!IsPlayerInSight())
        {
            fsm.ChangeState(States.Idle);
            return;
        }

        if (IsPlayerInAttackRange())
        {
            StopHorizontalMovement();
            fsm.ChangeState(States.Attack);
            return;
        }

        bool isEscaping = UpdateStuckRecovery(true);

        if (!isEscaping && Time.time >= noTurnUntil)
        {
            float dirToPlayer = player.position.x - transform.position.x;
            float deadZone = 0.8f;

            if (Mathf.Abs(dirToPlayer) > deadZone)
            {
                FlipToward(player.position.x);
            }
        }

        if (IsPathBlockedOrEdge() || IsAllyAhead())
        {
            StopHorizontalMovement();
        }
        else
        {
            rig.linearVelocity = new Vector3(
                (facingRight ? 1f : -1f) * chaseSpeed,
                rig.linearVelocity.y,
                0f
            );
        }
    }

    void Chase_Exit()
    {
        StopHorizontalMovement();

        stuckTimer = 0f;
        escapeTimer = 0f;
    }

    // Attack
    IEnumerator Attack_Enter()
    {
        StopMovement();

        FlipToward(player.position.x);

        animator.Play(idleAni, 0);
        yield return new WaitForSeconds(attackCastTime); // ready

        animator.Play(attackAni, 0);
        audioManager.PlaySFX(atkSfx);
        yield return new WaitForSeconds(0.03f); // go

        if (fsm.State == States.Attack && IsPlayerInAttackRange())
        {
            playerHealth.TakeDamage(1, transform.position);
        }

        yield return new WaitForSeconds(0.25f);
        animator.Play(attackEndAni, 0);
        yield return new WaitForSeconds(attackInterval);
        if (fsm.State == States.Attack)
        {
            fsm.ChangeState(States.Chase);
        }
    }

    // Hurt
    IEnumerator Hurt_Enter()
    {
        StopMovement();

        animator.Play(damagedAni, 0);
        spriteRenderer.material = hurtMaterial;
        hurtParticle.Play();

        FlipToward(player.position.x);

        float knockbackDirX =
            transform.position.x >= player.position.x ? 1f : -1f;

        Vector3 knockbackDirection =
            new Vector3(knockbackDirX, 0f, 0f);

        rig.AddForce(
            knockbackDirection * hurtForceH +
            Vector3.up * hurtForceV,
            ForceMode.Impulse
        );

        yield return new WaitForSeconds(0.1f);

        spriteRenderer.material = originalMaterial;

        yield return new WaitForSeconds(hurtStunTime);

        if (IsPlayerInSight())
        {
            fsm.ChangeState(States.Chase);
        }
        else
        {
            fsm.ChangeState(States.Idle);
        }
    }

    // Death
    void Death_Enter()
    {
        OnDied?.Invoke(this);

        StopAllCoroutines();
        StopMovement();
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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // draw edge check point
        Gizmos.color = Color.green;
        Gizmos.DrawLine(edgeCheckPoint.position, edgeCheckPoint.position + Vector3.down * rayDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, separationRadius);
    }

    #endregion

    private void StopMovement()
    {
        rig.linearVelocity = Vector3.zero;
    }

    private void StopHorizontalMovement()
    {
        // Keep Y velocity for gravity
        rig.linearVelocity = new Vector3(0f, rig.linearVelocity.y, 0f);
    }
}