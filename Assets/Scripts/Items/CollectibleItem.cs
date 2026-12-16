using UnityEngine;

public abstract class CollectibleItem : MonoBehaviour
{
    [SerializeField] protected float rotationSpeed = 60f;

    private bool hasBeenCollected;

    protected virtual void Reset()
    {
        EnsureTriggerCollider();
    }

    protected virtual void Awake()
    {
        EnsureTriggerCollider();
    }

    private void EnsureTriggerCollider()
    {
        Collider itemCollider = GetComponent<Collider>();
        if (itemCollider == null)
        {
            itemCollider = gameObject.AddComponent<BoxCollider>();
        }

        itemCollider.isTrigger = true;
    }

    protected virtual void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (rotationSpeed != 0f)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasBeenCollected || !other.CompareTag("Player"))
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            return;
        }

        if (ApplyEffect(other.gameObject))
        {
            hasBeenCollected = true;
            Destroy(gameObject);
        }
    }

    protected abstract bool ApplyEffect(GameObject player);
}
