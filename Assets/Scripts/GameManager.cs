using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Rules")]
    public float timeRemaining = 60f;
    public int shields = 3;
    public int maxShields = 3;
    public int coresCollected = 0;
    public int requiredCores = 5;
    public int score = 0;
    public int matchStreak = 0;

    [Header("Runtime")]
    public bool isGameOver = false;
    public bool hasStarted = false;
    public bool hasWon = false;

    [Header("References")]
    public PlayerController player;
    public UIManager uiManager;
    public AudioSource sfxSource;
    public AudioSource musicSource;

    [Header("Audio Clips")]
    public AudioClip corePickupClip;
    public AudioClip damageClip;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip matchClip;

    public bool IsRunning => hasStarted && !isGameOver;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        RefreshUI();
    }

    void Update()
    {
        if (!IsRunning) return;

        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            LoseGame("Time Ran Out!");
        }
    }

    public void StartRun()
    {
        hasStarted = true;
        isGameOver = false;
        hasWon = false;
        if (musicSource != null && !musicSource.isPlaying) musicSource.Play();
        RefreshUI();
    }

    public void AddCore(int amount = 1)
    {
        if (isGameOver) return;
        coresCollected += Mathf.Max(0, amount);
        score += 25 * Mathf.Max(1, amount);
        PlaySfx(corePickupClip, 0.95f);
        matchStreak++;
        uiManager?.ShowMatchFeedback(RunnerColor.Red, matchStreak); // feedback reused
        RefreshUI();

        if (coresCollected >= requiredCores)
            WinGame();
    }

    public void RegisterGatePass(RunnerColor color)
    {
        if (isGameOver) return;
        matchStreak++;
        score += (5 + matchStreak);
        PlaySfx(matchClip != null ? matchClip : corePickupClip, 0.75f);
        uiManager?.ShowMatchFeedback(color, matchStreak);
        RefreshUI();
    }

    public void TakeDamage(string reason = "Hit!")
    {
        if (isGameOver) return;
        matchStreak = 0;
        shields = Mathf.Max(0, shields - 1);
        PlaySfx(damageClip, 1f);
        uiManager?.ShowDamageFeedback(reason);
        RefreshUI();

        if (shields <= 0)
            LoseGame("Out of Shields!");
    }

    public void ReachExit()
    {
        if (isGameOver) return;
        // Endless mode: win happens when enough balls are collected.
        if (coresCollected >= requiredCores) WinGame();
    }

    private void WinGame()
    {
        if (isGameOver) return;
        isGameOver = true;
        hasWon = true;
        PlaySfx(winClip, 1f);
        if (musicSource != null) musicSource.Stop();
        if (player != null) player.TriggerVictory();
        if (uiManager != null) uiManager.ShowWinPanel(coresCollected, timeRemaining, score);
    }

    private void LoseGame(string reason)
    {
        if (isGameOver) return;
        isGameOver = true;
        hasWon = false;
        PlaySfx(loseClip, 1f);
        if (musicSource != null) musicSource.Stop();
        if (player != null) player.StopMovement();
        if (uiManager != null) uiManager.ShowLosePanel(reason, score, coresCollected);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;
        hasStarted = false;
        isGameOver = false;
        uiManager?.ShowStart();
    }

    private void RefreshUI()
    {
        if (uiManager != null) uiManager.Refresh(this);
    }

    private void PlaySfx(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (sfxSource != null) sfxSource.PlayOneShot(clip, volume);
        else AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : transform.position, volume);
    }
}
