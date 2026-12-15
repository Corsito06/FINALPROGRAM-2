using System.Collections;
using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    public string weaponName = "Arma";
    public bool isAutomatic = true;
    public float damage = 25f;
    public float fireCooldown = 0.12f;
    public float bulletSpeed = 75f;
    public int magazineSize = 15;
    public float reloadTime = 1.5f;
    public bool infiniteMagazines = true;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public LayerMask aimLayerMask = ~0;

    protected int currentAmmoInMag;
    protected bool canFire = true;
    protected bool isReloading;
    protected WeaponManager weaponManager;
    protected Collider ownerCollider;

    private bool isInitialized;

    public string WeaponName => weaponName;
    public int CurrentAmmoInMag => currentAmmoInMag;
    public int MagazineSize => magazineSize;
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

    protected virtual void Start()
    {
        UpdateWeaponUI();
    }

    public void InitializeWeapon()
    {
        if (isInitialized)
        {
            return;
        }

        if (magazineSize <= 0)
        {
            magazineSize = 15;
        }

        if (reloadTime <= 0f)
        {
            reloadTime = 1.5f;
        }

        currentAmmoInMag = magazineSize;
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

    protected virtual void OnDisable()
    {
        StopAllCoroutines();
        canFire = true;
        isReloading = false;
        OnReloadFinished();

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
            TryReload();
            return;
        }

        currentAmmoInMag--;
        SpawnBullet();
        OnShotFired();
        UpdateWeaponUI();

        if (currentAmmoInMag <= 0)
        {
            TryReload();
        }
        else
        {
            StartCoroutine(FireCooldownCoroutine());
        }
    }

    protected virtual void OnShotFired()
    {
    }

    protected virtual void OnReloadStarted()
    {
    }

    protected virtual void OnReloadFinished()
    {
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
        if (isReloading || !infiniteMagazines || currentAmmoInMag >= magazineSize)
        {
            return;
        }

        StartCoroutine(ReloadCoroutine());
    }

    protected void UpdateWeaponUI()
    {
        if (UIManager.Instance != null && gameObject.activeInHierarchy)
        {
            UIManager.Instance.UpdateActiveWeapon(weaponName);
            UIManager.Instance.UpdateAmmo(currentAmmoInMag, magazineSize, infiniteMagazines);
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
        OnReloadStarted();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(true, reloadTime);
        }

        yield return new WaitForSeconds(reloadTime);

        currentAmmoInMag = magazineSize;
        isReloading = false;
        canFire = true;
        OnReloadFinished();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetReloading(false, reloadTime);
        }

        UpdateWeaponUI();
    }
}
