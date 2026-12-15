using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private WeaponManager weaponManager;
    [SerializeField] private float walkSpeed = 6f;
    [SerializeField] private float sprintSpeed = 9.5f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float mouseSensitivity = 200f;
    [SerializeField] private float maxLookAngle = 85f;

    private CharacterController characterController;
    private Vector3 verticalVelocity;
    private float xRotation;
    private float adrenalineSpeedMultiplier = 1f;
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
            return;
        }

        HandleCursorToggle();
        HandleLook();
        HandleMovement();
    }

    private void HandleCursorToggle()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            bool shouldLock = Cursor.lockState != CursorLockMode.Locked;
            SetCursorLocked(shouldLock);
        }
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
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
