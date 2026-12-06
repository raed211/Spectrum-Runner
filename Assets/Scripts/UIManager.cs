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
    public GameObject pausePanel;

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
    private bool isPaused;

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
        EnsurePausePanel();
        ShowStart();
    }

    public void ShowStart()
    {
        Time.timeScale = 0f;
        isPaused = false;
        SetPanel(startPanel, true);
        SetPanel(hudPanel, false);
        SetPanel(winPanel, false);
        SetPanel(losePanel, false);
        SetPanel(pausePanel, false);
        Refresh(GameManager.Instance);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        Refresh(GameManager.Instance);

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) ResumeGame();
            else TryPause();
        }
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
        SetPanel(pausePanel, false);
        isPaused = false;
        Time.timeScale = 1f;
        GameManager.Instance?.StartRun();
    }

    public void TryPause()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.hasStarted || gm.isGameOver) return;
        if (pausePanel == null) EnsurePausePanel();
        isPaused = true;
        SetPanel(pausePanel, true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;
        SetPanel(pausePanel, false);
        Time.timeScale = 1f;
    }

    public void OnResumeButtonClicked() => ResumeGame();

    public void OnRetryButtonClicked()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void OnExitButtonClicked()
    {
        isPaused = false;
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowWinPanel(int cores, float timeLeft, int score)
    {
        isPaused = false;
        SetPanel(pausePanel, false);
        SetPanel(hudPanel, false);
        SetPanel(winPanel, true);
        SetPanel(losePanel, false);
        if (winStatsText != null)
            winStatsText.text = $"Spectrum clear!\nBalls: {cores}\nTime Left: {Mathf.CeilToInt(timeLeft)}s\nScore: {score}";
        Time.timeScale = 0f;
    }

    public void ShowLosePanel(string reason, int score, int cores)
    {
        isPaused = false;
        SetPanel(pausePanel, false);
        SetPanel(hudPanel, false);
        SetPanel(losePanel, true);
        SetPanel(winPanel, false);
        if (loseReasonText != null)
            loseReasonText.text = $"{reason}\nScore: {score}  Balls: {cores}\nPress Restart";
        Time.timeScale = 0f;
    }

    public void OnRestartButtonClicked()
    {
        isPaused = false;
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

    private void EnsurePausePanel()
    {
        if (pausePanel != null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        TMP_FontAsset font = null;
        var anyTmp = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (anyTmp != null && anyTmp.Length > 0) font = anyTmp[0].font;

        pausePanel = new GameObject("PausePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pausePanel.transform.SetParent(canvas.transform, false);
        var panelRt = pausePanel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        pausePanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        var box = new GameObject("PauseBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        box.transform.SetParent(pausePanel.transform, false);
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(420f, 360f);
        boxRt.anchoredPosition = Vector2.zero;
        box.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.2f, 0.95f);

        CreateTmpText(box.transform, "PauseTitle", "PAUSED", font, 48, FontStyles.Bold, new Vector2(0f, 120f), new Vector2(360f, 70f), Color.white);

        CreateButton(box.transform, "ContinueButton", "Continue", font, new Vector2(0f, 30f), OnResumeButtonClicked);
        CreateButton(box.transform, "RetryButton", "Retry", font, new Vector2(0f, -50f), OnRetryButtonClicked);
        CreateButton(box.transform, "ExitButton", "Exit", font, new Vector2(0f, -130f), OnExitButtonClicked);

        pausePanel.SetActive(false);
    }

    private void CreateTmpText(Transform parent, string name, string text, TMP_FontAsset font, float size, FontStyles style, Vector2 pos, Vector2 sizeDelta, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        if (font != null) t.font = font;
    }

    private void CreateButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(260f, 58f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        var t = textGo.GetComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 30;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        t.raycastTarget = false;
        if (font != null) t.font = font;
    }

    private static void SetPanel(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }
}
