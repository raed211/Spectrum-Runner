using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    public GameObject startPanel;
    public GameObject hudPanel;
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("HUD Elements")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI shieldsText;
    public TextMeshProUGUI coresText;
    public TextMeshProUGUI colorText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI streakText;
    public Image colorBadge;
    public Image damageFlash;

    [Header("End Screen Texts")]
    public TextMeshProUGUI winStatsText;
    public TextMeshProUGUI loseReasonText;

    [Header("Player Reference")]
    public ColorState playerColorState;

    [Header("Feedback")]
    public float pulseScale = 1.2f;
    public float pulseDuration = 0.12f;
    public float damageFlashAlpha = 0.35f;

    private Coroutine pulseRoutine;
    private Coroutine damageRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (playerColorState == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerColorState = p.GetComponent<ColorState>();
        }
        ShowStart();
    }

    public void ShowStart()
    {
        Time.timeScale = 0f;
        SetPanel(startPanel, true);
        SetPanel(hudPanel, false);
        SetPanel(winPanel, false);
        SetPanel(losePanel, false);
        Refresh(GameManager.Instance);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        Refresh(GameManager.Instance);
    }

    public void Refresh(GameManager gm)
    {
        if (gm == null) return;
        if (timerText != null) timerText.text = $"TIME: {Mathf.CeilToInt(gm.timeRemaining)}s";
        if (shieldsText != null) shieldsText.text = $"SHIELDS: {gm.shields}";
        if (coresText != null) coresText.text = $"BALLS: {gm.coresCollected}/{gm.requiredCores}";
        if (scoreText != null) scoreText.text = $"SCORE: {gm.score}";
        if (streakText != null) streakText.text = gm.matchStreak > 1 ? $"STREAK x{gm.matchStreak}" : "";
        UpdateColorDisplay();
    }

    private void UpdateColorDisplay()
    {
        if (playerColorState == null) return;
        Color c = playerColorState.GetUnityColor();
        string name = playerColorState.currentColor.ToString().ToUpper();
        int idx = (int)playerColorState.currentColor + 1;
        if (colorText != null) colorText.text = $"[{idx}] {name}";
        if (colorBadge != null) colorBadge.color = c;
    }

    public void OnPlayButtonClicked()
    {
        SetPanel(startPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(winPanel, false);
        SetPanel(losePanel, false);
        Time.timeScale = 1f;
        GameManager.Instance?.StartRun();
    }

    public void ShowWinPanel(int cores, float timeLeft, int score)
    {
        SetPanel(hudPanel, false);
        SetPanel(winPanel, true);
        SetPanel(losePanel, false);
        if (winStatsText != null)
            winStatsText.text = $"Spectrum clear!\nBalls: {cores}\nTime Left: {Mathf.CeilToInt(timeLeft)}s\nScore: {score}";
        Time.timeScale = 0f;
    }

    public void ShowLosePanel(string reason, int score, int cores)
    {
        SetPanel(hudPanel, false);
        SetPanel(losePanel, true);
        SetPanel(winPanel, false);
        if (loseReasonText != null)
            loseReasonText.text = $"{reason}\nScore: {score}  Balls: {cores}\nPress Restart";
        Time.timeScale = 0f;
    }

    public void OnRestartButtonClicked()
    {
        Time.timeScale = 1f;
        GameManager.Instance?.RestartLevel();
    }

    public void PulseColor()
    {
        if (colorBadge == null) return;
        if (pulseRoutine != null) StopCoroutine(pulseRoutine);
        pulseRoutine = StartCoroutine(Pulse(colorBadge.rectTransform));
    }

    public void ShowMatchFeedback(RunnerColor color, int streak)
    {
        PulseColor();
        if (streakText != null) streakText.text = streak > 1 ? $"STREAK x{streak}!" : "MATCH!";
    }

    public void ShowDamageFeedback(string reason)
    {
        if (damageFlash == null || !damageFlash.gameObject.activeInHierarchy) return;
        if (damageRoutine != null) StopCoroutine(damageRoutine);
        damageRoutine = StartCoroutine(DamageFlashRoutine());
    }

    private IEnumerator Pulse(RectTransform target)
    {
        if (target == null) yield break;
        Vector3 baseScale = Vector3.one;
        float t = 0f;
        while (t < pulseDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = t / pulseDuration;
            float s = p < 0.5f ? Mathf.Lerp(1f, pulseScale, p * 2f) : Mathf.Lerp(pulseScale, 1f, (p - 0.5f) * 2f);
            target.localScale = baseScale * s;
            yield return null;
        }
        target.localScale = baseScale;
    }

    private IEnumerator DamageFlashRoutine()
    {
        Color c = new Color(1f, 0f, 0f, damageFlashAlpha);
        damageFlash.color = c;
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(damageFlashAlpha, 0f, t / 0.25f);
            damageFlash.color = c;
            yield return null;
        }
        c.a = 0f;
        damageFlash.color = c;
    }

    private static void SetPanel(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }
}
