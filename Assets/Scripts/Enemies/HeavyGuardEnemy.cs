public class HeavyGuardEnemy : EnemyBase
{
    private void Reset()
    {
        maxHealth = 250f;
        patrolSpeed = 1.8f;
        chaseSpeed = 2.6f;
        detectionRange = 18f;
        attackRange = 10f;
        visionAngle = 180f;
        loseSightDuration = 4.5f;
        bulletDamage = 30f;
        bulletSpeed = 50f;
        attackCooldown = 1.1f;
        scoreValue = 200;
    }
}
