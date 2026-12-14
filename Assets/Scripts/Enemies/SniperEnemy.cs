using UnityEngine;

public class SniperEnemy : EnemyBase
{
    [SerializeField] private float lookoutScanAngle = 45f;
    [SerializeField] private float lookoutScanSpeed = 1.2f;

    private Quaternion initialRotation;

    protected override void Awake()
    {
        base.Awake();
        initialRotation = transform.rotation;

        if (agent != null && patrolSpeed <= 0f && chaseSpeed <= 0f)
        {
            agent.speed = 0f;
            agent.updatePosition = false;
            agent.updateRotation = false;
        }
    }

    private void Reset()
    {
        maxHealth = 80f;
        patrolSpeed = 0f;
        chaseSpeed = 0f;
        detectionRange = 60f;
        attackRange = 55f;
        visionAngle = 160f;
        loseSightDuration = 5f;
        bulletDamage = 45f;
        bulletSpeed = 95f;
        attackCooldown = 2.5f;
        scoreValue = 150;
    }

    protected override void OnPatrolState()
    {
        if (CanSeePlayer(false))
        {
            lastKnownPlayerPosition = playerTransform.position;
            loseSightTimer = loseSightDuration;
            currentState = EnemyState.Ataque;
            return;
        }

        StopAgent();

        float angleOffset = Mathf.Sin(Time.time * lookoutScanSpeed) * lookoutScanAngle;
        Quaternion targetScanRotation = initialRotation * Quaternion.Euler(0f, angleOffset, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetScanRotation, rotationSpeed * Time.deltaTime);
    }

    protected override void OnChaseState()
    {
        if (playerTransform == null)
        {
            currentState = EnemyState.Patrulla;
            return;
        }

        if (CanSeePlayer(true))
        {
            lastKnownPlayerPosition = playerTransform.position;
            loseSightTimer = loseSightDuration;

            if (Vector3.Distance(transform.position, playerTransform.position) <= attackRange)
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

        if (chaseSpeed > 0f && agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = chaseSpeed;
            agent.SetDestination(lastKnownPlayerPosition);
        }
        else
        {
            StopAgent();
            RotateTowards(lastKnownPlayerPosition);
        }
    }
}
