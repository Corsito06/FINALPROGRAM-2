public class HeavyGuardEnemy : EnemyBase
{
    private void Reset()
    {
        maxHealth = 300f;
        moveSpeed = 3f;
        aggroRange = 22f;
        loseAggroRange = 35f;
        attackRange = 2.6f;
        meleeDamage = 25f;
        attackCooldown = 1.4f;
        scoreValue = 300;
    }
}
