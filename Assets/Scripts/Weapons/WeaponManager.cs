using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [SerializeField] private Weapon[] weapons;

    private int currentWeaponIndex;
    private float fireRateMultiplier = 1f;

    public float FireRateMultiplier => fireRateMultiplier;

    public Weapon ActiveWeapon
    {
        get
        {
            if (weapons == null || weapons.Length == 0)
            {
                return null;
            }

            return weapons[currentWeaponIndex];
        }
    }

    private void Start()
    {
        if (weapons == null || weapons.Length == 0)
        {
            return;
        }

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].InitializeWeapon();
                weapons[i].gameObject.SetActive(false);
            }
        }

        SelectWeapon(0);
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (weapons == null || weapons.Length == 0)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            SelectWeapon(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) && weapons.Length > 1)
        {
            SelectWeapon(1);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f)
        {
            int nextIndex = (currentWeaponIndex + 1) % weapons.Length;
            SelectWeapon(nextIndex);
        }
        else if (scroll < 0f)
        {
            int prevIndex = (currentWeaponIndex - 1 + weapons.Length) % weapons.Length;
            SelectWeapon(prevIndex);
        }
    }

    public void SelectWeapon(int index)
    {
        if (weapons == null || weapons.Length == 0 || index < 0 || index >= weapons.Length)
        {
            return;
        }

        if (weapons[index] == null)
        {
            return;
        }

        if (weapons[currentWeaponIndex] != null && weapons[currentWeaponIndex].gameObject.activeSelf && index == currentWeaponIndex)
        {
            return;
        }

        if (weapons[currentWeaponIndex] != null && weapons[currentWeaponIndex].gameObject.activeSelf)
        {
            weapons[currentWeaponIndex].OnDeselect();
            weapons[currentWeaponIndex].gameObject.SetActive(false);
        }

        currentWeaponIndex = index;
        weapons[currentWeaponIndex].gameObject.SetActive(true);
        weapons[currentWeaponIndex].OnSelect();
    }

    public void AddAmmoToActiveWeapon(int amount)
    {
        if (ActiveWeapon != null)
        {
            ActiveWeapon.AddReserveAmmo(amount);
        }
    }

    public void AddAmmoToAllWeapons(int amount)
    {
        if (weapons == null)
        {
            return;
        }

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].AddReserveAmmo(amount);
            }
        }
    }

    public void SetFireRateMultiplier(float multiplier)
    {
        fireRateMultiplier = Mathf.Max(0.1f, multiplier);
    }
}
