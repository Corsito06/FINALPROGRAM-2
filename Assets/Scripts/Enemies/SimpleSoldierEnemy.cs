public class SimpleSoldierEnemy : EnemyBase
{
    private void Reset()
    {
        maxHealth = 60f;
        moveSpeed = 3.8f;
        aggroRange = 0f;
        attackRange = 2f;
        meleeDamage = 10f;
        attackCooldown = 2.5f;
        scoreValue = 100;
    }
}
