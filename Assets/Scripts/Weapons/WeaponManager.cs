using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    [SerializeField] private AssaultRifle assaultRifle;

    private float fireRateMultiplier = 1f;

    public float FireRateMultiplier => fireRateMultiplier;
    public AssaultRifle ActiveWeapon => assaultRifle;

    private void Awake()
    {
        if (assaultRifle == null)
        {
            assaultRifle = GetComponentInChildren<AssaultRifle>();
        }
    }

    private void Start()
    {
        if (assaultRifle != null)
        {
            assaultRifle.InitializeWeapon();
            assaultRifle.gameObject.SetActive(true);
        }
    }

    public void SetFireRateMultiplier(float multiplier)
    {
        fireRateMultiplier = Mathf.Max(0.1f, multiplier);
    }
}
