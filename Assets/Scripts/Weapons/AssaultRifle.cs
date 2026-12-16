using UnityEngine;

public class AssaultRifle : Weapon
{
    public AudioSource audioSource;
    public AudioClip shootClip;
    public AudioClip reloadClip;
    public Vector3 reloadTiltEuler = new Vector3(28f, 0f, -22f);
    public float reloadTiltSpeed = 10f;

    private PlayerController playerController;
    private Quaternion originalLocalRotation;

    protected override void Awake()
    {
        base.Awake();
        playerController = GetComponentInParent<PlayerController>();
        originalLocalRotation = transform.localRotation;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
            }
        }
    }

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

    protected override void Update()
    {
        base.Update();

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        Quaternion targetRotation = isReloading
            ? originalLocalRotation * Quaternion.Euler(reloadTiltEuler)
            : originalLocalRotation;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, reloadTiltSpeed * Time.deltaTime);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        transform.localRotation = originalLocalRotation;
    }

    protected override void OnShotFired()
    {
        if (audioSource != null && shootClip != null)
        {
            audioSource.PlayOneShot(shootClip);
        }
        else if (playerController != null)
        {
            playerController.PlayShootSound();
        }
    }

    protected override void OnReloadStarted()
    {
        if (audioSource != null && reloadClip != null)
        {
            audioSource.PlayOneShot(reloadClip);
        }
        else if (playerController != null)
        {
            playerController.PlayReloadSound();
        }
    }
}
