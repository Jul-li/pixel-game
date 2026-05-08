using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class MagicProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 8f;
    [SerializeField] private float lifetime = 1.6f;
    [SerializeField] private int damage = 1;
    [SerializeField] private LayerMask damageMask;
    [SerializeField] private Vector2 hitboxSize = new Vector2(0.9f, 0.45f);
    [SerializeField] private Vector2 hitboxOffset = new Vector2(0.2f, 0f);

    private Rigidbody2D body;
    private bool hasHit;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (hasHit)
        {
            return;
        }

        body.velocity = (Vector2)transform.right * speed;
        CheckHit();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void CheckHit()
    {
        Vector2 center = transform.TransformPoint(hitboxOffset);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitboxSize, transform.eulerAngles.z, EffectiveDamageMask());
        for (int i = 0; i < hits.Length; i++)
        {
            if (TryDamage(hits[i]))
            {
                return;
            }
        }
    }

    private bool TryDamage(Collider2D other)
    {
        if (hasHit || other == null || (((1 << other.gameObject.layer) & EffectiveDamageMask()) == 0))
        {
            return false;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null)
        {
            return false;
        }

        hasHit = true;
        body.velocity = Vector2.zero;
        damageable.TakeDamage(damage);
        Destroy(gameObject);
        return true;
    }

    private int EffectiveDamageMask()
    {
        return damageMask.value == 0 ? ~0 : damageMask.value;
    }
}
