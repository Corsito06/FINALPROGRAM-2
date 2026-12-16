public class HeavyGuardEnemy : EnemyBase
{
    protected override void Reset()
    {
        base.Reset();
        maxHealth = 300f;
        moveSpeed = 3f;
        aggroRange = 22f;
        loseAggroRange = 35f;
        attackRange = 2.6f;
        meleeDamage = 25f;
        attackCooldown = 2.5f;
        scoreValue = 300;
    }
}
