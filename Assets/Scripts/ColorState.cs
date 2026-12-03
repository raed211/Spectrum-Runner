using UnityEngine;

public enum RunnerColor
{
    Red,
    Blue,
    Green
}

public class ColorState : MonoBehaviour
{
    [Header("Current State")]
    public RunnerColor currentColor = RunnerColor.Red;

    [Header("Visual References")]
    public TrailRenderer trailRenderer;
    public ParticleSystem burstParticles;
    public Renderer[] tintRenderers; // Optional extra renderers (suit/glow pieces)
    public Light colorLight;

    [Header("Audio")]
    public AudioSource sfxSource;
    public AudioClip switchColorClip;

    [Header("Feedback")]
    public float colorFlashDuration = 0.12f;

    private float flashTimer;
    private static readonly RunnerColor[] Colors = { RunnerColor.Red, RunnerColor.Blue, RunnerColor.Green };

    void Start()
    {
        if (trailRenderer == null) trailRenderer = GetComponentInChildren<TrailRenderer>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        if (burstParticles == null) burstParticles = GetComponentInChildren<ParticleSystem>();
        ApplyColorVisuals();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Keypad1))
            SetColor(RunnerColor.Red);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Keypad2))
            SetColor(RunnerColor.Blue);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Keypad3))
            SetColor(RunnerColor.Green);

        // Optional quick-cycle for controller/keyboard flow
        if (Input.GetKeyDown(KeyCode.Q)) CycleColor(-1);
        if (Input.GetKeyDown(KeyCode.E)) CycleColor(1);

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(flashTimer / Mathf.Max(0.0001f, colorFlashDuration));
            if (colorLight != null) colorLight.intensity = Mathf.Lerp(1.2f, 2.8f, t);
        }
    }

    public void CycleColor(int direction)
    {
        int idx = (int)currentColor;
        idx = (idx + direction + Colors.Length) % Colors.Length;
        SetColor(Colors[idx]);
    }

    public void SetColor(RunnerColor newColor)
    {
        if (currentColor == newColor) return;
        currentColor = newColor;
        ApplyColorVisuals();
        flashTimer = colorFlashDuration;

        if (sfxSource != null && switchColorClip != null)
            sfxSource.PlayOneShot(switchColorClip, 0.9f);

        if (UIManager.Instance != null)
            UIManager.Instance.PulseColor();
    }

    public static Color ToUnityColor(RunnerColor c)
    {
        switch (c)
        {
            case RunnerColor.Red: return Color.red;
            case RunnerColor.Blue: return Color.blue;
            case RunnerColor.Green: return Color.green;
            default: return Color.white;
        }
    }

    public Color GetUnityColor() => ToUnityColor(currentColor);

    private void ApplyColorVisuals()
    {
        Color activeColor = GetUnityColor();

        if (trailRenderer != null)
        {
            trailRenderer.startColor = activeColor;
            trailRenderer.endColor = new Color(activeColor.r, activeColor.g, activeColor.b, 0f);
        }

        if (burstParticles != null)
        {
            var main = burstParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(activeColor, new Color(activeColor.r, activeColor.g, activeColor.b, 0f));
        }

        if (colorLight != null)
        {
            colorLight.color = activeColor;
            colorLight.intensity = 1.2f;
        }

        if (tintRenderers != null)
        {
            foreach (var r in tintRenderers)
            {
                if (r == null) continue;
                // Use material instance for runtime tinting without editing shared asset permanently.
                if (r.material.HasProperty("_Color")) r.material.color = Color.Lerp(r.material.color, activeColor, 0.65f);
                if (r.material.HasProperty("_EmissionColor"))
                {
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", activeColor * 0.35f);
                }
            }
        }
    }

    public void PlayMatchEffect()
    {
        if (burstParticles != null)
        {
            var main = burstParticles.main;
            Color c = GetUnityColor();
            main.startColor = new ParticleSystem.MinMaxGradient(c, Color.white);
            burstParticles.Play();
        }
        flashTimer = colorFlashDuration;
    }
}
