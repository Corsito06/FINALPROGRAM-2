using UnityEngine;

public class AdrenalineAmmoPickup : CollectibleItem
{
    [SerializeField] private int ammoAmount = 30;
    [SerializeField] private bool refillAllWeapons = false;
    [SerializeField] private float boostDuration = 5f;
    [SerializeField] private float speedMultiplier = 1.4f;
    [SerializeField] private float fireRateMultiplier = 1.5f;

    protected override bool ApplyEffect(GameObject player)
    {
        WeaponManager weaponManager = player.GetComponentInChildren<WeaponManager>();
        if (weaponManager != null)
        {
            if (refillAllWeapons)
            {
                weaponManager.AddAmmoToAllWeapons(ammoAmount);
            }
            else
            {
                weaponManager.AddAmmoToActiveWeapon(ammoAmount);
            }
        }

        PlayerController playerController = player.GetComponentInParent<PlayerController>();
        if (playerController != null)
        {
            playerController.ActivateAdrenaline(boostDuration, speedMultiplier, fireRateMultiplier);
        }

        return true;
    }
}
