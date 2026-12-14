using System.Collections;
using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    [SerializeField] protected string weaponName = "Arma";
    [SerializeField] protected bool isAutomatic = true;
    [SerializeField] protected float damage = 25f;
    [SerializeField] protected float fireCooldown = 0.15f;
    [SerializeField] protected float bulletSpeed = 75f;
    [SerializeField] protected int magazineSize = 30;
    [SerializeField] protected int startingReserveAmmo = 120;
    [SerializeField] protected float reloadTime = 1.8f;
    [SerializeField] protected GameObject bulletPrefab;
    [SerializeField] protected Transform firePoint;
    [SerializeField] protected LayerMask aimLayerMask = ~0;

    protected int currentAmmoInMag;
    protected int reserveAmmo;
    protected bool canFire = true;
    protected bool isReloading;
    protected WeaponManager weaponManager;
    protected Collider ownerCollider;

    private bool isInitialized;

    public string WeaponName => weaponName;
    public int CurrentAmmoInMag => currentAmmoInMag;
    public int ReserveAmmo => reserveAmmo;
    public bool IsReloading => isReloading;

    protected virtual void Awake()
    {
        weaponManager = GetComponentInParent<WeaponManager>();
        ownerCollider = GetComponentInParent<CharacterController>();
        if (ownerCollider == null)
        {
            ownerCollider = GetComponentInParent<Collider>();
        }

        InitializeWeapon();
    }

    public void InitializeWeapon()
    {
        if (isInitialized)
        {
            return;
        }

        currentAmmoInMag = magazineSize;
        reserveAmmo = startingReserveAmmo;
        isInitialized = true;
    }

    protected virtual void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        HandleAim();

        if (Input.GetKeyDown(KeyCode.R))
        {
            TryReload();
        }

        bool fireInput = isAutomatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (fireInput)
        {
            TryFire();
        }
    }

    protected virtual void HandleAim()
    {
    }

    public virtual void ResetAim()
    {
    }

    public virtual void OnSelect()
    {
        canFire = true;
        isReloading = false;
        ResetAim();
        UpdateWeaponUI();
    }

    public virtual void OnDeselect()
    {
        StopAllCoroutines();
        canFire = true;
        isReloading = false;
        ResetAim();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(false);
        }
    }

    protected virtual void OnDisable()
    {
        StopAllCoroutines();
        canFire = true;
        isReloading = false;
        ResetAim();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(false);
        }
    }

    protected void TryFire()
    {
        if (isReloading || !canFire)
        {
            return;
        }

        if (currentAmmoInMag <= 0)
        {
            if (reserveAmmo > 0)
            {
                TryReload();
            }
            return;
        }

        currentAmmoInMag--;
        SpawnBullet();
        UpdateWeaponUI();
        StartCoroutine(FireCooldownCoroutine());
    }

    protected virtual void SpawnBullet()
    {
        if (bulletPrefab == null)
        {
            return;
        }

        Camera mainCam = Camera.main;
        Vector3 spawnPosition;
        Vector3 shootDirection;

        if (mainCam != null)
        {
            Vector3 targetPoint = mainCam.transform.position + mainCam.transform.forward * 100f;
            RaycastHit[] hits = Physics.RaycastAll(mainCam.transform.position, mainCam.transform.forward, 150f, aimLayerMask, QueryTriggerInteraction.Ignore);
            float closestDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.CompareTag("Player"))
                {
                    continue;
                }

                if (hits[i].distance < closestDistance)
                {
                    closestDistance = hits[i].distance;
                    targetPoint = hits[i].point;
                }
            }

            spawnPosition = firePoint != null ? firePoint.position : mainCam.transform.position + mainCam.transform.forward * 0.8f;

            if (closestDistance < 1.2f)
            {
                shootDirection = mainCam.transform.forward;
            }
            else
            {
                shootDirection = (targetPoint - spawnPosition).normalized;
            }
        }
        else
        {
            spawnPosition = firePoint != null ? firePoint.position : transform.position + transform.forward * 0.8f;
            shootDirection = firePoint != null ? firePoint.forward : transform.forward;
        }

        GameObject bulletObject = Instantiate(bulletPrefab, spawnPosition, Quaternion.LookRotation(shootDirection));
        Bullet bullet = bulletObject.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.Initialize(damage, bulletSpeed, shootDirection, "Player", ownerCollider);
        }
    }

    public void TryReload()
    {
        if (isReloading || currentAmmoInMag >= magazineSize || reserveAmmo <= 0)
        {
            return;
        }

        StartCoroutine(ReloadCoroutine());
    }

    public void AddReserveAmmo(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        reserveAmmo += amount;
        UpdateWeaponUI();
    }

    protected void UpdateWeaponUI()
    {
        if (UIManager.Instance != null && gameObject.activeInHierarchy)
        {
            UIManager.Instance.UpdateActiveWeapon(weaponName);
            UIManager.Instance.UpdateAmmo(currentAmmoInMag, reserveAmmo);
        }
    }

    private IEnumerator FireCooldownCoroutine()
    {
        canFire = false;
        float multiplier = weaponManager != null ? weaponManager.FireRateMultiplier : 1f;
        float adjustedCooldown = fireCooldown / Mathf.Max(0.1f, multiplier);
        yield return new WaitForSeconds(adjustedCooldown);
        canFire = true;
    }

    private IEnumerator ReloadCoroutine()
    {
        isReloading = true;
        ResetAim();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(true);
        }

        yield return new WaitForSeconds(reloadTime);

        int needed = magazineSize - currentAmmoInMag;
        int amountToLoad = Mathf.Min(needed, reserveAmmo);
        currentAmmoInMag += amountToLoad;
        reserveAmmo -= amountToLoad;

        isReloading = false;
        canFire = true;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(false);
        }

        UpdateWeaponUI();
    }
}
