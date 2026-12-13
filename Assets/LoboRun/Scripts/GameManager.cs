using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LoboRun
{
    /// <summary>
    /// Mengelola alur utama permainan: skor koin, nyawa, timer, checkpoint,
    /// pause, menang/kalah, UI HUD, dan pemutaran audio.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Referensi Pemain")]
        public Transform playerTransform;
        public Rigidbody2D playerRb;
        public SpriteRenderer playerSprite;

        [Header("Data Permainan")]
        public int coins = 0;
        public int lives = 3;
        public Vector3 respawnPosition = new Vector3(0f, 2f, 0f);

        [Header("Status Permainan")]
        public bool isGameActive = true;
        public bool isPaused = false;
        public bool isInvincible = false;

        [Header("Menu Gabungan Kelompok")]
        public string hubMenuSceneName = "Scene_MainMenu";

        [Header("Referensi UI HUD")]
        public GameObject hudBar;
        public Text coinText;
        public Text livesText;
        public Text timerText;
        public Text checkpointNotificationText;
        public Image[] heartIcons;
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public Button hudPauseButton;

        [Header("Referensi Start Menu")]
        public GameObject startMenuPanel;
        public Button playButton;
        public Button startExitButton;
        public Text startMenuStatusText;

        [Header("Referensi Panel & Tombol UI")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button pauseRestartButton;
        public Button pauseExitButton;
        public Button audioToggleButton;
        public Text audioToggleText;

        public GameObject winPanel;
        public Text winStatsText;
        public Button winRestartButton;
        public Button winExitButton;

        public GameObject gameOverPanel;
        public Text gameOverStatsText;
        public Button gameOverRestartButton;
        public Button gameOverExitButton;

        [Header("Audio Manager Sederhana")]
        public AudioSource bgmSource;
        public AudioSource sfxSource;
        public AudioClip bgmClip;
        public AudioClip coinSfx;
        public AudioClip hitSfx;
        public AudioClip checkpointSfx;
        public AudioClip winSfx;
        public AudioClip gameOverSfx;
        public AudioClip clickSfx;

        private float elapsedTime = 0f;
        private Coroutine notificationCoroutine;
        private bool isAudioMuted = false;
        private static bool skipStartMenuOnLoad = false;

        /// <summary>
        /// Menyiapkan Singleton dan memastikan Time.timeScale normal saat scene dimulai.
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
        }

        /// <summary>
        /// Menghubungkan tombol UI secara runtime, menyembunyikan panel, dan memulai BGM.
        /// </summary>
        private void Start()
        {
            // Saat scene pertama kali dimuat, tampilkan Start Menu dan jeda game
            Time.timeScale = 0f;
            isGameActive = false;
            isPaused = false;
            isInvincible = false;

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(StartGame);
            }

            if (startExitButton != null)
            {
                startExitButton.onClick.RemoveAllListeners();
                startExitButton.onClick.AddListener(ExitToHubMenu);
            }

            if (pauseExitButton != null)
            {
                pauseExitButton.onClick.RemoveAllListeners();
                pauseExitButton.onClick.AddListener(ReturnToStartMenu);
            }

            if (winExitButton != null)
            {
                winExitButton.onClick.RemoveAllListeners();
                winExitButton.onClick.AddListener(ReturnToStartMenu);
            }

            if (gameOverExitButton != null)
            {
                gameOverExitButton.onClick.RemoveAllListeners();
                gameOverExitButton.onClick.AddListener(ReturnToStartMenu);
            }

            if (hudPauseButton != null)
            {
                hudPauseButton.onClick.RemoveAllListeners();
                hudPauseButton.onClick.AddListener(() => { PlaySfx(clickSfx); TogglePause(); });
            }

            if (audioToggleButton != null)
            {
                audioToggleButton.onClick.RemoveAllListeners();
                audioToggleButton.onClick.AddListener(() => { PlaySfx(clickSfx); ToggleAudio(); });
            }

            // Hubungkan tombol UI di runtime agar 100% berfungsi setelah auto-build
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(() => { PlaySfx(clickSfx); TogglePause(); });
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveAllListeners();
                pauseRestartButton.onClick.AddListener(() => { PlaySfx(clickSfx); RestartGame(); });
            }

            if (winRestartButton != null)
            {
                winRestartButton.onClick.RemoveAllListeners();
                winRestartButton.onClick.AddListener(() => { PlaySfx(clickSfx); RestartGame(); });
            }

            if (gameOverRestartButton != null)
            {
                gameOverRestartButton.onClick.RemoveAllListeners();
                gameOverRestartButton.onClick.AddListener(() => { PlaySfx(clickSfx); RestartGame(); });
            }

            // Sembunyikan semua panel pop-up terlebih dahulu
            if (startMenuStatusText != null) startMenuStatusText.text = "";
            if (pausePanel != null) pausePanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (checkpointNotificationText != null) checkpointNotificationText.gameObject.SetActive(false);

            UpdateHUD();

            if (skipStartMenuOnLoad)
            {
                skipStartMenuOnLoad = false;
                StartGame();
            }
            else
            {
                if (startMenuPanel != null) startMenuPanel.SetActive(true);
                if (hudBar != null) hudBar.SetActive(false);
                isGameActive = false;
                Time.timeScale = 0f;
            }
        }

        /// <summary>
        /// Memulai permainan dari Start Menu, menampilkan HUD, dan memutar BGM.
        /// </summary>
        public void StartGame()
        {
            PlaySfx(clickSfx);
            if (startMenuPanel != null) startMenuPanel.SetActive(false);
            if (hudBar != null) hudBar.SetActive(true);

            isGameActive = true;
            isPaused = false;
            Time.timeScale = 1f;

            if (bgmSource != null && bgmClip != null && !bgmSource.isPlaying)
            {
                bgmSource.clip = bgmClip;
                bgmSource.loop = true;
                bgmSource.volume = 0.35f;
                bgmSource.Play();
            }
        }

        /// <summary>
        /// Keluar ke Scene Menu Gabungan kelompok dengan pengecekan keamanan Build Settings.
        /// </summary>
        public void ExitToHubMenu()
        {
            PlaySfx(clickSfx);
            skipStartMenuOnLoad = false;
            if (bgmSource != null) bgmSource.Stop();
            Time.timeScale = 1f;

            if (Application.CanStreamedLevelBeLoaded(hubMenuSceneName))
            {
                SceneManager.LoadScene(hubMenuSceneName);
            }
            else
            {
                string msg = $"Scene '{hubMenuSceneName}' belum terdaftar di Build Settings.";
                Debug.Log(msg);
                if (startMenuStatusText != null)
                {
                    startMenuStatusText.text = msg;
                }
            }
        }

        /// <summary>
        /// Mengupdate timer permainan dan mendeteksi tombol Escape untuk Pause.
        /// </summary>
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && isGameActive)
            {
                TogglePause();
            }

            if (isGameActive && !isPaused)
            {
                elapsedTime += Time.deltaTime;
                UpdateTimerUI();
            }
        }

        /// <summary>
        /// Mengecek apakah pemain boleh bergerak saat ini.
        /// </summary>
        public bool CanPlayerMove()
        {
            return isGameActive && !isPaused;
        }

        /// <summary>
        /// Menambah jumlah koin dan memutar efek suara koin.
        /// </summary>
        public void AddCoin(int amount)
        {
            if (!isGameActive) return;

            coins += amount;
            PlaySfx(coinSfx);
            UpdateHUD();
        }

        /// <summary>
        /// Menyimpan posisi checkpoint baru dan menampilkan notifikasi selama 2 detik.
        /// </summary>
        public void ActivateCheckpoint(Vector3 newPos)
        {
            respawnPosition = new Vector3(newPos.x, newPos.y, 0f);
            PlaySfx(checkpointSfx);

            if (checkpointNotificationText != null)
            {
                if (notificationCoroutine != null)
                {
                    StopCoroutine(notificationCoroutine);
                }
                notificationCoroutine = StartCoroutine(ShowCheckpointNotification());
            }
        }

        /// <summary>
        /// Menangani kejadian saat pemain tertabrak gerobak.
        /// </summary>
        public void OnPlayerHit()
        {
            if (!isGameActive || isInvincible) return;

            lives--;
            PlaySfx(hitSfx);
            UpdateHUD();

            if (lives > 0)
            {
                // Kembalikan pemain ke posisi respawn dan beri kekebalan singkat
                if (playerRb != null) playerRb.velocity = Vector2.zero;
                if (playerTransform != null) playerTransform.position = respawnPosition;

                StartCoroutine(InvincibilityRoutine());
            }
            else
            {
                GameOver();
            }
        }

        /// <summary>
        /// Menampilkan panel menang saat pemain mencapai garis Finish.
        /// </summary>
        public void WinGame()
        {
            if (!isGameActive) return;

            isGameActive = false;
            Time.timeScale = 0f;
            PlaySfx(winSfx);

            if (winStatsText != null)
            {
                winStatsText.text = $"Koin: {coins}   |   Waktu: {FormatTime(elapsedTime)}";
            }

            if (winPanel != null) winPanel.SetActive(true);
        }

        /// <summary>
        /// Menampilkan panel kalah saat nyawa pemain habis.
        /// </summary>
        private void GameOver()
        {
            isGameActive = false;
            Time.timeScale = 0f;
            PlaySfx(gameOverSfx);

            if (gameOverStatsText != null)
            {
                gameOverStatsText.text = $"Koin: {coins}   |   Waktu: {FormatTime(elapsedTime)}";
            }

            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }

        /// <summary>
        /// Mengaktifkan atau menonaktifkan mode Pause.
        /// </summary>
        public void TogglePause()
        {
            if (!isGameActive) return;

            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(isPaused);
            }
        }

        /// <summary>
        /// Mengaktifkan atau menonaktifkan mute pada BGM dan SFX.
        /// </summary>
        public void ToggleAudio()
        {
            isAudioMuted = !isAudioMuted;
            if (bgmSource != null) bgmSource.mute = isAudioMuted;
            if (sfxSource != null) sfxSource.mute = isAudioMuted;
            if (audioToggleText != null)
            {
                audioToggleText.text = isAudioMuted ? "AUDIO: OFF" : "AUDIO: ON";
            }
        }

        /// <summary>
        /// Mengulang scene aktif dari awal dan langsung masuk ke gameplay tanpa Start Menu.
        /// </summary>
        public void RestartGame()
        {
            PlaySfx(clickSfx);
            skipStartMenuOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Mereset scene dan kembali ke Menu Awal (StartMenuPanel).
        /// </summary>
        public void ReturnToStartMenu()
        {
            PlaySfx(clickSfx);
            skipStartMenuOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Coroutine kekebalan 1.5 detik setelah respawn sambil mengedipkan sprite pemain.
        /// </summary>
        private IEnumerator InvincibilityRoutine()
        {
            isInvincible = true;
            float duration = 1.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (playerSprite != null)
                {
                    Color c = playerSprite.color;
                    c.a = (c.a > 0.5f) ? 0.3f : 1f;
                    playerSprite.color = c;
                }

                yield return new WaitForSeconds(0.15f);
                elapsed += 0.15f;
            }

            if (playerSprite != null)
            {
                Color c = playerSprite.color;
                c.a = 1f;
                playerSprite.color = c;
            }

            isInvincible = false;
        }

        /// <summary>
        /// Menampilkan teks notifikasi checkpoint selama 2 detik lalu menyembunyikannya.
        /// </summary>
        private IEnumerator ShowCheckpointNotification()
        {
            checkpointNotificationText.gameObject.SetActive(true);
            yield return new WaitForSeconds(2f);
            checkpointNotificationText.gameObject.SetActive(false);
        }

        /// <summary>
        /// Memperbarui teks Koin, ikon Hati Nyawa, dan Timer pada HUD.
        /// </summary>
        private void UpdateHUD()
        {
            if (coinText != null) coinText.text = coins.ToString();
            if (livesText != null) livesText.text = $"Nyawa: {lives}";

            if (heartIcons != null)
            {
                for (int i = 0; i < heartIcons.Length; i++)
                {
                    if (heartIcons[i] != null)
                    {
                        heartIcons[i].sprite = (i < lives) ? heartFullSprite : heartEmptySprite;
                    }
                }
            }

            UpdateTimerUI();
        }

        /// <summary>
        /// Memperbarui teks Timer pada HUD.
        /// </summary>
        private void UpdateTimerUI()
        {
            if (timerText != null) timerText.text = FormatTime(elapsedTime);
        }

        /// <summary>
        /// Mengubah detik menjadi format MM:SS.
        /// </summary>
        private string FormatTime(float timeInSeconds)
        {
            int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
            int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
            return $"{minutes:00}:{seconds:00}";
        }

        /// <summary>
        /// Memutar efek suara jika AudioSource dan AudioClip tersedia.
        /// </summary>
        private void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
