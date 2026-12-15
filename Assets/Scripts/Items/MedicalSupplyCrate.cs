using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MedicalSupplyCrate : MonoBehaviour
{
    [SerializeField] private float healAmount = 35f;
    [SerializeField] private int bonusScore = 500;
    [SerializeField] private float walkSpeedBonus = 1.5f;
    [SerializeField] private float sprintSpeedBonus = 2f;
    [SerializeField] private bool collectOnTrigger = true;
    [SerializeField] private bool destroyOnCollect = true;

    private bool isCollected;

    public bool IsCollected => isCollected;

    private void Awake()
    {
        if (collectOnTrigger)
        {
            Collider crateCollider = GetComponent<Collider>();
            if (crateCollider != null)
            {
                crateCollider.isTrigger = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!collectOnTrigger || isCollected || !other.CompareTag("Player"))
        {
            return;
        }

        Collect(other.gameObject);
    }

    public void Collect(GameObject player)
    {
        if (isCollected)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        isCollected = true;

        if (player != null)
        {
            PlayerHealth playerHealth = player.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null && healAmount > 0f)
            {
                playerHealth.Heal(healAmount);
            }

            PlayerController playerController = player.GetComponentInParent<PlayerController>();
            if (playerController != null)
            {
                playerController.IncreaseMovementSpeed(walkSpeedBonus, sprintSpeedBonus);
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetInteractPrompt(false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.CollectCrate(bonusScore);
        }

        if (destroyOnCollect)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
