using UnityEngine;

public sealed class MageAttackEvents : MonoBehaviour
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Vector2 hitboxSize = new Vector2(1.8f, 1.3f);
    [SerializeField] private LayerMask damageMask;
    [SerializeField] private int damage = 1;

    public void SpawnMagicProjectile()
    {
        if (projectilePrefab == null || firePoint == null)
        {
            return;
        }

        float direction = transform.lossyScale.x < 0f ? -1f : 1f;
        Quaternion rotation = direction < 0f
            ? Quaternion.Euler(0f, 0f, 180f)
            : Quaternion.identity;

        Vector3 spawnPosition = firePoint.position;
        spawnPosition.x = transform.position.x + Mathf.Abs(firePoint.localPosition.x) * direction;
        Instantiate(projectilePrefab, spawnPosition, rotation);
    }

    public void DealAttackDamage()
    {
        float direction = transform.lossyScale.x < 0f ? -1f : 1f;
        Vector2 center = transform.position;
        center.x += firePoint != null
            ? Mathf.Abs(firePoint.localPosition.x) * direction
            : 0.9f * direction;
        center.y += 0.45f;

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitboxSize, 0f, EffectiveDamageMask());
        for (int i = 0; i < hits.Length; i++)
        {
            IDamageable damageable = hits[i].GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(damage);
            }
        }
    }

    private int EffectiveDamageMask()
    {
        return damageMask.value == 0 ? ~0 : damageMask.value;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        float direction = transform.lossyScale.x < 0f ? -1f : 1f;
        Vector3 center = transform.position;
        center.x += firePoint != null
            ? Mathf.Abs(firePoint.localPosition.x) * direction
            : 0.9f * direction;
        center.y += 0.45f;
        Gizmos.DrawWireCube(center, hitboxSize);
    }
}
