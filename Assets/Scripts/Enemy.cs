using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hybrid FSM + Utility AI Enemy Controller
/// Referensi: 
/// - Millington & Funge (2009). "Artificial Intelligence for Games"
/// - Orkin (2006). "Three States and a Plan: The AI of F.E.A.R."
/// - Champandard (2012). "Practical Utility AI for Video Games"
/// </summary>
public class Enemy : MonoBehaviour
{
    // === CONFIGURATION ===
    [Header("Movement")]
    public float chaseSpeed = 3f;
    public float patrolSpeed = 1.5f;
    public float jumpForce = 8f;
    public LayerMask groundLayer;
    public LayerMask platformLayer;

    [Header("Detection")]
    public float chaseRange = 8f;
    public float verticalRange = 3f;
    public float loseChaseRange = 10f;
    public float wallCheckDistance = 0.5f;
    public float groundCheckDistance = 1f;
    public float platformCheckDistance = 0.5f;

    [Header("Abilities")]
    public bool canPassThroughPlatform = true;
    public bool canWallJump = true;
    public Vector2 wallJumpDirection = new Vector2(5f, 10f);
    public float jumpCooldown = 1f;
    public int damage = 1;

    [Header("Stuck Detection")]
    public float stuckThreshold = 1.5f;
    public float escapeJumpForceMultiplier = 1.2f;

    // === PRIVATE VARIABLES ===
    private Transform player;
    private Rigidbody2D rb;
    private Collider2D enemyCollider;

    // FSM State
    private enum State { Patrol, Chase, Escape }
    private State currentState = State.Patrol;

    // Utility Weights (bisa di-tune untuk balancing)
    [Header("Utility Weights")]
    public float weightDistanceToPlayer = 1.5f;
    public float weightPlatformAvailable = 1.0f;
    public float weightWallNearby = 0.8f;
    public float weightPlayerAbove = 1.2f;

    // Status
    private bool isGrounded, isWallSliding, isAbovePlatform;
    private float dir = 1f, faceRight = 1f;
    private float lastJumpTime, wallJumpTimer = 0f;
    private Collider2D currentPlatform;

    // Stuck Detection
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    private bool isStuck = false;
    private int escapeAttempts = 0;
    private const int MAX_ESCAPE_ATTEMPTS = 3;

    // === UTILITY ACTION STRUCT ===
    private struct UtilityAction
    {
        public string name;
        public float score;
        public Action execute;

        public UtilityAction(string n, float s, Action e)
        {
            name = n; score = s; execute = e;
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyCollider = GetComponent<Collider2D>();
        player = GameObject.FindWithTag("Player")?.transform;
        lastPosition = transform.position;

        Debug.Log($"[ENEMY] {name} initialized with Hybrid FSM+Utility AI");
    }

    void Update()
    {
        if (player == null) return;

        // 1. Update sensor & status
        UpdateSensors();
        CheckIfStuck();

        // 2. High-level FSM: Tentukan state berdasarkan kondisi global
        UpdateFSMState();

        // 3. Low-level Utility AI: Pilih action terbaik dalam state saat ini
        ExecuteBestUtilityAction();

        // 4. Update timers
        if (wallJumpTimer > 0) wallJumpTimer -= Time.deltaTime;
    }

    // === SENSOR UPDATES ===
    void UpdateSensors()
    {
        // Ground check
        isGrounded = Physics2D.Raycast(
            (Vector2)transform.position + Vector2.down * 0.4f,
            Vector2.down, groundCheckDistance, groundLayer);

        // Platform check
        if (canPassThroughPlatform)
        {
            RaycastHit2D platformHit = Physics2D.Raycast(
                (Vector2)transform.position + Vector2.up * 0.1f,
                Vector2.up, platformCheckDistance, platformLayer);
            isAbovePlatform = platformHit.collider != null;
            currentPlatform = platformHit.collider;
        }

        // Wall check
        if (canWallJump && !isGrounded && rb.velocity.y < 0)
        {
            Vector2 checkPos = (Vector2)transform.position + Vector2.down * 0.5f;
            bool hitLeft = Physics2D.Raycast(checkPos, Vector2.left, 0.1f, groundLayer);
            bool hitRight = Physics2D.Raycast(checkPos, Vector2.right, 0.1f, groundLayer);
            isWallSliding = hitLeft || hitRight;
            if (isWallSliding)
                rb.velocity = new Vector2(rb.velocity.x, Mathf.Max(rb.velocity.y, -2f));
        }
    }

    // === HIGH-LEVEL FSM ===
    void UpdateFSMState()
    {
        float dist = Vector2.Distance(transform.position, player.position);
        float vertDist = Mathf.Abs(player.position.y - transform.position.y);
        bool canSeePlayer = dist < chaseRange && vertDist < verticalRange && CanSeePlayer();

        // FSM Transitions
        if (isStuck && currentState != State.Escape)
        {
            currentState = State.Escape;
            Debug.Log($"[FSM] {name} → ESCAPE (stuck)");
        }
        else if (canSeePlayer)
        {
            currentState = State.Chase;
        }
        else if (dist > loseChaseRange)
        {
            currentState = State.Patrol;
        }
    }

    // === LOW-LEVEL UTILITY AI ===
    void ExecuteBestUtilityAction()
    {
        List<UtilityAction> actions = new List<UtilityAction>();

        if (currentState == State.Patrol)
        {
            actions.Add(new UtilityAction("PatrolMove", CalculatePatrolUtility(), DoPatrol));
            actions.Add(new UtilityAction("PatrolJump", CalculatePatrolJumpUtility(), DoPatrolJump));
            actions.Add(new UtilityAction("TurnAround", CalculateTurnUtility(), DoTurnAround));
        }
        else if (currentState == State.Chase)
        {
            actions.Add(new UtilityAction("ChaseMove", CalculateChaseUtility(), DoChase));
            actions.Add(new UtilityAction("ChaseJump", CalculateChaseJumpUtility(), DoChaseJump));
            actions.Add(new UtilityAction("WallJump", CalculateWallJumpUtility(), DoWallJump));
            actions.Add(new UtilityAction("JumpThroughPlatform", CalculatePlatformJumpUtility(), DoJumpThroughPlatform));
        }
        else if (currentState == State.Escape)
        {
            actions.Add(new UtilityAction("EscapeJump", CalculateEscapeUtility(), DoEscapeJump));
            actions.Add(new UtilityAction("EscapeTeleport", CalculateTeleportUtility(), DoEscapeTeleport));
        }

        // Pilih action dengan utility score tertinggi
        UtilityAction best = GetBestAction(actions);

        if (best.execute != null)
        {
            Debug.Log($"[UTILITY] {name} chose '{best.name}' (score: {best.score:F2})");
            best.execute.Invoke();
        }
    }

    UtilityAction GetBestAction(List<UtilityAction> actions)
    {
        UtilityAction best = actions[0];
        foreach (var action in actions)
        {
            if (action.score > best.score) best = action;
        }
        return best;
    }

    // === UTILITY FUNCTIONS (Academic-inspired scoring) ===

    float CalculatePatrolUtility()
    {
        // Utility tinggi jika tidak ada player di dekat & ada ruang gerak
        float distToPlayer = Vector2.Distance(transform.position, player.position);
        float spaceUtility = IsSpaceAhead() ? 1.0f : 0.3f;
        return Mathf.Clamp01((distToPlayer / chaseRange) * spaceUtility);
    }

    float CalculatePatrolJumpUtility()
    {
        // Jump jika ada gap di depan
        if (!isGrounded) return 0f;
        RaycastHit2D gap = Physics2D.Raycast(
            transform.position + new Vector3(dir * 1f, 0),
            Vector2.down, groundCheckDistance + 0.5f, groundLayer);
        return gap.collider == null ? 0.9f : 0.2f;
    }

    float CalculateTurnUtility()
    {
        // Turn jika ada dinding atau tepi jurang
        return (isBlocked() || IsEdgeAhead()) ? 0.95f : 0.1f;
    }

    float CalculateChaseUtility()
    {
        // Utility chase tinggi jika player dekat dan terlihat
        float dist = Vector2.Distance(transform.position, player.position);
        float visibility = CanSeePlayer() ? 1.0f : 0.4f;
        return Mathf.Clamp01((1f - dist / chaseRange) * visibility * weightDistanceToPlayer);
    }

    float CalculateChaseJumpUtility()
    {
        // Jump untuk mengejar player yang lebih tinggi atau ada gap
        if (!isGrounded) return 0f;
        float playerAbove = Mathf.Max(0, (player.position.y - transform.position.y) / 3f);
        float gapAhead = !Physics2D.Raycast(transform.position + new Vector3(dir * 1f, 0),
                                            Vector2.down, groundCheckDistance + 0.5f, groundLayer) ? 1f : 0f;
        return Mathf.Clamp01((playerAbove * weightPlayerAbove + gapAhead) * 0.9f);
    }

    float CalculateWallJumpUtility()
    {
        // Wall jump jika ada dinding dan player di arah berlawanan
        if (!canWallJump || !isWallSliding) return 0f;
        float playerDirection = Mathf.Sign(player.position.x - transform.position.x);
        float wallDirection = -Mathf.Sign(transform.localScale.x);
        return (playerDirection == wallDirection) ? 0.85f : 0.3f;
    }

    float CalculatePlatformJumpUtility()
    {
        // Jump through platform jika player di atas
        if (!canPassThroughPlatform || !isAbovePlatform) return 0f;
        float playerAbove = Mathf.Max(0, (player.position.y - transform.position.y) / 2f);
        return Mathf.Clamp01(playerAbove * weightPlayerAbove);
    }

    float CalculateEscapeUtility()
    {
        // Escape jump selalu tinggi priority saat stuck
        return isGrounded ? 0.95f : 0.5f;
    }

    float CalculateTeleportUtility()
    {
        // Teleport sebagai last resort
        return (escapeAttempts >= MAX_ESCAPE_ATTEMPTS) ? 1.0f : 0.2f;
    }

    // === ACTION IMPLEMENTATIONS ===

    void DoPatrol() => rb.velocity = new Vector2(dir * patrolSpeed, rb.velocity.y);

    void DoPatrolJump()
    {
        if (isGrounded && Time.time - lastJumpTime > jumpCooldown)
        {
            PerformJump(dir);
        }
    }

    void DoTurnAround()
    {
        dir *= -1f;
        Flip();
    }

    void DoChase()
    {
        float direction = Mathf.Sign(player.position.x - transform.position.x);
        dir = direction;
        if ((direction > 0 && faceRight < 0) || (direction < 0 && faceRight > 0)) Flip();
        rb.velocity = new Vector2(direction * chaseSpeed, rb.velocity.y);
    }

    void DoChaseJump()
    {
        if (isGrounded && Time.time - lastJumpTime > jumpCooldown)
        {
            float direction = Mathf.Sign(player.position.x - transform.position.x);
            PerformJump(direction);
        }
    }

    void DoWallJump()
    {
        if (isWallSliding && wallJumpTimer <= 0)
        {
            wallJumpTimer = 0.5f;
            lastJumpTime = Time.time;
            float jumpDir = -transform.localScale.x;
            rb.velocity = new Vector2(jumpDir * wallJumpDirection.x, wallJumpDirection.y);
        }
    }

    void DoJumpThroughPlatform()
    {
        if (currentPlatform != null && enemyCollider != null)
        {
            StartCoroutine(PassThroughPlatform());
        }
    }

    void DoEscapeJump()
    {
        if (isGrounded)
        {
            rb.velocity = new Vector2(dir * chaseSpeed, jumpForce * escapeJumpForceMultiplier);
            escapeAttempts++;
            Invoke(nameof(ResetEscapeState), 1f);
        }
    }

    void DoEscapeTeleport()
    {
        Debug.LogWarning($"[ESCAPE] {name} teleporting as last resort!");
        transform.position = new Vector3(
            player.position.x + (faceRight > 0 ? -2f : 2f),
            player.position.y + 3f,
            transform.position.z);
        ResetEscapeState();
    }

    void ResetEscapeState()
    {
        isStuck = false;
        escapeAttempts = 0;
        currentState = (Vector2.Distance(transform.position, player.position) < chaseRange)
            ? State.Chase : State.Patrol;
    }

    // === UTILITY HELPERS ===

    bool IsSpaceAhead()
    {
        RaycastHit2D space = Physics2D.Raycast(
            transform.position + new Vector3(dir * 0.5f, 0.5f),
            new Vector2(dir, 0), wallCheckDistance, groundLayer);
        return space.collider == null;
    }

    bool CanSeePlayer()
    {
        if (player == null) return false;
        Vector2 eye = (Vector2)transform.position + new Vector2(0, 0.4f);
        RaycastHit2D hit = Physics2D.Linecast(eye, player.position, groundLayer);
        Debug.DrawLine(eye, player.position, hit.collider ? Color.red : Color.green, 0.1f);
        return hit.collider == null;
    }

    bool isBlocked()
    {
        return Physics2D.Raycast(
            transform.position + new Vector3(dir * 0.5f, 0),
            new Vector2(dir, 0), wallCheckDistance, groundLayer).collider != null;
    }

    bool IsEdgeAhead()
    {
        return Physics2D.Raycast(
            transform.position + new Vector3(dir * 0.6f, 0) + Vector3.down * 0.8f,
            Vector2.down, groundCheckDistance, groundLayer).collider == null;
    }

    void PerformJump(float direction)
    {
        lastJumpTime = Time.time;
        rb.AddForce(new Vector2(direction * jumpForce, jumpForce), ForceMode2D.Impulse);
    }

    void Flip()
    {
        faceRight = -faceRight;
        transform.localScale = new Vector3(
            faceRight > 0 ? Mathf.Abs(transform.localScale.x) : -Mathf.Abs(transform.localScale.x),
            transform.localScale.y, transform.localScale.z);
    }

    IEnumerator PassThroughPlatform()
    {
        if (currentPlatform != null && enemyCollider != null)
        {
            Physics2D.IgnoreCollision(enemyCollider, currentPlatform, true);
            yield return new WaitForSeconds(0.3f);
            if (currentPlatform != null && enemyCollider != null)
                Physics2D.IgnoreCollision(enemyCollider, currentPlatform, false);
        }
    }

    // === STUCK DETECTION ===

    void CheckIfStuck()
    {
        float moved = Vector3.Distance(transform.position, lastPosition);
        if (isGrounded && Mathf.Abs(rb.velocity.y) < 0.1f && moved < 0.01f)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer >= stuckThreshold) isStuck = true;
        }
        else
        {
            stuckTimer = 0f;
            isStuck = false;
        }
        lastPosition = transform.position;
    }

    // === DEBUG ===

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = currentState == State.Chase ? Color.red :
                       currentState == State.Escape ? Color.yellow : Color.green;
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        if (isStuck)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.6f);
        }
    }
}