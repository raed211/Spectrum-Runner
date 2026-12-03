using UnityEngine;

public class ObstacleMotion : MonoBehaviour
{
    [Header("Idle Motion")]
    public bool spin = false;
    public Vector3 spinSpeed = new Vector3(0f, 90f, 0f);
    public bool bob = false;
    public float bobAmplitude = 0.15f;
    public float bobSpeed = 2f;
    public bool pulse = false;
    public float pulseAmount = 0.05f;
    public float pulseSpeed = 2.5f;

    [Header("Towards Player Feel")]
    public bool moveTowardPlayer = false;
    public float extraApproachSpeed = 0f; // added on top of player movement illusion, use sparingly
    public float destroyBehindZ = -10f;

    [Header("Feedback")]
    public float feedbackDuration = 0.2f;

    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;
    private float phase;
    private float feedbackTimer;
    private Vector3 feedbackScale = Vector3.one;
    private Vector3 shakeOffset;

    void Start()
    {
        baseLocalPos = transform.localPosition;
        baseLocalScale = transform.localScale;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (spin)
            transform.Rotate(spinSpeed * dt, Space.Self);

        Vector3 pos = baseLocalPos;
        if (bob)
            pos.y += Mathf.Sin((Time.time + phase) * bobSpeed) * bobAmplitude;
        if (moveTowardPlayer && extraApproachSpeed > 0f)
        {
            baseLocalPos += Vector3.back * extraApproachSpeed * dt;
            pos = baseLocalPos;
            if (bob) pos.y += Mathf.Sin((Time.time + phase) * bobSpeed) * bobAmplitude;
            if (transform.position.z < destroyBehindZ) Destroy(gameObject);
        }

        transform.localPosition = pos + shakeOffset;

        Vector3 scale = baseLocalScale;
        if (pulse)
        {
            float s = 1f + Mathf.Sin((Time.time + phase) * pulseSpeed) * pulseAmount;
            scale = Vector3.Scale(baseLocalScale, new Vector3(s, s, s));
        }
        if (feedbackTimer > 0f)
        {
            feedbackTimer -= dt;
            float p = feedbackTimer / feedbackDuration;
            scale = Vector3.Scale(scale, Vector3.Lerp(Vector3.one, feedbackScale, p));
            shakeOffset = Random.insideUnitSphere * 0.08f * p;
            shakeOffset.z = 0f;
        }
        else
        {
            shakeOffset = Vector3.zero;
        }
        transform.localScale = scale;
    }

    public void Pulse()
    {
        feedbackScale = Vector3.one * 1.25f;
        feedbackTimer = feedbackDuration;
    }

    public void Shake()
    {
        feedbackScale = new Vector3(1.1f, 0.9f, 1.1f);
        feedbackTimer = feedbackDuration;
    }
}
