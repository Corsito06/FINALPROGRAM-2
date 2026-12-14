public class AssaultRifle : Weapon
{
    private void Reset()
    {
        weaponName = "Fusil de Asalto";
        isAutomatic = true;
        damage = 25f;
        fireCooldown = 0.12f;
        bulletSpeed = 75f;
        magazineSize = 30;
        startingReserveAmmo = 120;
        reloadTime = 1.6f;
    }
}
