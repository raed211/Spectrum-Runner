using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed = 14f;
    public float maxForwardSpeed = 24f;
    public float speedRampPerSecond = 0.15f;
    public float laneWidth = 3f; // Lanes at X = -3, 0, +3
    public float laneSwitchSpeed = 12f;
    public float laneLeanAngle = 12f;

    [Header("Jump / Ground")]
    public float jumpForce = 7.5f;
    public float groundCheckDistance = 0.2f;
    public LayerMask groundMask = ~0;

    [Header("Slide")]
    public float slideDuration = 0.75f;
    public float slideColliderHeightMultiplier = 0.5f;
    public float slideColliderCenterYOffset = -0.5f;

    [Header("References")]
    public Animator animator;
    public AudioSource sfxSource;
    public AudioClip jumpClip;
    public AudioClip slideClip;
    public AudioClip landClip;
    public AudioClip laneClip;
    public Transform visualRoot; // optional child model to lean

    [Header("Feel")]
    public float stumbleLockDuration = 0.35f;

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;
    private int currentLane = 1; // 0=Left,1=Center,2=Right
    private bool isSliding;
    private bool canMove = true;
    private bool wasGrounded;
    private bool stumbleLocked;
    private float originalColliderHeight;
    private Vector3 originalColliderCenter;
    private Vector3 visualDefaultLocalEuler;
    private float targetLean;

    public bool CanMove => canMove;
    public bool IsSliding => isSliding;
    public int CurrentLane => currentLane;
    public float CurrentSpeed => forwardSpeed;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();
        originalColliderHeight = capsuleCollider.height;
        originalColliderCenter = capsuleCollider.center;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        if (visualRoot == null && animator != null) visualRoot = animator.transform;
        if (visualRoot != null) visualDefaultLocalEuler = visualRoot.localEulerAngles;

        // Hide primitive capsule mesh if there's a character model child.
        var mr = GetComponent<MeshRenderer>();
        if (mr != null && animator != null && animator.transform != transform)
            mr.enabled = false;
    }

    void Update()
    {
        if (!canMove)
        {
            targetLean = Mathf.Lerp(targetLean, 0f, Time.deltaTime * 8f);
            ApplyLean();
            return;
        }

        if (!GameManager.Instance || !GameManager.Instance.IsRunning)
        {
            ApplyLean();
            return;
        }

        forwardSpeed = Mathf.Min(maxForwardSpeed, forwardSpeed + speedRampPerSecond * Time.deltaTime);
        if (animator != null) animator.speed = Mathf.Clamp(forwardSpeed / 14f, 0.8f, 1.6f);

        bool grounded = IsGrounded();
        if (grounded && !wasGrounded)
        {
            if (sfxSource != null && landClip != null) sfxSource.PlayOneShot(landClip, 0.55f);
            if (animator != null) animator.ResetTrigger("Jump");
        }
        wasGrounded = grounded;

        if (!stumbleLocked)
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                ChangeLane(-1);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                ChangeLane(1);

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) && grounded && !isSliding)
                Jump();

            if ((Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) && grounded && !isSliding)
                StartCoroutine(SlideRoutine());
        }

        ApplyLean();
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        if (!canMove || (GameManager.Instance != null && !GameManager.Instance.IsRunning))
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.angularVelocity = Vector3.zero;
            return;
        }

        float targetX = (currentLane - 1) * laneWidth;
        float xDiff = targetX - transform.position.x;
        float lateralSpeed = Mathf.Clamp(xDiff * laneSwitchSpeed, -laneSwitchSpeed * laneWidth, laneSwitchSpeed * laneWidth);
        rb.linearVelocity = new Vector3(lateralSpeed, rb.linearVelocity.y, forwardSpeed);
    }

    private void ChangeLane(int delta)
    {
        int next = Mathf.Clamp(currentLane + delta, 0, 2);
        if (next == currentLane) return;
        currentLane = next;
        targetLean = -delta * laneLeanAngle;
        if (sfxSource != null && laneClip != null) sfxSource.PlayOneShot(laneClip, 0.45f);
    }

    private void ApplyLean()
    {
        targetLean = Mathf.Lerp(targetLean, 0f, Time.deltaTime * 6f);
        if (visualRoot == null) return;
        Vector3 e = visualDefaultLocalEuler;
        visualRoot.localEulerAngles = new Vector3(e.x, e.y, targetLean);
    }

    public bool IsGrounded()
    {
        // Raycast from capsule center down; fallback to old height check.
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        float dist = (capsuleCollider != null ? capsuleCollider.height * 0.5f : 1f) + groundCheckDistance;
        if (Physics.Raycast(origin, Vector3.down, dist, groundMask, QueryTriggerInteraction.Ignore))
            return true;
        return transform.position.y <= 1.08f && Mathf.Abs(rb.linearVelocity.y) < 0.15f;
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
        if (animator != null) { animator.ResetTrigger("Slide"); animator.SetTrigger("Jump"); }
        if (sfxSource != null && jumpClip != null) sfxSource.PlayOneShot(jumpClip, 0.85f);
    }

    private IEnumerator SlideRoutine()
    {
        isSliding = true;
        if (animator != null) animator.SetTrigger("Slide");
        if (sfxSource != null && slideClip != null) sfxSource.PlayOneShot(slideClip, 0.8f);

        if (capsuleCollider != null)
        {
            capsuleCollider.height = originalColliderHeight * slideColliderHeightMultiplier;
            capsuleCollider.center = new Vector3(originalColliderCenter.x, originalColliderCenter.y + slideColliderCenterYOffset, originalColliderCenter.z);
        }

        yield return new WaitForSeconds(slideDuration);

        if (capsuleCollider != null)
        {
            capsuleCollider.height = originalColliderHeight;
            capsuleCollider.center = originalColliderCenter;
        }
        isSliding = false;
    }

    public void TriggerStumble()
    {
        if (animator != null) animator.SetTrigger("Stumble");
        if (!stumbleLocked) StartCoroutine(StumbleLock());
    }

    private IEnumerator StumbleLock()
    {
        stumbleLocked = true;
        yield return new WaitForSeconds(stumbleLockDuration);
        stumbleLocked = false;
    }

    public void TriggerVictory()
    {
        canMove = false;
        if (animator != null)
        {
            animator.ResetTrigger("Jump");
            animator.ResetTrigger("Slide");
            animator.ResetTrigger("Stumble");
            animator.SetTrigger("Victory");
            animator.speed = 1f;
        }
        if (rb != null) rb.linearVelocity = Vector3.zero;
    }

    public void StopMovement()
    {
        canMove = false;
        if (animator != null) animator.speed = 0f;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
