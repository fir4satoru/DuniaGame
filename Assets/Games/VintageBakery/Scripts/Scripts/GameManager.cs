using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace VintageBakery
{
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Status Game")]
    public int score = 0;
    public int lives = 3;
    private bool isGameOver = false;
    private bool isPaused = false;

    [Header("UI Elements")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI finalScoreText;
    public Image[] hearts;
    public GameObject startMenuPanel; // Panel Menu Awal (Play)
    public GameObject pausePanel;     // Panel Pause (Resume & Respawn)
    public GameObject gameOverPanel;  // Panel Game Over

    [Header("UI Buttons")]
    public Button playButton;
    public Button pauseButton;
    public Button resumeButton;
    public Button respawnButton;
    public Button gameOverRestartButton;

    [Header("Audio Vintage")]
    public AudioSource sfxSource;
    public AudioSource bgmSource;
    public AudioClip bgmClip;
    public AudioClip catchGoodSound;
    public AudioClip catchBadSound;
    public AudioClip coinSound;
    public AudioClip gameOverSound;
    public AudioClip buttonClickSound;

    void Awake()
    {
        Time.timeScale = 1f;
        if (instance == null) instance = this;
        else if (instance != this) Destroy(gameObject);

        SetupAudioAutomatically();
    }

    void SetupAudioAutomatically()
    {
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        sfxSource.enabled = true;
        sfxSource.mute = false;
        sfxSource.volume = 1.0f;

        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.volume = 0.35f;
        }

        if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("VintageBakery/Audio/bgm_bakery");
        if (catchGoodSound == null) catchGoodSound = Resources.Load<AudioClip>("VintageBakery/Audio/sfx_catch_good");
        if (catchBadSound == null) catchBadSound = Resources.Load<AudioClip>("VintageBakery/Audio/sfx_catch_bad");
        if (catchBadSound == null) catchBadSound = CreateProceduralBadSFX();
        if (coinSound == null) coinSound = CreateProceduralCoinSFX();
        if (gameOverSound == null) gameOverSound = Resources.Load<AudioClip>("VintageBakery/Audio/sfx_gameover");
    }

    void Start()
    {
        AutoFindUI();

        // Hubungkan tombol UI secara otomatis lewat kode
        if (playButton != null) playButton.onClick.AddListener(StartGame);
        if (pauseButton != null) pauseButton.onClick.AddListener(PauseGame);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (respawnButton != null) respawnButton.onClick.AddListener(RestartGame);
        if (gameOverRestartButton != null) gameOverRestartButton.onClick.AddListener(RestartGame);

        UpdateUI();

        // Jika startMenuPanel tidak dipasang, tidak aktif, atau baru saja Restart, langsung mulai bermain
        if (startMenuPanel == null || !startMenuPanel.activeSelf || PlayerPrefs.GetInt("IsRestarting", 0) == 1)
        {
            PlayerPrefs.SetInt("IsRestarting", 0);
            StartGame();
        }
        else
        {
            // Tampilkan Menu Utama saat pertama kali dibuka
            Time.timeScale = 0f;
            isPaused = false;
            isGameOver = false;

            startMenuPanel.SetActive(true);
            if (playButton != null) playButton.gameObject.SetActive(true);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (pauseButton != null) pauseButton.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            if (bgmSource != null) bgmSource.Pause();
        }
    }

    // Fungsi Tombol PLAY
    public void StartGame()
    {
        PlayButtonClick();
        Time.timeScale = 1f;
        isPaused = false;
        isGameOver = false;

        if (startMenuPanel != null) startMenuPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (bgmSource != null)
        {
            if (bgmClip != null && bgmSource.clip != bgmClip)
                bgmSource.clip = bgmClip;
            bgmSource.loop = true;
            if (!bgmSource.isPlaying)
                bgmSource.Play();
        }
    }

    // Fungsi Tombol PAUSE
    public void PauseGame()
    {
        if (isGameOver) return;
        PlayButtonClick();
        isPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (bgmSource != null) bgmSource.Pause();
    }

    // Fungsi Tombol RESUME
    public void ResumeGame()
    {
        PlayButtonClick();
        isPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(true);
        if (bgmSource != null) bgmSource.UnPause();
    }

    // Fungsi Tombol RESTART / RESPAWN / MAIN LAGI
    public void RestartGame()
    {
        PlayButtonClick();
        PlayerPrefs.SetInt("IsRestarting", 1);
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Alias untuk kompatibilitas tombol lama
    public void RespawnGame()
    {
        RestartGame();
    }

    // Fungsi Tombol KEMBALI KE MENU UTAMA (DuniaGame)
    public void BackToMainMenu()
    {
        PlayButtonClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Scene_MainMenu");
    }

    public void CatchGoodItem(int points)
    {
        if (isGameOver || isPaused) return;

        score += points;
        if (sfxSource != null && catchGoodSound != null)
            sfxSource.PlayOneShot(catchGoodSound);

        UpdateUI();
    }

    public void CatchBadItem()
    {
        if (isGameOver || isPaused) return;

        lives--;
        OnBadItemCaught();

        UpdateUI();

        if (lives <= 0)
        {
            GameOver();
        }
    }

    public void CatchCoin(Vector3 worldPos)
    {
        if (isGameOver || isPaused) return;

        if (coinSound == null) coinSound = CreateProceduralCoinSFX();
        if (sfxSource != null && coinSound != null)
            sfxSource.PlayOneShot(coinSound, 1.0f);

        score += 50;
        VintageCoin.ShowFloatingText(worldPos, "+50!");

        UpdateUI();
    }

    void UpdateUI()
    {
        if (scoreText != null) scoreText.text = "Skor: " + score;

        if (hearts != null)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] != null)
                {
                    hearts[i].enabled = (i < lives);
                }
            }
        }
    }

    void GameOver()
    {
        isGameOver = true;
        Time.timeScale = 0f;

        if (bgmSource != null) bgmSource.Pause();
        if (sfxSource != null && gameOverSound != null)
            sfxSource.PlayOneShot(gameOverSound);

        if (finalScoreText != null) finalScoreText.text = "Skor Akhir: " + score;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void OnBadItemCaught()
    {
        if (CameraShake.instance == null && Camera.main != null)
            Camera.main.gameObject.AddComponent<CameraShake>();

        if (CameraShake.instance != null)
            CameraShake.instance.Shake(0.2f, 0.15f);

        PlayBadSound();
    }

    public void PlayBadSound()
    {
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        if (catchBadSound == null)
            catchBadSound = Resources.Load<AudioClip>("VintageBakery/Audio/sfx_catch_bad");
        if (catchBadSound == null)
            catchBadSound = CreateProceduralBadSFX();

        sfxSource.enabled = true;
        sfxSource.mute = false;
        sfxSource.volume = 1.0f;

        if (catchBadSound != null)
            sfxSource.PlayOneShot(catchBadSound, 1.0f);
    }

    AudioClip CreateProceduralBadSFX()
    {
        int sampleRate = 22050;
        float duration = 0.35f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-6.0f * t);
            float wave = Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.6f
                       + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.4f;
            samples[i] = Mathf.Clamp(wave * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralBadSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateProceduralCoinSFX()
    {
        int sampleRate = 22050;
        float duration = 0.32f;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        int half = sampleCount / 2;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float localT = i < half ? t : (float)(i - half) / sampleRate;
            float freq = i < half ? 1318.51f : 1760.00f; // E6 -> A6 (ding-ding!)
            float env = Mathf.Exp(-10.0f * localT);
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                       + Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.25f;
            samples[i] = Mathf.Clamp(wave * env, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("ProceduralCoinSFX", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void PlayButtonClick()
    {
        if (sfxSource != null && buttonClickSound != null)
            sfxSource.PlayOneShot(buttonClickSound);
    }

    void AutoFindUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        Transform[] allTransforms = canvas != null
            ? canvas.GetComponentsInChildren<Transform>(true)
            : new Transform[0];

        if (startMenuPanel == null) startMenuPanel = FindInTransforms(allTransforms, "StartMenuPanel");
        if (pausePanel == null) pausePanel = FindInTransforms(allTransforms, "PausePanel");
        if (gameOverPanel == null) gameOverPanel = FindInTransforms(allTransforms, "GameOverPanel");

        if (playButton == null) playButton = FindButtonInTransforms(allTransforms, "PlayButton");
        if (pauseButton == null) pauseButton = FindButtonInTransforms(allTransforms, "PauseButton");
        if (resumeButton == null) resumeButton = FindButtonInTransforms(allTransforms, "ResumeButton");
        if (respawnButton == null) respawnButton = FindButtonInTransforms(allTransforms, "RespawnButton");
    }

    GameObject FindInTransforms(Transform[] transforms, string targetName)
    {
        foreach (Transform t in transforms)
        {
            if (t.name == targetName) return t.gameObject;
        }
        return GameObject.Find(targetName);
    }

    Button FindButtonInTransforms(Transform[] transforms, string targetName)
    {
        GameObject obj = FindInTransforms(transforms, targetName);
        return obj != null ? obj.GetComponent<Button>() : null;
    }
}
}
