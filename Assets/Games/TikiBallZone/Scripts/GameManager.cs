using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Pengatur utama game (mode arcade tanpa level).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum State { Playing, Paused, GameOver }

        public const float BallD = 0.5f;
        public const float BallR = BallD * 0.5f;

        [Header("Referensi Scene")]
        public WorldVisuals world;
        public FrogShooter player;
        public HudController hud;
        public GameMenu menu;
        public GameAudio audioManager;
        public ChainManager chain;

        [Header("Pengaturan Gameplay")]
        public int startingLives = 3;

        public State state = State.Playing;
        public int Score { get; private set; }
        public int Best { get; private set; }
        public int Lives { get; private set; }
        public Camera Cam { get; private set; }
        public TrackPath Path { get; private set; }
        public bool IsPlaying { get { return state == State.Playing; } }

        float _lockTimer;
        float _flashTimer;
        State _stateBeforePause = State.Playing;

        void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            Best = PlayerPrefs.GetInt("tiki_ball_zone_best", 0);

            if (world == null) world = FindFirstObjectByType<WorldVisuals>();
            if (player == null) player = FindFirstObjectByType<FrogShooter>();
            if (hud == null) hud = FindFirstObjectByType<HudController>();
            if (menu == null) menu = FindFirstObjectByType<GameMenu>();
            if (audioManager == null) audioManager = FindFirstObjectByType<GameAudio>();
            if (chain == null) chain = GetComponent<ChainManager>();
            if (chain == null) chain = gameObject.AddComponent<ChainManager>();

            if (world != null)
            {
                ZumaArt.Backdrop = world.backdropSprite;
                ZumaArt.Tiki = world.tikiSprite;
                ZumaArt.Glyph = world.glyphSprite;
                ZumaArt.Sun = world.sunSprite;
                ZumaArt.Glow = world.glowSprite;
                ZumaArt.Disc = world.discSprite;
                ZumaArt.TrackMaterial = world.trackMaterial;
            }
            if (player != null)
            {
                ZumaArt.Frog = player.frogBodySprite;
                ZumaArt.FrogBase = player.frogBaseSprite;
                ZumaArt.Ball = player.ballSprite;
                ZumaArt.Disc = player.discSprite;
                ZumaArt.Ring = player.ringSprite;
            }
            if (hud != null)
            {
                ZumaArt.Frame = hud.frameSprite;
                ZumaArt.Panel = hud.panelSprite;
                ZumaArt.PanelSmall = hud.panelSmallSprite;
                ZumaArt.Gem = hud.gemSprite;
                ZumaArt.IconPlay = hud.iconPlaySprite;
                ZumaArt.IconRestart = hud.iconRestartSprite;
                ZumaArt.IconQuit = hud.iconQuitSprite;
            }
            if (chain != null)
            {
                ZumaArt.Ball = chain.ballSprite;
                ZumaArt.Ring = chain.ringSprite;
                ZumaArt.Glow = chain.glowSprite;
            }

            SetupCamera();
            Path = world.EnsureBuilt();

            Vector2 spot = FindShooterSpot(Path);
            player.transform.position = new Vector3(spot.x, spot.y, 0f);
            player.Init(this);

            hud.Init(this, menu);
            if (audioManager != null) audioManager.InitIfNeeded();
            if (menu != null) menu.gameManager = this;

            chain.Init(this, world.transform, Path);
            StartRun(true);
        }

        void SetupCamera()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                Cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            Cam.orthographic = true;
            Cam.transform.position = new Vector3(0f, 0f, -10f);
            Cam.transform.rotation = Quaternion.identity;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.08f, 0.10f, 0.085f, 1f);
            FitCamera();
        }

        void FitCamera()
        {
            if (Cam == null) return;
            float aspect = Mathf.Max(0.5f, Cam.aspect);
            Cam.orthographicSize = Mathf.Max(6.0f, 10.4f / aspect);
        }

        public static Vector2 FindShooterSpot(TrackPath path)
        {
            Vector2 end = path.End;
            Vector2 best = end;
            float bestScore = float.NegativeInfinity;

            for (float x = end.x - 3.0f; x <= end.x + 3.0f; x += 0.10f)
            {
                for (float y = end.y - 3.0f; y <= end.y + 3.0f; y += 0.10f)
                {
                    float min2 = float.MaxValue;
                    for (int i = 0; i < path.Points.Length; i += 2)
                    {
                        float dx = path.Points[i].x - x;
                        float dy = path.Points[i].y - y;
                        float d2 = dx * dx + dy * dy;
                        if (d2 < min2) min2 = d2;
                    }
                    float clearance = Mathf.Sqrt(min2);
                    float de = Vector2.Distance(new Vector2(x, y), end);
                    float score = clearance - 0.45f * de;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = new Vector2(x, y);
                    }
                }
            }
            return best;
        }

        void StartRun(bool fullReset)
        {
            if (fullReset)
            {
                Score = 0;
                Lives = startingLives;
                hud.SetScoreImmediate(0);
            }

            chain.ResetChain(chain.initialBalls, 12.5f);
            if (player != null) player.OnRunStart();

            state = State.Playing;
            _lockTimer = 0.25f;

            hud.SetBest(Best);
            hud.SetLives(Lives);
            hud.HidePause();
            hud.HideBanner();

            if (fullReset)
                FloatingPopup.Spawn(player.transform.position + Vector3.up * 1.35f, "MULAI!", new Color(1f, 0.86f, 0.36f), 0.075f, 1.0f);
        }

        void Update()
        {
            FitCamera();

            float dt = Time.deltaTime;
            if (_lockTimer > 0f) _lockTimer -= dt;
            _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            if (hud != null) hud.SetFlash(_flashTimer / 0.5f);

            if (state == State.Paused) return;

            if (state == State.Playing)
            {
                chain.Tick(dt, true);
            }
            else if (state == State.GameOver)
            {
                chain.Tick(dt, false);
                if (_lockTimer <= 0f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                    RestartGame();
            }
        }

        public void AddScore(int points)
        {
            Score += points;
            if (hud != null) hud.SetScore(Score);
            if (Score > Best)
            {
                Best = Score;
                PlayerPrefs.SetInt("tiki_ball_zone_best", Best);
                if (hud != null) hud.SetBest(Best);
            }
        }

        public void OnWaveCleared()
        {
            AddScore(300);
            if (audioManager != null) audioManager.Clear();
            FloatingPopup.Spawn(Vector3.zero, "BERSIH! +300", new Color(0.45f, 1f, 0.55f), 0.08f, 1.15f);
            chain.ResetChain(12, 8.5f);
        }

        public void OnChainReachedHole()
        {
            Lives--;
            _flashTimer = 0.5f;
            if (hud != null)
            {
                hud.SetFlash(1f);
                hud.SetLives(Lives);
            }
            if (audioManager != null) audioManager.Lose();

            if (Lives <= 0)
            {
                chain.ClearAll();
                PlayerPrefs.Save();
                state = State.GameOver;
                _lockTimer = 0.6f;
                if (hud != null)
                    hud.ShowBanner("GAME OVER", "SKOR AKHIR: " + Score.ToString("N0") + "   |   BEST: " + Best.ToString("N0"), true);
            }
            else
            {
                FloatingPopup.Spawn(Path.End, "AWAS! -1 NYAWA", new Color(1f, 0.35f, 0.30f), 0.075f, 1.15f);
                StartRun(false);
            }
        }

        public void TogglePause()
        {
            if (state == State.Paused)
            {
                ResumeGame();
                return;
            }
            if (state == State.Playing)
            {
                _stateBeforePause = state;
                state = State.Paused;
                if (hud != null) hud.ShowPause();
            }
        }

        public void ResumeGame()
        {
            if (state != State.Paused) return;
            state = _stateBeforePause;
            if (hud != null) hud.HidePause();
        }

        public void RestartGame()
        {
            if (hud != null)
            {
                hud.HidePause();
                hud.HideBanner();
            }
            _flashTimer = 0f;
            if (hud != null) hud.SetFlash(0f);
            StartRun(true);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
            if (audioManager != null) audioManager.StopAll();
            if (Application.CanStreamedLevelBeLoaded("Scene_MainMenu"))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Scene_MainMenu");
                return;
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public int PickShooterColor(int excludeColor = -1)
        {
            return chain != null ? chain.PickShooterColor(excludeColor) : Random.Range(0, 4);
        }

        public void Fire(Vector2 origin, Vector2 dir, int color)
        {
            if (state != State.Playing || chain == null) return;
            chain.SpawnShot(origin, dir, color);
            if (audioManager != null) audioManager.Shoot();
        }

        public void PlaySwap()
        {
            if (audioManager != null) audioManager.Swap();
        }
    }
}
