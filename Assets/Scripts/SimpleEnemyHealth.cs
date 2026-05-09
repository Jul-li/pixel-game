using UnityEngine;

public sealed class SimpleEnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private int health = 3;
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float deathFrameRate = 12f;
    [SerializeField] private float destroyDelayAfterDeath = 0.15f;
    [SerializeField] private Transform healthBarRoot;
    [SerializeField] private Transform healthBarFill;
    [SerializeField] private float healthBarFillFullWidth = 1f;
    [SerializeField] private float healthBarFillCenterX;

    private SpriteRenderer spriteRenderer;
    private float deathStartTime;
    private int maxHealth;
    private Vector3 healthBarFillFullScale = Vector3.one;
    private bool isDead;

    public bool IsDead => isDead;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        maxHealth = Mathf.Max(1, health);
        if (healthBarFill != null)
        {
            healthBarFillFullScale = healthBarFill.localScale;
        }
        UpdateHealthBar();
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
        {
            return;
        }

        health -= amount;
        UpdateHealthBar();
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
        HideHealthBar();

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

    private void UpdateHealthBar()
    {
        if (healthBarFill == null)
        {
            return;
        }

        float ratio = Mathf.Clamp01((float)Mathf.Max(health, 0) / Mathf.Max(1, maxHealth));
        Vector3 scale = healthBarFillFullScale;
        scale.x = healthBarFillFullScale.x * ratio;
        healthBarFill.localScale = scale;

        Vector3 position = healthBarFill.localPosition;
        position.x = healthBarFillCenterX - (1f - ratio) * healthBarFillFullWidth * 0.33f;
        healthBarFill.localPosition = position;
    }

    private void HideHealthBar()
    {
        if (healthBarRoot != null)
        {
            healthBarRoot.gameObject.SetActive(false);
        }
    }
}
