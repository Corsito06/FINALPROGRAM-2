using UnityEngine;

public class MedicalSupplyCrate : MonoBehaviour
{
    public float healAmount = 35f;
    public int bonusScore = 500;
    public float walkSpeedBonus = 1.5f;
    public float sprintSpeedBonus = 2f;
    public bool collectOnTrigger = true;
    public bool destroyOnCollect = true;

    private bool isCollected;

    public bool IsCollected => isCollected;

    private void Reset()
    {
        EnsureTriggerCollider();
    }

    private void Awake()
    {
        EnsureTriggerCollider();
    }

    private void EnsureTriggerCollider()
    {
        if (!collectOnTrigger)
        {
            return;
        }

        Collider crateCollider = GetComponent<Collider>();
        if (crateCollider == null)
        {
            crateCollider = gameObject.AddComponent<BoxCollider>();
        }

        crateCollider.isTrigger = true;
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
