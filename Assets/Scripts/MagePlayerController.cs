using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MagePlayerController : MonoBehaviour
{
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] jumpFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float idleFrameRate = 4f;
    [SerializeField] private float idleHoldSeconds = 1.25f;
    [SerializeField] private float runFrameRate = 12f;
    [SerializeField] private float jumpFrameRate = 12f;
    [SerializeField] private float attackFrameRate = 12f;
    [SerializeField] private float deathFrameRate = 12f;
    [SerializeField] private int projectileFrameIndex = 9;
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private float airMoveSpeedMultiplier = 1f;
    [SerializeField] private float jumpHeight = 0.9f;
    [SerializeField] private float jumpDuration = 1.15f;
    [SerializeField] private int landingFrameCount = 4;
    [SerializeField] private int maxHealth = 350;
    [SerializeField] private int maxMana = 150;
    [SerializeField] private int attackManaCost = 15;
    [SerializeField] private float deathGroundOffset = -0.28f;

    private SpriteRenderer spriteRenderer;
    private MageAttackEvents attackEvents;
    private AnimationState currentState = AnimationState.Idle;
    private float stateStartTime;
    private float groundY;
    private float landingStartTime;
    private bool isJumping;
    private bool isLanding;
    private bool isAttacking;
    private bool isDead;
    private bool projectileSpawned;
    private bool attackDamageApplied;
    private int currentHealth;
    private int currentMana;
    private Transform hpBar;
    private Transform mpBar;
    private Vector3 hpBarFullScale = Vector3.one;
    private Vector3 mpBarFullScale = Vector3.one;
    private Vector3 hpBarFullLocalPosition;
    private Vector3 mpBarFullLocalPosition;
    private float hpBarFullWidth;
    private float mpBarFullWidth;
    private TextMesh[] hpTextMeshes = new TextMesh[0];
    private TextMesh[] mpTextMeshes = new TextMesh[0];

    public bool IsDead => isDead;

    private enum AnimationState
    {
        Idle,
        Run,
        Jump,
        Attack,
        Death
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        attackEvents = GetComponent<MageAttackEvents>();
        if (TryGetComponent(out Animator animator))
        {
            animator.enabled = false;
        }

        groundY = transform.position.y;
        currentHealth = maxHealth;
        currentMana = maxMana;
        BindStatusHud();
        UpdateStatusHud();
        Play(AnimationState.Idle, true);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (isDead)
        {
            UpdateAnimation(0f);
            return;
        }

        if (keyboard == null)
        {
            return;
        }

        float horizontal = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            horizontal -= 1f;
        }
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            horizontal += 1f;
        }

        if (Mathf.Abs(horizontal) > 0.01f)
        {
            SetFacing(horizontal);
        }

        if (keyboard.jKey.wasPressedThisFrame && !isAttacking && TrySpendMana(attackManaCost))
        {
            isAttacking = true;
            projectileSpawned = false;
            attackDamageApplied = false;
            Play(AnimationState.Attack, true);
        }

        if (keyboard.spaceKey.wasPressedThisFrame && !isJumping && !isAttacking)
        {
            isJumping = true;
            isLanding = false;
            Play(AnimationState.Jump, true);
        }

        if (!isAttacking && Mathf.Abs(horizontal) > 0.01f)
        {
            float currentMoveSpeed = isJumping ? moveSpeed * airMoveSpeedMultiplier : moveSpeed;
            transform.Translate(Vector3.right * horizontal * currentMoveSpeed * Time.deltaTime, Space.World);
        }

        UpdateJumpArc();
        UpdateAnimation(horizontal);
    }

    public void PlayDeath()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        isJumping = false;
        isLanding = false;
        isAttacking = false;
        Vector3 position = transform.position;
        position.y = groundY + deathGroundOffset;
        transform.position = position;
        Play(AnimationState.Death, true);
    }

    private void UpdateAnimation(float horizontal)
    {
        if (isAttacking)
        {
            UpdateAttackAnimation();
            return;
        }

        if (isDead)
        {
            UpdateOneShotAnimation(deathFrames, deathFrameRate, AnimationState.Death);
            return;
        }

        if (isJumping)
        {
            UpdateOneShotAnimation(jumpFrames, jumpFrameRate, AnimationState.Jump);
            return;
        }

        Play(Mathf.Abs(horizontal) > 0.01f ? AnimationState.Run : AnimationState.Idle);
        UpdateLoopingAnimation(CurrentFrames(), CurrentFrameRate(), CurrentInitialHold());
    }

    private void UpdateAttackAnimation()
    {
        float elapsed = Time.time - stateStartTime;
        int frameIndex = Mathf.Min(Mathf.FloorToInt(elapsed * attackFrameRate), attackFrames.Length - 1);
        SetFrame(attackFrames, frameIndex);

        if (!attackDamageApplied && frameIndex >= projectileFrameIndex)
        {
            attackDamageApplied = true;
            attackEvents?.DealAttackDamage();
        }

        if (!projectileSpawned && frameIndex >= projectileFrameIndex)
        {
            projectileSpawned = true;
            attackEvents?.SpawnMagicProjectile();
        }

        if (elapsed < attackFrames.Length / attackFrameRate)
        {
            return;
        }

        isAttacking = false;
        Play(AnimationState.Idle, true);
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
        {
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(0, amount));
        UpdateStatusHud();
        if (currentHealth <= 0)
        {
            PlayDeath();
        }
    }

    private bool TrySpendMana(int amount)
    {
        int cost = Mathf.Max(0, amount);
        if (currentMana < cost)
        {
            return false;
        }

        currentMana -= cost;
        UpdateStatusHud();
        return true;
    }

    private void BindStatusHud()
    {
        hpBar = FindTransform("HPBar");
        mpBar = FindTransform("MPBar");
        CacheBar(hpBar, out hpBarFullScale, out hpBarFullLocalPosition, out hpBarFullWidth);
        CacheBar(mpBar, out mpBarFullScale, out mpBarFullLocalPosition, out mpBarFullWidth);

        hpTextMeshes = FindTextMeshes("HPText");
        mpTextMeshes = FindTextMeshes("MPText");
    }

    private static Transform FindTransform(string objectName)
    {
        GameObject target = GameObject.Find(objectName);
        return target != null ? target.transform : null;
    }

    private static TextMesh[] FindTextMeshes(string objectName)
    {
        GameObject target = GameObject.Find(objectName);
        return target != null ? target.GetComponentsInChildren<TextMesh>(true) : new TextMesh[0];
    }

    private static void CacheBar(Transform bar, out Vector3 fullScale, out Vector3 fullLocalPosition, out float fullWidth)
    {
        fullScale = Vector3.one;
        fullLocalPosition = Vector3.zero;
        fullWidth = 0f;
        if (bar == null)
        {
            return;
        }

        fullScale = bar.localScale;
        fullLocalPosition = bar.localPosition;
        SpriteRenderer renderer = bar.GetComponent<SpriteRenderer>();
        fullWidth = renderer != null ? renderer.sprite.bounds.size.x * fullScale.x : fullScale.x;
    }

    private void UpdateStatusHud()
    {
        float healthRatio = Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        float manaRatio = Mathf.Clamp01((float)currentMana / Mathf.Max(1, maxMana));
        UpdateBar(hpBar, hpBarFullScale, hpBarFullLocalPosition, hpBarFullWidth, healthRatio);
        UpdateBar(mpBar, mpBarFullScale, mpBarFullLocalPosition, mpBarFullWidth, manaRatio);
        SetText(hpTextMeshes, currentHealth + "/" + maxHealth);
        SetText(mpTextMeshes, currentMana + "/" + maxMana);
    }

    private static void UpdateBar(Transform bar, Vector3 fullScale, Vector3 fullLocalPosition, float fullWidth, float ratio)
    {
        if (bar == null)
        {
            return;
        }

        Vector3 scale = fullScale;
        scale.x = fullScale.x * ratio;
        bar.localScale = scale;

        Vector3 position = fullLocalPosition;
        position.x -= (1f - ratio) * fullWidth * 0.5f;
        bar.localPosition = position;
    }

    private static void SetText(TextMesh[] textMeshes, string value)
    {
        for (int i = 0; i < textMeshes.Length; i++)
        {
            textMeshes[i].text = value;
        }
    }

    private void UpdateOneShotAnimation(Sprite[] frames, float frameRate, AnimationState state)
    {
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        int frameIndex;
        if (state == AnimationState.Jump)
        {
            frameIndex = GetJumpFrameIndex(frames, frameRate);
        }
        else
        {
            float elapsed = Time.time - stateStartTime;
            frameIndex = Mathf.Min(Mathf.FloorToInt(elapsed * frameRate), frames.Length - 1);
        }
        SetFrame(frames, frameIndex);

        if (state != AnimationState.Jump || !isLanding)
        {
            return;
        }

        float landingElapsed = Time.time - landingStartTime;
        if (landingElapsed < Mathf.Max(1, Mathf.Min(landingFrameCount, frames.Length)) / frameRate)
        {
            return;
        }

        isJumping = false;
        isLanding = false;
        Vector3 position = transform.position;
        position.y = groundY;
        transform.position = position;
        Play(AnimationState.Idle, true);
    }

    private void UpdateLoopingAnimation(Sprite[] frames, float frameRate, float initialHoldSeconds)
    {
        if (frames.Length == 0)
        {
            return;
        }

        float elapsed = Time.time - stateStartTime;
        if (elapsed < initialHoldSeconds)
        {
            SetFrame(frames, 0);
            return;
        }

        int frameIndex = Mathf.FloorToInt((elapsed - initialHoldSeconds) * frameRate) % frames.Length;
        SetFrame(frames, frameIndex);
    }

    private void UpdateJumpArc()
    {
        if (!isJumping)
        {
            return;
        }

        if (isLanding)
        {
            return;
        }

        float arcDuration = Mathf.Max(0.01f, jumpDuration);
        float normalizedTime = Mathf.Clamp01((Time.time - stateStartTime) / arcDuration);
        Vector3 position = transform.position;
        position.y = groundY + Mathf.Sin(normalizedTime * Mathf.PI) * jumpHeight;
        transform.position = position;

        if (normalizedTime >= 1f)
        {
            position.y = groundY;
            transform.position = position;
            isLanding = true;
            landingStartTime = Time.time;
        }
    }

    private int GetJumpFrameIndex(Sprite[] frames, float frameRate)
    {
        int landingFrames = Mathf.Clamp(landingFrameCount, 1, frames.Length);
        int airborneFrameCount = Mathf.Max(1, frames.Length - landingFrames);

        if (isLanding)
        {
            int landingIndex = Mathf.Min(Mathf.FloorToInt((Time.time - landingStartTime) * frameRate), landingFrames - 1);
            return airborneFrameCount + landingIndex;
        }

        float arcDuration = Mathf.Max(0.01f, jumpDuration);
        float normalizedTime = Mathf.Clamp01((Time.time - stateStartTime) / arcDuration);
        return Mathf.Min(Mathf.FloorToInt(normalizedTime * airborneFrameCount), airborneFrameCount - 1);
    }

    private void Play(AnimationState state, bool restart = false)
    {
        if (!restart && currentState == state)
        {
            return;
        }

        currentState = state;
        stateStartTime = Time.time;
        SetFrame(CurrentFrames(), 0);
    }

    private Sprite[] CurrentFrames()
    {
        switch (currentState)
        {
            case AnimationState.Run:
                return runFrames;
            case AnimationState.Jump:
                return jumpFrames;
            case AnimationState.Attack:
                return attackFrames;
            case AnimationState.Death:
                return deathFrames;
            default:
                return idleFrames;
        }
    }

    private float CurrentFrameRate()
    {
        switch (currentState)
        {
            case AnimationState.Run:
                return runFrameRate;
            case AnimationState.Jump:
                return jumpFrameRate;
            case AnimationState.Attack:
                return attackFrameRate;
            case AnimationState.Death:
                return deathFrameRate;
            default:
                return idleFrameRate;
        }
    }

    private float CurrentInitialHold()
    {
        return currentState == AnimationState.Idle ? idleHoldSeconds : 0f;
    }

    private void SetFrame(Sprite[] frames, int frameIndex)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        spriteRenderer.sprite = frames[Mathf.Clamp(frameIndex, 0, frames.Length - 1)];
    }

    private void SetFacing(float horizontal)
    {
        Vector3 scale = transform.localScale;
        float magnitude = Mathf.Abs(scale.x) < 0.001f ? 1f : Mathf.Abs(scale.x);
        scale.x = Mathf.Sign(horizontal) * magnitude;
        transform.localScale = scale;
    }
}
