using UnityEngine;

public class AdrenalineAmmoPickup : CollectibleItem
{
    [SerializeField] private float boostDuration = 5f;
    [SerializeField] private float speedMultiplier = 1.4f;
    [SerializeField] private float fireRateMultiplier = 1.5f;

    protected override bool ApplyEffect(GameObject player)
    {
        PlayerController playerController = player.GetComponentInParent<PlayerController>();
        if (playerController != null)
        {
            playerController.ActivateAdrenaline(boostDuration, speedMultiplier, fireRateMultiplier);
        }

        return true;
    }
}
