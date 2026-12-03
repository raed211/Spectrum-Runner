using UnityEngine;

public enum ObstacleType
{
    ColorGate,
    NeutralBarrier,
    EnergyCore,
    ExitPortal
}

[RequireComponent(typeof(Collider))]
public class Obstacle : MonoBehaviour
{
    [Header("Obstacle Settings")]
    public ObstacleType type = ObstacleType.ColorGate;
    public RunnerColor requiredColor = RunnerColor.Red;
    public int scoreValue = 1;

    [Header("Behavior")]
    public bool destroyOnCollect = false;
    public bool disableOnTrigger = true;
    public float destroyDelay = 0.1f;

    private bool triggered;

    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnValidate()
    {
        // Keep visual in sync in editor when possible
        var r = GetComponent<Renderer>();
        if (r != null && (type == ObstacleType.ColorGate || type == ObstacleType.EnergyCore))
        {
            // no-op: avoid editing shared materials in editor unexpectedly
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        ColorState colorState = other.GetComponent<ColorState>() ?? other.GetComponentInParent<ColorState>();
        GameManager gm = GameManager.Instance;
        Debug.Log($"Hit: {gameObject.name} | type: {type}", gameObject);
        switch (type)
        {
            case ObstacleType.ColorGate:
                triggered = true;
                if (colorState != null && colorState.currentColor == requiredColor)
                {
                    // Matching color: pass through safely.
                    colorState.PlayMatchEffect();
                    gm?.RegisterGatePass(requiredColor);
                    AnimatePass();
                }
                else
                {
                    // Wrong color: hit.
                    player.TriggerStumble();
                    gm?.TakeDamage("Wrong Color!");
                    AnimateHit();
                }
                break;

            case ObstacleType.NeutralBarrier:
                triggered = true;
                player.TriggerStumble();
                gm?.TakeDamage("Hit Barrier!");
                AnimateHit();
                break;

            case ObstacleType.EnergyCore:
                {
                    // Collect the ball with any color, never damage.
                    triggered = true;
                    var col = GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                    colorState?.PlayMatchEffect();
                    gm?.AddCore(scoreValue);
                    AnimatePass();
                    if (destroyOnCollect) Destroy(gameObject);
                    else gameObject.SetActive(false);
                    break;
                }

            case ObstacleType.ExitPortal:
                triggered = true;
                gm?.ReachExit();
                break;
        }

        if (disableOnTrigger && type != ObstacleType.EnergyCore)
        {
            // Disable collider to prevent double-trigger, keep visuals for feedback.
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }
    }

    private void AnimatePass()
    {
        // Quick scale punch + fade cue via local scale; lightweight, no dependency.
        var pulse = GetComponent<ObstacleMotion>();
        if (pulse != null) pulse.Pulse();
    }

    private void AnimateHit()
    {
        var pulse = GetComponent<ObstacleMotion>();
        if (pulse != null) pulse.Shake();
    }
}
