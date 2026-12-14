using UnityEngine;

public class SniperRifle : Weapon
{
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float scopedFOV = 20f;
    [SerializeField] private float zoomSpeed = 10f;
    [SerializeField] private float scopedSensitivityMultiplier = 0.4f;
    [SerializeField] private GameObject scopeOverlay;
    [SerializeField] private GameObject weaponVisual;

    private PlayerController playerController;

    protected override void Awake()
    {
        base.Awake();
        playerController = GetComponentInParent<PlayerController>();
    }

    private void Reset()
    {
        weaponName = "Francotirador";
        isAutomatic = false;
        damage = 100f;
        fireCooldown = 1.4f;
        bulletSpeed = 130f;
        magazineSize = 5;
        startingReserveAmmo = 20;
        reloadTime = 2.4f;
    }

    protected override void HandleAim()
    {
        bool isAiming = Input.GetMouseButton(1) && !isReloading;

        if (scopeOverlay != null)
        {
            scopeOverlay.SetActive(isAiming);
        }

        if (weaponVisual != null)
        {
            weaponVisual.SetActive(!isAiming);
        }

        if (Camera.main != null)
        {
            float targetFOV = isAiming ? scopedFOV : normalFOV;
            Camera.main.fieldOfView = Mathf.Lerp(Camera.main.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
        }

        if (playerController != null)
        {
            playerController.SetSensitivityMultiplier(isAiming ? scopedSensitivityMultiplier : 1f);
        }
    }

    public override void ResetAim()
    {
        if (scopeOverlay != null)
        {
            scopeOverlay.SetActive(false);
        }

        if (weaponVisual != null)
        {
            weaponVisual.SetActive(true);
        }

        if (Camera.main != null)
        {
            Camera.main.fieldOfView = normalFOV;
        }

        if (playerController != null)
        {
            playerController.SetSensitivityMultiplier(1f);
        }
    }
}
