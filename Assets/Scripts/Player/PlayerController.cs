using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cameraTransform;
    public WeaponManager weaponManager;
    public float walkSpeed = 6f;
    public float sprintSpeed = 9.5f;
    public float jumpHeight = 1.5f;
    public float gravity = -19.62f;
    public float mouseSensitivity = 200f;
    public float maxLookAngle = 85f;

    public AudioSource footstepAudioSource;
    public AudioClip[] grassFootstepClips;
    public float walkStepInterval = 0.5f;
    public float sprintStepInterval = 0.32f;
    public float footstepVolume = 0.7f;

    [SerializeField] private AudioClip footstepClip = null;
    [SerializeField] private AudioClip shootClip = null;
    [SerializeField] private AudioClip reloadClip = null;
    [SerializeField] private float weaponAudioVolume = 1f;

    private CharacterController characterController;
    private Vector3 verticalVelocity;
    private float xRotation;
    private float adrenalineSpeedMultiplier = 1f;
    private float footstepTimer = 0.08f;
    private AudioSource loopFootstepAudioSource;
    private Coroutine adrenalineCoroutine;

    public float WalkSpeed => walkSpeed;
    public float SprintSpeed => sprintSpeed;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (weaponManager == null)
        {
            weaponManager = GetComponentInChildren<WeaponManager>();
        }

        EnsureFootstepAudioSource();
    }

    private void OnDisable()
    {
        StopLoopingFootstep();
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            StopLoopingFootstep();
            return;
        }

        HandleCursorToggle();
        HandleLook();
        HandleMovement();
    }

    private void HandleCursorToggle()
    {
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            SetCursorLocked(true);
        }
    }

    private void HandleLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }

        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleMovement()
    {
        if (characterController.isGrounded && verticalVelocity.y < 0f)
        {
            verticalVelocity.y = -2f;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDirection = transform.right * horizontal + transform.forward * vertical;
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && vertical > 0f;
        float currentSpeed = (isSprinting ? sprintSpeed : walkSpeed) * adrenalineSpeedMultiplier;

        characterController.Move(moveDirection * currentSpeed * Time.deltaTime);

        if (Input.GetButtonDown("Jump") && characterController.isGrounded)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        characterController.Move(verticalVelocity * Time.deltaTime);

        HandleFootsteps(moveDirection.sqrMagnitude > 0.01f, isSprinting);
    }

    private void HandleFootsteps(bool hasMoveInput, bool isSprinting)
    {
        Vector3 horizontalVelocity = new Vector3(characterController.velocity.x, 0f, characterController.velocity.z);
        bool isMovingOnGround = characterController.isGrounded && hasMoveInput && horizontalVelocity.sqrMagnitude > 0.1f;

        if (!isMovingOnGround)
        {
            StopLoopingFootstep();
            footstepTimer = 0.08f;
            return;
        }

        if (loopFootstepAudioSource != null && loopFootstepAudioSource.isPlaying)
        {
            loopFootstepAudioSource.volume = footstepVolume;
            loopFootstepAudioSource.pitch = isSprinting ? 1.15f : 1f;
            return;
        }

        float interval = isSprinting ? sprintStepInterval : walkStepInterval;
        if (footstepTimer > interval)
        {
            footstepTimer = interval;
        }

        footstepTimer -= Time.deltaTime;
        if (footstepTimer <= 0f)
        {
            PlayFootstep(isSprinting);
            footstepTimer = interval;
        }
    }

    private void PlayFootstep(bool isSprinting)
    {
        AudioClip clip = GetFootstepClip();
        if (clip == null)
        {
            return;
        }

        if (clip.length > 1f)
        {
            EnsureLoopFootstepAudioSource();
            if (loopFootstepAudioSource != null)
            {
                loopFootstepAudioSource.clip = clip;
                loopFootstepAudioSource.volume = footstepVolume;
                loopFootstepAudioSource.pitch = isSprinting ? 1.15f : 1f;
                loopFootstepAudioSource.Play();
            }
            return;
        }

        EnsureFootstepAudioSource();
        if (footstepAudioSource != null)
        {
            footstepAudioSource.PlayOneShot(clip, footstepVolume);
        }
    }

    private AudioClip GetFootstepClip()
    {
        if (grassFootstepClips != null && grassFootstepClips.Length > 0)
        {
            int randomIndex = Random.Range(0, grassFootstepClips.Length);
            if (grassFootstepClips[randomIndex] != null)
            {
                return grassFootstepClips[randomIndex];
            }
        }

        return footstepClip;
    }

    private void EnsureFootstepAudioSource()
    {
        if (footstepAudioSource == null)
        {
            footstepAudioSource = GetComponent<AudioSource>();
            if (footstepAudioSource == null)
            {
                footstepAudioSource = gameObject.AddComponent<AudioSource>();
                footstepAudioSource.playOnAwake = false;
            }
        }
    }

    private void EnsureLoopFootstepAudioSource()
    {
        EnsureFootstepAudioSource();

        if (loopFootstepAudioSource == null)
        {
            loopFootstepAudioSource = gameObject.AddComponent<AudioSource>();
            loopFootstepAudioSource.playOnAwake = false;
            loopFootstepAudioSource.loop = false;
            if (footstepAudioSource != null)
            {
                loopFootstepAudioSource.outputAudioMixerGroup = footstepAudioSource.outputAudioMixerGroup;
                loopFootstepAudioSource.spatialBlend = footstepAudioSource.spatialBlend;
            }
        }
    }

    private void StopLoopingFootstep()
    {
        if (loopFootstepAudioSource != null && loopFootstepAudioSource.isPlaying)
        {
            loopFootstepAudioSource.Stop();
        }
    }

    public void PlayShootSound()
    {
        PlayWeaponClip(shootClip);
    }

    public void PlayReloadSound()
    {
        PlayWeaponClip(reloadClip);
    }

    private void PlayWeaponClip(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        EnsureFootstepAudioSource();
        if (footstepAudioSource != null)
        {
            footstepAudioSource.PlayOneShot(clip, weaponAudioVolume);
        }
    }

    public void SetCursorLocked(bool locked)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetCursorLocked(locked);
        }
        else
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }

    public void IncreaseMovementSpeed(float walkBonus, float sprintBonus)
    {
        walkSpeed = Mathf.Max(0.1f, walkSpeed + walkBonus);
        sprintSpeed = Mathf.Max(walkSpeed, sprintSpeed + sprintBonus);
    }

    public void ActivateAdrenaline(float duration, float speedMultiplier, float fireRateMultiplier)
    {
        if (adrenalineCoroutine != null)
        {
            StopCoroutine(adrenalineCoroutine);
        }

        adrenalineCoroutine = StartCoroutine(AdrenalineBoostCoroutine(duration, speedMultiplier, fireRateMultiplier));
    }

    private IEnumerator AdrenalineBoostCoroutine(float duration, float speedMultiplier, float fireRateMultiplier)
    {
        adrenalineSpeedMultiplier = speedMultiplier;

        if (weaponManager != null)
        {
            weaponManager.SetFireRateMultiplier(fireRateMultiplier);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetAdrenalineActive(true);
        }

        yield return new WaitForSeconds(duration);

        adrenalineSpeedMultiplier = 1f;

        if (weaponManager != null)
        {
            weaponManager.SetFireRateMultiplier(1f);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetAdrenalineActive(false);
        }

        adrenalineCoroutine = null;
    }
}
