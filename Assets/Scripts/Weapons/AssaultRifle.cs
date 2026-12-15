public class AssaultRifle : Weapon
{
    private void Reset()
    {
        weaponName = "Fusil de Asalto";
        isAutomatic = true;
        damage = 25f;
        fireCooldown = 0.12f;
        bulletSpeed = 75f;
        magazineSize = 15;
        reloadTime = 1.5f;
        infiniteMagazines = true;
    }
}
