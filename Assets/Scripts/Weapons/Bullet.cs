using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float lifeTime = 4f;
    [SerializeField] private bool useGravity = false;

    private Rigidbody rb;
    private Collider bulletCollider;
    private float damage;
    private string shooterTag;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bulletCollider = GetComponent<Collider>();
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Initialize(float bulletDamage, float bulletSpeed, Vector3 direction, string ownerTag, Collider ownerCollider = null)
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (bulletCollider == null)
        {
            bulletCollider = GetComponent<Collider>();
        }

        damage = bulletDamage;
        shooterTag = ownerTag;

        if (ownerCollider != null && bulletCollider != null)
        {
            Physics.IgnoreCollision(bulletCollider, ownerCollider);
        }

        Vector3 normalizedDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        transform.forward = normalizedDirection;

        if (rb != null)
        {
            rb.useGravity = useGravity;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.velocity = normalizedDirection * bulletSpeed;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit)
        {
            return;
        }

        if (!string.IsNullOrEmpty(shooterTag) && collision.gameObject.CompareTag(shooterTag))
        {
            return;
        }

        hasHit = true;

        IDamageable damageable = collision.gameObject.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            Component targetComponent = damageable as Component;
            if (targetComponent == null || string.IsNullOrEmpty(shooterTag) || !targetComponent.CompareTag(shooterTag))
            {
                damageable.TakeDamage(damage);
            }
        }

        Destroy(gameObject);
    }
}
