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
    [SerializeField] private AudioClip walkClip = null;
    [SerializeField] private AudioClip deathClip = null;
    [SerializeField] private float walkStepInterval = 0.65f;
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
    private AudioSource walkAudioSource;
    private float walkStepTimer;
    private bool hasSpeedParameter;
    private bool hasAttackParameter;

    public EnemyState CurrentState => currentState;

    protected virtual void Reset()
    {
        EnsureEnemyCollider();
    }

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        EnsureEnemyCollider();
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
                audioSource.spatialBlend = 1f;
            }
        }

        currentHealth = maxHealth;
        guardPosition = transform.position;
    }

    private void EnsureEnemyCollider()
    {
        if (GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        CapsuleCollider enemyCollider = gameObject.AddComponent<CapsuleCollider>();
        enemyCollider.center = new Vector3(0f, 0.9f, 0f);
        enemyCollider.height = 1.8f;
        enemyCollider.radius = 0.45f;
        enemyCollider.direction = 1;
        enemyCollider.isTrigger = false;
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
        StopWalkAudio();
    }

    protected virtual void Start()
    {
        CacheAnimatorParameters();
        EnsureWalkAudioSource();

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

        currentState = (isProvoked || aggroRange <= 0f) ? EnemyState.Persecucion : EnemyState.Patrulla;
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
            StopWalkAudio();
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
        HandleWalkAudio(currentSpeed);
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
            Provoke();
        }
    }

    public void Provoke()
    {
        if (currentState == EnemyState.Muerto)
        {
            return;
        }

        isProvoked = true;
        if (currentState == EnemyState.Patrulla)
        {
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
        StopWalkAudio();

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        PlayDetachedAudio(deathClip, transform.position);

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

    private void EnsureWalkAudioSource()
    {
        if (walkClip == null || walkAudioSource != null)
        {
            return;
        }

        walkAudioSource = gameObject.AddComponent<AudioSource>();
        CopyAudioSourceSettings(audioSource, walkAudioSource);
        walkAudioSource.playOnAwake = false;
        walkAudioSource.loop = false;
    }

    private void HandleWalkAudio(float currentSpeed)
    {
        if (walkClip == null)
        {
            return;
        }

        if (currentSpeed <= 0.15f)
        {
            StopWalkAudio();
            return;
        }

        EnsureWalkAudioSource();
        if (walkAudioSource == null)
        {
            return;
        }

        walkStepTimer -= Time.deltaTime;
        if (walkStepTimer <= 0f && !walkAudioSource.isPlaying)
        {
            walkAudioSource.clip = walkClip;
            walkAudioSource.Play();
            walkStepTimer = Mathf.Max(walkStepInterval, walkClip.length);
        }
    }

    private void StopWalkAudio()
    {
        if (walkAudioSource != null && walkAudioSource.isPlaying)
        {
            walkAudioSource.Stop();
        }

        walkStepTimer = 0f;
    }

    private void PlayDetachedAudio(AudioClip clip, Vector3 position)
    {
        if (clip == null)
        {
            return;
        }

        GameObject tempAudioObject = new GameObject("EnemyDeathAudio");
        tempAudioObject.transform.position = position;

        AudioSource tempSource = tempAudioObject.AddComponent<AudioSource>();
        CopyAudioSourceSettings(audioSource, tempSource);
        tempSource.playOnAwake = false;
        tempSource.loop = false;
        tempSource.clip = clip;
        tempSource.Play();

        Destroy(tempAudioObject, clip.length + 0.1f);
    }

    private void CopyAudioSourceSettings(AudioSource source, AudioSource target)
    {
        if (target == null)
        {
            return;
        }

        if (source == null)
        {
            target.spatialBlend = 1f;
            return;
        }

        target.outputAudioMixerGroup = source.outputAudioMixerGroup;
        target.volume = source.volume;
        target.pitch = source.pitch;
        target.spatialBlend = source.spatialBlend;
        if (source.rolloffMode != AudioRolloffMode.Custom)
        {
            target.rolloffMode = source.rolloffMode;
        }
        target.minDistance = source.minDistance;
        target.maxDistance = source.maxDistance;
        target.dopplerLevel = source.dopplerLevel;
        target.spread = source.spread;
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
