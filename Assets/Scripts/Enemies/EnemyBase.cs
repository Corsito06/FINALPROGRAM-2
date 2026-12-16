using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState
{
    Patrulla,
    Persecucion,
    Ataque,
    Muerto
}

[RequireComponent(typeof(NavMeshAgent))]
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    private const string SpeedParamName = "Speed";
    private const string AttackParamName = "Attack";

    private static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();

    public static int ActiveEnemyCount
    {
        get
        {
            ActiveEnemies.RemoveAll(e => e == null || e.CurrentState == EnemyState.Muerto);
            return ActiveEnemies.Count;
        }
    }

    public float maxHealth = 75f;
    public float moveSpeed = 3.8f;
    public float rotationSpeed = 8f;
    public float aggroRange = 0f;
    public float loseAggroRange = 35f;
    public float attackRange = 2f;
    public float meleeDamage = 10f;
    public float attackCooldown = 2.5f;
    public int scoreValue = 100;
    public float lootSpawnHeight = 0.5f;
    public float destroyDelay = 0.3f;

    [SerializeField] private float impactDelay = 0.55f;
    [SerializeField] private float attackAnimationDuration = 2.5f;

    public Animator animator;
    public AudioSource audioSource;
    public AudioClip attackClip;
    public GameObject dropPrefab;
    public GameObject[] lootPrefabs;

    protected NavMeshAgent agent;
    protected Collider[] ownColliders;
    protected Transform playerTransform;
    protected PlayerHealth playerHealth;
    protected IDamageable playerDamageable;
    protected EnemyState currentState = EnemyState.Patrulla;
    protected float currentHealth;
    protected bool isAttacking;
    protected float nextAttackTime;
    protected bool isProvoked;
    protected Vector3 guardPosition;

    private Coroutine attackCoroutine;
    private bool hasSpeedParameter;
    private bool hasAttackParameter;

    public EnemyState CurrentState => currentState;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ownColliders = GetComponentsInChildren<Collider>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
        }

        currentHealth = maxHealth;
        guardPosition = transform.position;
    }

    protected virtual void OnEnable()
    {
        if (!ActiveEnemies.Contains(this))
        {
            ActiveEnemies.Add(this);
        }
    }

    protected virtual void OnDisable()
    {
        ActiveEnemies.Remove(this);
        StopAllCoroutines();
        isAttacking = false;
        attackCoroutine = null;
    }

    protected virtual void Start()
    {
        CacheAnimatorParameters();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerHealth = playerObject.GetComponent<PlayerHealth>();
            playerDamageable = playerObject.GetComponent<IDamageable>();
        }

        if (agent != null && agent.enabled)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = Mathf.Max(0.5f, attackRange * 0.75f);
        }

        currentState = aggroRange <= 0f ? EnemyState.Persecucion : EnemyState.Patrulla;
    }

    private void CacheAnimatorParameters()
    {
        hasSpeedParameter = false;
        hasAttackParameter = false;

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        AnimatorControllerParameter[] parameters = animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == SpeedParamName && parameters[i].type == AnimatorControllerParameterType.Float)
            {
                hasSpeedParameter = true;
            }
            else if (parameters[i].name == AttackParamName && parameters[i].type == AnimatorControllerParameterType.Trigger)
            {
                hasAttackParameter = true;
            }
        }
    }

    protected virtual void Update()
    {
        if (currentState == EnemyState.Muerto)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            StopAgent();
            UpdateAnimatorSpeed(0f);
            return;
        }

        switch (currentState)
        {
            case EnemyState.Patrulla:
                OnPatrolState();
                break;
            case EnemyState.Persecucion:
                OnChaseState();
                break;
            case EnemyState.Ataque:
                OnAttackState();
                break;
            case EnemyState.Muerto:
                break;
        }

        float currentSpeed = !isAttacking && agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
        UpdateAnimatorSpeed(currentSpeed);
    }

    private void UpdateAnimatorSpeed(float speed)
    {
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null && hasSpeedParameter)
        {
            animator.SetFloat(SpeedParamName, speed);
        }
    }

    protected virtual void OnPatrolState()
    {
        if (playerTransform != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (aggroRange <= 0f || distanceToPlayer <= aggroRange)
            {
                if (distanceToPlayer <= attackRange)
                {
                    StopAgent();
                    currentState = EnemyState.Ataque;
                }
                else
                {
                    currentState = EnemyState.Persecucion;
                }
                return;
            }
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            if (Vector3.Distance(transform.position, guardPosition) > 1.2f)
            {
                agent.isStopped = false;
                agent.speed = moveSpeed;
                agent.SetDestination(guardPosition);
            }
            else
            {
                agent.isStopped = true;
            }
        }
    }

    protected virtual void OnChaseState()
    {
        if (isAttacking)
        {
            StopAgent();
            return;
        }

        if (playerTransform == null)
        {
            currentState = EnemyState.Patrulla;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (aggroRange > 0f && !isProvoked && distanceToPlayer > loseAggroRange)
        {
            currentState = EnemyState.Patrulla;
            return;
        }

        if (distanceToPlayer <= attackRange)
        {
            StopAgent();
            currentState = EnemyState.Ataque;
            return;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = moveSpeed;
            agent.SetDestination(playerTransform.position);
        }
    }

    protected virtual void OnAttackState()
    {
        if (playerTransform == null)
        {
            if (!isAttacking)
            {
                currentState = EnemyState.Patrulla;
            }
            return;
        }

        StopAgent();
        RotateTowards(playerTransform.position);

        if (isAttacking)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > attackRange)
        {
            ResumeMovement();
            currentState = EnemyState.Persecucion;
            return;
        }

        if (Time.time >= nextAttackTime && attackCoroutine == null)
        {
            StartAttack();
        }
    }

    protected virtual void StartAttack()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;
        StopAgent();
        attackCoroutine = StartCoroutine(PerformMeleeAttackRoutine());
    }

    protected virtual IEnumerator PerformMeleeAttackRoutine()
    {
        int initialStateHash = 0;
        bool trackAnimatorState = animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null && hasAttackParameter;

        if (trackAnimatorState)
        {
            initialStateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            animator.ResetTrigger(AttackParamName);
            animator.SetTrigger(AttackParamName);
        }

        float waitBeforeImpact = Mathf.Max(0f, impactDelay);
        if (waitBeforeImpact > 0f)
        {
            yield return new WaitForSeconds(waitBeforeImpact);
        }

        if (currentState == EnemyState.Muerto)
        {
            isAttacking = false;
            attackCoroutine = null;
            yield break;
        }

        if (playerTransform != null && (GameManager.Instance == null || GameManager.Instance.IsPlaying))
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (distanceToPlayer <= attackRange)
            {
                ApplyMeleeHit();
            }
        }

        float remainingDuration = GetRemainingAttackAnimationTime(trackAnimatorState, initialStateHash, waitBeforeImpact);
        if (remainingDuration > 0f)
        {
            yield return new WaitForSeconds(remainingDuration);
        }

        if (trackAnimatorState && currentState != EnemyState.Muerto)
        {
            float transitionSafetyWait = 0f;
            while (animator != null && animator.isActiveAndEnabled && animator.IsInTransition(0) && currentState != EnemyState.Muerto && transitionSafetyWait < 0.5f)
            {
                transitionSafetyWait += Time.deltaTime;
                yield return null;
            }
        }

        isAttacking = false;
        attackCoroutine = null;

        if (currentState != EnemyState.Muerto && playerTransform != null)
        {
            float postAttackDistance = Vector3.Distance(transform.position, playerTransform.position);
            if (postAttackDistance > attackRange)
            {
                ResumeMovement();
                currentState = EnemyState.Persecucion;
            }
        }
    }

    protected virtual void ApplyMeleeHit()
    {
        if (audioSource != null && attackClip != null)
        {
            audioSource.PlayOneShot(attackClip);
        }

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(meleeDamage);
        }
        else if (playerDamageable != null)
        {
            playerDamageable.TakeDamage(meleeDamage);
        }
    }

    private float GetRemainingAttackAnimationTime(bool trackAnimatorState, int initialStateHash, float elapsedTime)
    {
        if (trackAnimatorState && animator != null && animator.isActiveAndEnabled && !animator.IsInTransition(0))
        {
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.fullPathHash != initialStateHash && stateInfo.length > 0f)
            {
                if (stateInfo.normalizedTime >= 1f)
                {
                    return 0f;
                }

                float effectiveSpeed = Mathf.Max(0.1f, Mathf.Abs(stateInfo.speed * animator.speed));
                float remainingNormalized = Mathf.Clamp01(1f - stateInfo.normalizedTime);
                return Mathf.Max(0f, (stateInfo.length * remainingNormalized) / effectiveSpeed);
            }
        }

        float fallbackDuration = Mathf.Min(attackAnimationDuration, attackCooldown);
        return Mathf.Max(0f, fallbackDuration - elapsedTime);
    }

    protected void ResumeMovement()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
    }

    protected void StopAgent()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    protected void RotateTowards(Vector3 targetPosition)
    {
        Vector3 lookDirection = targetPosition - transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    public virtual void TakeDamage(float amount)
    {
        if (currentState == EnemyState.Muerto || amount <= 0f)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (currentState == EnemyState.Patrulla && playerTransform != null)
        {
            isProvoked = true;
            currentState = EnemyState.Persecucion;
        }
    }

    protected virtual void Die()
    {
        if (currentState == EnemyState.Muerto)
        {
            return;
        }

        currentState = EnemyState.Muerto;
        ActiveEnemies.Remove(this);
        StopAllCoroutines();
        isAttacking = false;
        attackCoroutine = null;
        StopAgent();
        UpdateAnimatorSpeed(0f);

        if (agent != null)
        {
            agent.enabled = false;
        }

        if (ownColliders != null)
        {
            for (int i = 0; i < ownColliders.Length; i++)
            {
                if (ownColliders[i] != null)
                {
                    ownColliders[i].enabled = false;
                }
            }
        }

        SpawnLoot();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterEnemyKill(scoreValue);
        }

        Destroy(gameObject, destroyDelay);
    }

    private void SpawnLoot()
    {
        if (dropPrefab != null)
        {
            Instantiate(dropPrefab, transform.position + Vector3.up * lootSpawnHeight, Quaternion.identity);
            return;
        }

        if (lootPrefabs == null || lootPrefabs.Length == 0)
        {
            return;
        }

        int randomIndex = Random.Range(0, lootPrefabs.Length);
        if (lootPrefabs[randomIndex] != null)
        {
            Instantiate(lootPrefabs[randomIndex], transform.position + Vector3.up * lootSpawnHeight, Quaternion.identity);
        }
    }
}
