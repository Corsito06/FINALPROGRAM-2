using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private LayerMask interactLayerMask = ~0;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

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
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetInteractPrompt(false);
            }
            return;
        }

        if (cameraTransform == null)
        {
            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            else
            {
                return;
            }
        }

        MedicalSupplyCrate targetCrate = null;
        RaycastHit[] hits = Physics.RaycastAll(cameraTransform.position, cameraTransform.forward, interactDistance, interactLayerMask, QueryTriggerInteraction.Collide);
        float closestDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider.CompareTag("Player"))
            {
                continue;
            }

            MedicalSupplyCrate crate = hits[i].collider.GetComponentInParent<MedicalSupplyCrate>();
            if (hits[i].collider.isTrigger && crate == null)
            {
                continue;
            }

            if (hits[i].distance < closestDistance)
            {
                closestDistance = hits[i].distance;
                targetCrate = crate;
            }
        }

        bool canInteract = targetCrate != null && !targetCrate.IsCollected;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetInteractPrompt(canInteract);
        }

        if (canInteract && Input.GetKeyDown(interactKey))
        {
            targetCrate.Collect(gameObject);
        }
    }
}
