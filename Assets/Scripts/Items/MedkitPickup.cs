using UnityEngine;

public class MedkitPickup : CollectibleItem
{
    public float healAmount = 8f;
    public bool collectWhenFullHealth = true;

    protected override void Reset()
    {
        base.Reset();
        healAmount = 8f;
        collectWhenFullHealth = true;
    }

    protected override bool ApplyEffect(GameObject player)
    {
        PlayerHealth playerHealth = player.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
        {
            return false;
        }

        if (!collectWhenFullHealth && playerHealth.IsFullHealth)
        {
            return false;
        }

        playerHealth.Heal(healAmount);
        return true;
    }
}
