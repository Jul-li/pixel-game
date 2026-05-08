using UnityEngine;

public sealed class SimpleEnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int health = 3;
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float deathFrameRate = 12f;
    [SerializeField] private float destroyDelayAfterDeath = 0.15f;

    private SpriteRenderer spriteRenderer;
    private float deathStartTime;
    private bool isDead;

    public bool IsDead => isDead;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
        {
            return;
        }

        health -= amount;
        if (health <= 0)
        {
            Die();
        }
    }

    private void Update()
    {
        if (!isDead || deathFrames == null || deathFrames.Length == 0 || spriteRenderer == null)
        {
            return;
        }

        float elapsed = Time.time - deathStartTime;
        int frameIndex = Mathf.Min(Mathf.FloorToInt(elapsed * deathFrameRate), deathFrames.Length - 1);
        spriteRenderer.sprite = deathFrames[frameIndex];

        if (frameIndex >= deathFrames.Length - 1)
        {
            Destroy(gameObject, destroyDelayAfterDeath);
        }
    }

    private void Die()
    {
        isDead = true;
        deathStartTime = Time.time;

        Collider2D hitbox = GetComponent<Collider2D>();
        if (hitbox != null)
        {
            hitbox.enabled = false;
        }

        if (deathFrames == null || deathFrames.Length == 0)
        {
            Destroy(gameObject);
        }
    }
}
