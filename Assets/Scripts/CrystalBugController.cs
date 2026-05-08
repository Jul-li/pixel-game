using UnityEngine;

public sealed class CrystalBugController : MonoBehaviour
{
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private float walkFrameRate = 10f;
    [SerializeField] private float attackFrameRate = 12f;
    [SerializeField] private float moveSpeed = 0.7f;
    [SerializeField] private float stopX = 5.8f;
    [SerializeField] private float attackDistance = 1.35f;
    [SerializeField] private float chaseResumeDistance = 1.6f;
    [SerializeField] private Transform player;
    [SerializeField] private bool flipSpriteToFaceLeft;

    private SpriteRenderer spriteRenderer;
    private SimpleEnemyHealth health;
    private float stateStartTime;
    private EnemyState currentState = EnemyState.Walk;

    private enum EnemyState
    {
        Walk,
        Attack
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        health = GetComponent<SimpleEnemyHealth>();
        stateStartTime = Time.time;

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Mage_Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = flipSpriteToFaceLeft;
        }
    }

    private void Update()
    {
        if (health != null && health.IsDead)
        {
            return;
        }

        if (player == null)
        {
            UpdateFallbackPatrol();
            return;
        }

        float offsetToPlayer = player.position.x - transform.position.x;
        float distanceToPlayer = Mathf.Abs(offsetToPlayer);
        if (currentState == EnemyState.Attack && distanceToPlayer > chaseResumeDistance)
        {
            SetState(EnemyState.Walk);
        }
        else if (currentState == EnemyState.Walk && distanceToPlayer <= attackDistance)
        {
            SetState(EnemyState.Attack);
        }

        UpdateFacing(offsetToPlayer);

        if (currentState == EnemyState.Attack)
        {
            UpdateAnimation(attackFrames, attackFrameRate);
            return;
        }

        UpdateAnimation(walkFrames, walkFrameRate);
        Vector3 position = transform.position;
        position.x += Mathf.Sign(offsetToPlayer) * moveSpeed * Time.deltaTime;
        transform.position = position;
    }

    private void UpdateFallbackPatrol()
    {
        if (transform.position.x <= stopX)
        {
            SetState(EnemyState.Attack);
            UpdateAnimation(attackFrames, attackFrameRate);
            return;
        }

        SetState(EnemyState.Walk);
        UpdateAnimation(walkFrames, walkFrameRate);
        transform.Translate(Vector3.left * moveSpeed * Time.deltaTime, Space.World);
    }

    private void SetState(EnemyState state)
    {
        if (currentState == state)
        {
            return;
        }

        currentState = state;
        stateStartTime = Time.time;
    }

    private void UpdateFacing(float offsetToPlayer)
    {
        if (spriteRenderer == null || Mathf.Abs(offsetToPlayer) < 0.01f)
        {
            return;
        }

        bool playerIsRight = offsetToPlayer > 0f;
        spriteRenderer.flipX = flipSpriteToFaceLeft ? !playerIsRight : playerIsRight;
    }

    private void UpdateAnimation(Sprite[] frames, float frameRate)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        int frameIndex = Mathf.FloorToInt((Time.time - stateStartTime) * frameRate) % frames.Length;
        spriteRenderer.sprite = frames[frameIndex];
    }
}
