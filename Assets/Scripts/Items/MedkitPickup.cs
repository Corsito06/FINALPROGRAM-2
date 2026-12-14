using UnityEngine;

public class MedkitPickup : CollectibleItem
{
    [SerializeField] private float healAmount = 30f;
    [SerializeField] private bool collectWhenFullHealth = true;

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
