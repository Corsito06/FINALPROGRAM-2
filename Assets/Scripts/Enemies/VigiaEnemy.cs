using System.Collections;
using UnityEngine;

public enum VigiaState
{
    Vigilando,
    Atacando
}

public class VigiaEnemy : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 80f;
    [SerializeField] private float detectionRange = 50f;
    [SerializeField] private float visionAngle = 120f;
    [SerializeField] private float scanRotationSpeed = 30f;
    [SerializeField] private float aimRotationSpeed = 8f;
    [SerializeField] private float maxFireAngle = 25f;
    [SerializeField] private float loseSightDuration = 1.5f;
    [SerializeField] private float fireInterval = 2f;
    [SerializeField] private float bulletDamage = 35f;
    [SerializeField] private float bulletSpeed = 80f;
    [SerializeField] private int scoreValue = 150;
    [SerializeField] private float lootSpawnHeight = 0.5f;
    [SerializeField] private float destroyDelay = 0.5f;

    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private LayerMask visionMask = ~0;
    [SerializeField] private Transform lootSpawnPoint;
    [SerializeField] private GameObject[] lootPrefabs;

    private VigiaState currentState = VigiaState.Vigilando;
    private Transform playerTransform;
    private Collider playerCollider;
    private Collider[] ownColliders;
    private Collider primaryCollider;
    private float currentHealth;
    private float loseSightTimer;
    private bool canShoot = true;
    private bool isDead;
    private Vector3 lastKnownPlayerPosition;

    public VigiaState CurrentState => currentState;

    private void Awake()
    {
        ownColliders = GetComponentsInChildren<Collider>();
        primaryCollider = GetComponent<Collider>();
        if (primaryCollider == null && ownColliders.Length > 0)
        {
            primaryCollider = ownColliders[0];
        }

        currentHealth = maxHealth;
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerCollider = playerObject.GetComponent<Collider>();
        }
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        switch (currentState)
        {
            case VigiaState.Vigilando:
                OnVigilandoState();
                break;
            case VigiaState.Atacando:
                OnAtacandoState();
                break;
        }
    }

    private void OnVigilandoState()
    {
        if (CanSeePlayer(false))
        {
            lastKnownPlayerPosition = GetPlayerTargetPoint();
            loseSightTimer = loseSightDuration;
            currentState = VigiaState.Atacando;
            return;
        }

        transform.Rotate(0f, scanRotationSpeed * Time.deltaTime, 0f);
    }

    private void OnAtacandoState()
    {
        if (playerTransform == null)
        {
            currentState = VigiaState.Vigilando;
            return;
        }

        bool seesPlayer = CanSeePlayer(true);

        if (seesPlayer)
        {
            lastKnownPlayerPosition = GetPlayerTargetPoint();
            loseSightTimer = loseSightDuration;
            RotateTowards(lastKnownPlayerPosition);

            if (canShoot && IsFacingTarget(lastKnownPlayerPosition))
            {
                SpawnBullet();
                StartCoroutine(FireCooldownCoroutine());
            }
        }
        else
        {
            RotateTowards(lastKnownPlayerPosition);
            loseSightTimer -= Time.deltaTime;
            if (loseSightTimer <= 0f)
            {
                currentState = VigiaState.Vigilando;
            }
        }
    }

    private bool CanSeePlayer(bool ignoreVisionAngle)
    {
        if (playerTransform == null)
        {
            return false;
        }

        Vector3 origin = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;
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

    private Vector3 GetPlayerTargetPoint()
    {
        if (playerCollider != null)
        {
            return playerCollider.bounds.center;
        }

        return playerTransform.position + Vector3.up * 1f;
    }

    private void RotateTowards(Vector3 targetPosition)
    {
        Vector3 lookDirection = targetPosition - transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, aimRotationSpeed * Time.deltaTime);
        }
    }

    private bool IsFacingTarget(Vector3 targetPosition)
    {
        Vector3 flatDirection = targetPosition - transform.position;
        flatDirection.y = 0f;

        if (flatDirection.sqrMagnitude <= 0.001f)
        {
            return true;
        }

        return Vector3.Angle(transform.forward, flatDirection.normalized) <= maxFireAngle;
    }

    private void SpawnBullet()
    {
        if (bulletPrefab == null || playerTransform == null)
        {
            return;
        }

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1f + Vector3.up * 1.5f;

        Vector3 targetPoint = GetPlayerTargetPoint();
        Vector3 shootDirection = (targetPoint - spawnPos).normalized;

        GameObject bulletObject = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(shootDirection));
        Bullet bullet = bulletObject.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.Initialize(bulletDamage, bulletSpeed, shootDirection, "Enemy", primaryCollider);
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

    private IEnumerator FireCooldownCoroutine()
    {
        canShoot = false;
        yield return new WaitForSeconds(fireInterval);
        canShoot = true;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        if (currentState == VigiaState.Vigilando && playerTransform != null)
        {
            lastKnownPlayerPosition = GetPlayerTargetPoint();
            loseSightTimer = loseSightDuration;
            currentState = VigiaState.Atacando;
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        StopAllCoroutines();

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
            Vector3 spawnPos = lootSpawnPoint != null
                ? lootSpawnPoint.position
                : transform.position + Vector3.up * lootSpawnHeight;

            Instantiate(lootPrefabs[randomIndex], spawnPos, Quaternion.identity);
        }
    }
}
