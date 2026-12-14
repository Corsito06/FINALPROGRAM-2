using System.Collections;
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
    [SerializeField] protected float maxHealth = 100f;
    [SerializeField] protected float patrolSpeed = 3.5f;
    [SerializeField] protected float chaseSpeed = 5.5f;
    [SerializeField] protected float rotationSpeed = 8f;
    [SerializeField] protected float detectionRange = 25f;
    [SerializeField] protected float attackRange = 16f;
    [SerializeField] protected float visionAngle = 140f;
    [SerializeField] protected float loseSightDuration = 4f;
    [SerializeField] protected float waypointTolerance = 1.2f;
    [SerializeField] protected float bulletDamage = 15f;
    [SerializeField] protected float bulletSpeed = 55f;
    [SerializeField] protected float attackCooldown = 1.2f;
    [SerializeField] protected int scoreValue = 100;
    [SerializeField] protected float lootSpawnHeight = 0.5f;
    [SerializeField] protected float destroyDelay = 0.5f;

    [SerializeField] protected Transform eyePoint;
    [SerializeField] protected Transform firePoint;
    [SerializeField] protected GameObject bulletPrefab;
    [SerializeField] protected LayerMask visionMask = ~0;
    [SerializeField] protected Transform[] waypoints;
    [SerializeField] protected GameObject[] lootPrefabs;

    protected NavMeshAgent agent;
    protected Collider enemyCollider;
    protected Collider[] ownColliders;
    protected Transform playerTransform;
    protected Collider playerCollider;
    protected EnemyState currentState = EnemyState.Patrulla;
    protected float currentHealth;
    protected int currentWaypointIndex;
    protected float loseSightTimer;
    protected bool canShoot = true;
    protected Vector3 guardPosition;
    protected Vector3 lastKnownPlayerPosition;

    public EnemyState CurrentState => currentState;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyCollider = GetComponent<Collider>();
        ownColliders = GetComponentsInChildren<Collider>();
        currentHealth = maxHealth;
        guardPosition = transform.position;
    }

    protected virtual void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerCollider = playerObject.GetComponent<Collider>();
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
        if (CanSeePlayer(false))
        {
            lastKnownPlayerPosition = playerTransform.position;
            loseSightTimer = loseSightDuration;

            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            currentState = distanceToPlayer <= attackRange ? EnemyState.Ataque : EnemyState.Persecucion;
            return;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        agent.isStopped = false;
        agent.speed = patrolSpeed;

        if (waypoints != null && waypoints.Length > 0)
        {
            Transform targetWaypoint = waypoints[currentWaypointIndex];
            if (targetWaypoint != null)
            {
                agent.SetDestination(targetWaypoint.position);
                if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
                {
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                }
            }
            else
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            }
        }
        else
        {
            if (Vector3.Distance(transform.position, guardPosition) > waypointTolerance)
            {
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

        bool seesPlayer = CanSeePlayer(true);
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (seesPlayer)
        {
            lastKnownPlayerPosition = playerTransform.position;
            loseSightTimer = loseSightDuration;

            if (distanceToPlayer <= attackRange)
            {
                currentState = EnemyState.Ataque;
                return;
            }
        }
        else
        {
            loseSightTimer -= Time.deltaTime;
            if (loseSightTimer <= 0f)
            {
                currentState = EnemyState.Patrulla;
                return;
            }
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = chaseSpeed;
            agent.SetDestination(lastKnownPlayerPosition);
        }
    }

    protected virtual void OnAttackState()
    {
        if (playerTransform == null)
        {
            currentState = EnemyState.Patrulla;
            return;
        }

        bool seesPlayer = CanSeePlayer(true);
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (!seesPlayer || distanceToPlayer > attackRange)
        {
            loseSightTimer = loseSightDuration;
            currentState = EnemyState.Persecucion;
            return;
        }

        lastKnownPlayerPosition = playerTransform.position;
        StopAgent();
        RotateTowards(playerTransform.position);

        if (canShoot)
        {
            PerformAttack();
        }
    }

    protected virtual void PerformAttack()
    {
        SpawnEnemyBullet();
        StartCoroutine(AttackCooldownCoroutine());
    }

    protected virtual IEnumerator AttackCooldownCoroutine()
    {
        canShoot = false;
        yield return new WaitForSeconds(attackCooldown);
        canShoot = true;
    }

    protected void SpawnEnemyBullet()
    {
        if (bulletPrefab == null || playerTransform == null)
        {
            return;
        }

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1f + Vector3.up * 1.4f;

        Vector3 targetPoint = GetPlayerTargetPoint();
        Vector3 shootDirection = (targetPoint - spawnPos).normalized;

        GameObject bulletObject = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(shootDirection));
        Bullet bullet = bulletObject.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.Initialize(bulletDamage, bulletSpeed, shootDirection, "Enemy", enemyCollider);
        }

        Collider spawnedBulletCollider = bulletObject.GetComponent<Collider>();
        if (spawnedBulletCollider != null && ownColliders != null)
        {
            for (int i = 0; i < ownColliders.Length; i++)
            {
                if (ownColliders[i] != null)
                {
                    Physics.IgnoreCollision(spawnedBulletCollider, ownColliders[i]);
                }
            }
        }
    }

    protected Vector3 GetPlayerTargetPoint()
    {
        if (playerCollider != null)
        {
            return playerCollider.bounds.center;
        }

        return playerTransform.position + Vector3.up * 1.0f;
    }

    protected bool CanSeePlayer(bool ignoreVisionAngle)
    {
        if (playerTransform == null)
        {
            return false;
        }

        Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.5f;
        Vector3 target = GetPlayerTargetPoint();
        Vector3 direction = target - origin;
        float distance = direction.magnitude;

        if (distance > detectionRange)
        {
            return false;
        }

        if (!ignoreVisionAngle && visionAngle < 360f)
        {
            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
            if (flatDirection.sqrMagnitude > 0.001f)
            {
                float angle = Vector3.Angle(transform.forward, flatDirection.normalized);
                if (angle > visionAngle * 0.5f)
                {
                    return false;
                }
            }
        }

        if (Physics.Raycast(origin, direction.normalized, out RaycastHit hit, detectionRange, visionMask, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.CompareTag("Player");
        }

        return false;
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
            lastKnownPlayerPosition = playerTransform.position;
            loseSightTimer = loseSightDuration;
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
