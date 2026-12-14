using System.Collections;
using UnityEngine;

public class PatrolSoldierEnemy : EnemyBase
{
    [SerializeField] private int burstCount = 3;
    [SerializeField] private float timeBetweenBurstShots = 0.15f;

    private void Reset()
    {
        maxHealth = 100f;
        patrolSpeed = 3.5f;
        chaseSpeed = 5.5f;
        detectionRange = 25f;
        attackRange = 18f;
        visionAngle = 140f;
        loseSightDuration = 4f;
        bulletDamage = 12f;
        bulletSpeed = 65f;
        attackCooldown = 1.6f;
        scoreValue = 100;
    }

    protected override void PerformAttack()
    {
        StartCoroutine(BurstFireCoroutine());
    }

    private IEnumerator BurstFireCoroutine()
    {
        canShoot = false;

        for (int i = 0; i < burstCount; i++)
        {
            if (currentState != EnemyState.Ataque || currentHealth <= 0f)
            {
                break;
            }

            if (playerTransform != null)
            {
                RotateTowards(playerTransform.position);
            }

            SpawnEnemyBullet();

            if (i < burstCount - 1)
            {
                yield return new WaitForSeconds(timeBetweenBurstShots);
            }
        }

        yield return new WaitForSeconds(attackCooldown);
        canShoot = true;
    }
}
