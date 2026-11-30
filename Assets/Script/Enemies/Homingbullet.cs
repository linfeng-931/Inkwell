using UnityEngine;
using System.Collections;

public class Homingbullet : MonoBehaviour, IEnemy
{
    [Header("Attribute Setting")]
    public int damage = 1;
    public float explodeWaitTime = 0.5f;
    public float rotateSpeed = 200f;
    public float speed = 6f;
    public float lifeTime = 5f;

    [Header("Animate Setting")]
    public string startAni;
    public string normalAni;
    public string endAni;

    [Header("Detect Setting")]
    public float explodeZone = 1f;

    [Header("Particle Setting")]
    public ParticleSystem readyExplodeParticle;
    public ParticleSystem explodeParticle;

    [Header("Homing Setting")]
    public float lockDistance = 3f;
    private bool directionLocked = false;

    [Header("SFX")]
    public AudioManager audioManager;
    public AudioClip atkSfx;

    private Transform target;
    private Rigidbody rig;
    private Animator animator;
    private bool readyExplode = false;
    private bool startAniEnd = false;
    private Vector3 direction;
    private float startTime;

    void Awake()
    {
        startTime = Time.time;
        animator = GetComponent<Animator>();
        rig = GetComponent<Rigidbody>();
        rig.useGravity = false;
        if (startAni != "") animator.Play(startAni, 0);
        if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    void Update() {
        // check and change animate step
        if(startAni != "" && !startAniEnd)
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName(startAni) && stateInfo.normalizedTime >= 1.0f)
            {
                animator.Play(normalAni);
                startAniEnd = true;
            }
        }

        if((startTime+lifeTime) <= Time.time)
        {
            TriggerExplosion();
        }
    }

    void FixedUpdate()
    {
        if(readyExplode) return;

        if (directionLocked)
        {
            rig.linearVelocity = direction * speed;
            return;
        }

        if (target == null)
        {
            rig.linearVelocity = transform.right * speed;
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.z = 0f;

        // lock direction in range
        if (toTarget.sqrMagnitude <= lockDistance * lockDistance)
        {
            direction = toTarget.normalized;
            directionLocked = true;
            rig.linearVelocity = direction * speed;
            return;
        }

        // homing
        direction = toTarget.normalized;
        rig.linearVelocity = direction * speed;

    }

    private void OnTriggerEnter(Collider other)
    {
        if(readyExplode) return;

        if (other.CompareTag("Player") && target.CompareTag("Player"))
        {
            other.gameObject.transform.GetComponent<PlayerHealth>().TakeDamage(damage, transform.position);
            Destroy(gameObject);
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            TriggerExplosion();
        }
        else if (other.CompareTag("Weapon"))
        {
            TakeDamage(1);
        }
    }

    /// <summary>
    /// ready to explode
    /// </summary>
    private void TriggerExplosion()
    {
        if (!readyExplode)
        {
            readyExplode = true;
            rig.linearVelocity = Vector3.zero;
            StartCoroutine(ExplodeSequence());
        }
    }

    IEnumerator ExplodeSequence()
    {
        if(readyExplodeParticle != null) readyExplodeParticle.Play();

        yield return new WaitForSeconds(explodeWaitTime);

        if (endAni != "") animator.Play(endAni);
        if (readyExplodeParticle != null) readyExplodeParticle.Stop();

        DetachParticles();
        Destroy(gameObject, 0.3f);

        // handle explosion
        if (target != null && Vector3.Distance(transform.position, target.position) <= explodeZone)
        {
            if (target.CompareTag("Player"))
            {
                target.GetComponent<PlayerHealth>().TakeDamage(damage, transform.position);
                audioManager.PlaySFX(atkSfx);
            }
        }

        audioManager.PlaySFX(atkSfx);
    }

    private void DetachParticles()
    {
        if (explodeParticle == null) return;
        explodeParticle.transform.SetParent(null);
        explodeParticle.Play();
        Destroy(explodeParticle.gameObject, 2f);
        explodeParticle = null;
    }

    public void TakeDamage(int damage)
    {
        if(readyExplode) return;

        readyExplode = true;
        rig.linearVelocity = Vector3.zero;
        animator.Play(endAni);
        Destroy(gameObject, 0.5f);
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explodeZone);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, lockDistance);
    }

    #endregion
}
