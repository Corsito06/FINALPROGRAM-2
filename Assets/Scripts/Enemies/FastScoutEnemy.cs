public class FastScoutEnemy : EnemyBase
{
    protected override void Reset()
    {
        base.Reset();
        maxHealth = 35f;
        moveSpeed = 6.5f;
        rotationSpeed = 10f;
        aggroRange = 18f;
        loseAggroRange = 35f;
        attackRange = 1.9f;
        meleeDamage = 6f;
        attackCooldown = 1.3f;
        scoreValue = 150;
    }
}
