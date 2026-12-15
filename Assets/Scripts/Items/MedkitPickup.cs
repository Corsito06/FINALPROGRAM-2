using UnityEngine;

public class MedkitPickup : CollectibleItem
{
    [SerializeField] private float healAmount = 8f;
    [SerializeField] private bool collectWhenFullHealth = true;

    private void Reset()
    {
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
