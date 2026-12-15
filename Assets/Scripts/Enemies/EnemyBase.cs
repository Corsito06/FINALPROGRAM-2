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
    private static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>();

    public static int ActiveEnemyCount
    {
        get
        {
            ActiveEnemies.RemoveAll(e => e == null || e.CurrentState == EnemyState.Muerto);
            return ActiveEnemies.Count;
        }
    }

    [SerializeField] protected float maxHealth = 75f;
    [SerializeField] protected float moveSpeed = 3.8f;
    [SerializeField] protected float rotationSpeed = 8f;
    [SerializeField] protected float aggroRange = 0f;
    [SerializeField] protected float loseAggroRange = 35f;
    [SerializeField] protected float attackRange = 2f;
    [SerializeField] protected float meleeDamage = 10f;
    [SerializeField] protected float attackCooldown = 1.2f;
    [SerializeField] protected int scoreValue = 100;
    [SerializeField] protected float lootSpawnHeight = 0.5f;
    [SerializeField] protected float destroyDelay = 0.3f;
    [SerializeField] protected GameObject[] lootPrefabs;

    protected NavMeshAgent agent;
    protected Collider[] ownColliders;
    protected Transform playerTransform;
    protected IDamageable playerDamageable;
    protected EnemyState currentState = EnemyState.Patrulla;
    protected float currentHealth;
    protected bool canAttack = true;
    protected bool isProvoked;
    protected Vector3 guardPosition;

    public EnemyState CurrentState => currentState;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ownColliders = GetComponentsInChildren<Collider>();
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
    }

    protected virtual void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerDamageable = playerObject.GetComponent<IDamageable>();
        }

        if (agent != null && agent.enabled)
        {
            agent.speed = moveSpeed;
            agent.stoppingDistance = Mathf.Max(0.5f, attackRange * 0.75f);
        }

        currentState = aggroRange <= 0f ? EnemyState.Persecucion : EnemyState.Patrulla;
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
    }

    protected virtual void OnPatrolState()
    {
        if (playerTransform != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            if (aggroRange <= 0f || distanceToPlayer <= aggroRange)
            {
                currentState = distanceToPlayer <= attackRange ? EnemyState.Ataque : EnemyState.Persecucion;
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
            currentState = EnemyState.Patrulla;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > attackRange)
        {
            currentState = EnemyState.Persecucion;
            return;
        }

        StopAgent();
        RotateTowards(playerTransform.position);

        if (canAttack)
        {
            PerformMeleeAttack();
        }
    }

    protected virtual void PerformMeleeAttack()
    {
        if (playerDamageable != null)
        {
            playerDamageable.TakeDamage(meleeDamage);
        }

        StartCoroutine(AttackCooldownCoroutine());
    }

    protected virtual IEnumerator AttackCooldownCoroutine()
    {
        canAttack = false;
        yield return new WaitForSeconds(attackCooldown);
        canAttack = true;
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
        StopAgent();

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

        SpawnRandomLoot();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterEnemyKill(scoreValue);
        }

        Destroy(gameObject, destroyDelay);
    }

    private void SpawnRandomLoot()
    {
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
