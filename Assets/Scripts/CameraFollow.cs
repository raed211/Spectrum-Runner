using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 offset = new Vector3(0f, 4.5f, -8f);
    public float smoothPosition = 8f;
    public float smoothRotation = 6f;
    public bool lookAtTarget = true;
    public Vector3 lookOffset = new Vector3(0f, 1.2f, 6f);

    [Header("Feel")]
    public float baseFov = 60f;
    public float speedFovMax = 72f;
    public float speedForMaxFov = 24f;
    public float shakeDamping = 8f;

    private Camera cam;
    private float shakeAmount;
    private float shakeTime;
    private Vector3 shakeOffset;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null) baseFov = cam.fieldOfView;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
            if (target == null) return;
        }

        Vector3 desired = target.position + offset;
        // Keep camera from drifting too much in X, but follow lane slightly.
        desired.x = Mathf.Lerp(transform.position.x, target.position.x * 0.35f, Time.deltaTime * smoothPosition);
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothPosition * Time.deltaTime));
        transform.position += shakeOffset;

        if (lookAtTarget)
        {
            Vector3 lookPoint = target.position + lookOffset;
            Quaternion rot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-smoothRotation * Time.deltaTime));
        }

        if (cam != null)
        {
            var pc = target.GetComponent<PlayerController>();
            float speed = pc != null ? pc.CurrentSpeed : 14f;
            float t = Mathf.InverseLerp(0f, speedForMaxFov, speed);
            float targetFov = Mathf.Lerp(baseFov, speedFovMax, t);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 3f);
        }

        UpdateShake();
    }

    public void Shake(float amount = 0.2f, float duration = 0.2f)
    {
        shakeAmount = Mathf.Max(shakeAmount, amount);
        shakeTime = Mathf.Max(shakeTime, duration);
    }

    private void UpdateShake()
    {
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            shakeOffset = Random.insideUnitSphere * shakeAmount;
            shakeOffset.z *= 0.2f;
            shakeAmount = Mathf.Lerp(shakeAmount, 0f, Time.deltaTime * shakeDamping);
        }
        else
        {
            shakeOffset = Vector3.zero;
            shakeAmount = 0f;
        }
    }
}
