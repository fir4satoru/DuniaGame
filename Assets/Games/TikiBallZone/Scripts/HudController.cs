using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TikiBallZone
{
    /// <summary>
    /// HUD pada Canvas di Hierarchy. Menampilkan skor, nyawa, tombol MENU, banner, dan pause menu
    /// dengan transisi fade & scale yang halus (tanpa elemen level).
    /// </summary>
    [ExecuteAlways]
    public class HudController : MonoBehaviour
    {
        static Font _font;

        static Font UiFont
        {
            get
            {
                if (_font == null)
                {
                    try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (_font == null)
                    {
                        try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                    }
                    if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
                }
                return _font;
            }
        }

        static readonly Color Gold = new Color(0.99f, 0.84f, 0.38f);
        static readonly Color Cream = new Color(0.95f, 0.94f, 0.86f);
        static readonly Color Wood = new Color(0.24f, 0.16f, 0.085f, 0.98f);
        static readonly Color Dim = new Color(0.28f, 0.30f, 0.27f, 0.45f);

        [Header("Referensi")]
        public GameManager gameManager;
        public GameMenu gameMenu;

        [Header("Assets (Sprites)")]
        public Sprite frameSprite;
        public Sprite panelSprite;
        public Sprite panelSmallSprite;
        public Sprite gemSprite;
        public Sprite discSprite;
        public Sprite ringSprite;
        public Sprite iconPlaySprite;
        public Sprite iconRestartSprite;
        public Sprite iconQuitSprite;

        Text _scoreText;
        Text _bestText;
        Text _hintText;
        Text _bannerTitle;
        Text _bannerSub;
        Image[] _lives;
        Image _flash;
        CanvasGroup _bannerGroup;
        RectTransform _bannerPanel;
        CanvasGroup _pauseGroup;
        RectTransform _pausePanel;
        Button _bannerBtn;
        Button _bannerQuitBtn;

        float _displayScore;
        int _targetScore;
        float _scorePunch;

        float _bannerAlpha;
        float _bannerTargetAlpha;
        float _bannerAutoHideTimer = -1f;
        float _pauseAlpha;
        float _pauseTargetAlpha;
        float _hintTimer;
        int _currentLives = 3;
        bool _built;

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null)
                    {
                        EnsureBuilt();
                        SetScoreImmediate(0);
                        SetBest(PlayerPrefs.GetInt("tiki_ball_zone_best", 0));
                        SetLives(3);
                        SetPauseImmediate(false);
                        SetBannerImmediate(false);
                    }
                };
                return;
            }
#endif
            EnsureBuilt();
        }

        public void Init(GameManager gm, GameMenu menu)
        {
            gameManager = gm;
            gameMenu = menu;
            EnsureBuilt();
            SetPauseImmediate(false);
            SetBannerImmediate(false);
        }

        public void EnsureBuilt()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameMenu == null) gameMenu = FindFirstObjectByType<GameMenu>();

            var canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            Camera cam = Camera.main;
            if (cam == null) cam = FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                if (!Application.isPlaying && cam.orthographic)
                    cam.orthographicSize = 6f;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            canvas.sortingOrder = 100;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();

            var root = (RectTransform)transform;

            // 1. Frame layar halus
            var frame = EnsureImg(root, "Frame", frameSprite != null ? frameSprite : ZumaArt.Frame, new Color(0.98f, 0.98f, 0.93f, 0.92f));
            Anchor(frame.rectTransform, Vector2.zero, Vector2.one);
            frame.type = Image.Type.Sliced;

            // 2. TopBar ramping tanpa badge level
            var bar = EnsureImg(root, "TopBar", panelSprite != null ? panelSprite : ZumaArt.Panel, new Color(0.86f, 0.84f, 0.78f, 0.96f));
            Anchor(bar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -110f), new Vector2(-28f, -14f));

            // Nyawa (3 permata di kiri)
            Transform livesRoot = bar.transform.Find("Lives");
            if (livesRoot == null)
            {
                var lgo = new GameObject("Lives", typeof(RectTransform));
                lgo.transform.SetParent(bar.transform, false);
                livesRoot = lgo.transform;
            }
            var livesRt = (RectTransform)livesRoot;
            Anchor(livesRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            livesRt.sizeDelta = new Vector2(180f, 60f);
            livesRt.anchoredPosition = new Vector2(114f, 0f);

            _lives = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var life = EnsureImg(livesRoot, "Life" + i, gemSprite != null ? gemSprite : ZumaArt.Gem, Color.white);
                Anchor(life.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                life.rectTransform.sizeDelta = new Vector2(40f, 40f);
                life.rectTransform.anchoredPosition = new Vector2((i - 1) * 48f, 0f);
                _lives[i] = life;
            }

            // Papan Skor (tengah)
            var scorePlate = EnsureImg(bar.transform, "ScorePlate", panelSmallSprite != null ? panelSmallSprite : ZumaArt.PanelSmall, new Color(0.75f, 0.72f, 0.66f, 0.96f));
            Anchor(scorePlate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            scorePlate.rectTransform.sizeDelta = new Vector2(390f, 82f);
            scorePlate.rectTransform.anchoredPosition = Vector2.zero;

            _scoreText = EnsureLabel(scorePlate.transform, "Score", "0", 48, Gold, TextAnchor.MiddleCenter, true);
            Anchor(_scoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _scoreText.rectTransform.sizeDelta = new Vector2(360f, 54f);
            _scoreText.rectTransform.anchoredPosition = new Vector2(0f, 11f);

            _bestText = EnsureLabel(scorePlate.transform, "Best", "BEST 0", 17, new Color(0.92f, 0.90f, 0.78f, 0.84f), TextAnchor.MiddleCenter);
            Anchor(_bestText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _bestText.rectTransform.sizeDelta = new Vector2(340f, 24f);
            _bestText.rectTransform.anchoredPosition = new Vector2(0f, -25f);

            // Tombol Menu (kanan)
            var menuBtn = EnsureButton(bar.transform, "MenuButton", "MENU", new Vector2(-28f, 0f), new Vector2(176f, 58f), TogglePause);
            var menuRt = menuBtn.GetComponent<RectTransform>();
            Anchor(menuRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            menuRt.pivot = new Vector2(1f, 0.5f);
            menuRt.anchoredPosition = new Vector2(-28f, 0f);

            // 3. Hint kontrol halus di bawah
            _hintText = EnsureLabel(root, "Hint", "ARAHKAN KURSOR: PUTAR & BIDIK    KLIK KIRI: TEMBAK    KLIK KANAN: TUKAR    ESC: MENU",
                18, new Color(0.94f, 0.92f, 0.82f, 0.68f), TextAnchor.MiddleCenter);
            Anchor(_hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            _hintText.rectTransform.sizeDelta = new Vector2(1600f, 34f);
            _hintText.rectTransform.anchoredPosition = new Vector2(0f, 26f);

            // 4. Flash vignette saat kena lubang
            _flash = EnsureImg(root, "Flash", null, new Color(0.85f, 0.05f, 0.05f, 0f));
            Anchor(_flash.rectTransform, Vector2.zero, Vector2.one);

            // 5. Banner & Pause Menu
            BuildBanner(root);
            BuildPause(root);

            _built = true;
        }

        void BuildBanner(RectTransform root)
        {
            var banner = EnsureImg(root, "Banner", null, new Color(0f, 0f, 0f, 0.55f), true);
            Anchor(banner.rectTransform, Vector2.zero, Vector2.one);
            _bannerGroup = banner.GetComponent<CanvasGroup>();
            if (_bannerGroup == null) _bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();

            var panel = EnsureImg(banner.transform, "BannerPanel", panelSprite != null ? panelSprite : ZumaArt.Panel, new Color(0.19f, 0.135f, 0.085f, 0.98f));
            Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.rectTransform.sizeDelta = new Vector2(880f, 380f);
            _bannerPanel = panel.rectTransform;

            _bannerTitle = EnsureLabel(panel.transform, "BannerTitle", "", 72, Gold, TextAnchor.MiddleCenter, true);
            Anchor(_bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _bannerTitle.rectTransform.sizeDelta = new Vector2(820f, 120f);
            _bannerTitle.rectTransform.anchoredPosition = new Vector2(0f, 82f);

            _bannerSub = EnsureLabel(panel.transform, "BannerSub", "", 26, Cream, TextAnchor.MiddleCenter);
            Anchor(_bannerSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _bannerSub.rectTransform.sizeDelta = new Vector2(820f, 60f);
            _bannerSub.rectTransform.anchoredPosition = new Vector2(0f, -2f);

            _bannerBtn = EnsureButton(panel.transform, "PlayAgainButton", "MAIN LAGI", new Vector2(-148f, -96f), new Vector2(260f, 68f), Restart);
            _bannerQuitBtn = EnsureButton(panel.transform, "BackMenuButton", "KELUAR", new Vector2(148f, -96f), new Vector2(260f, 68f), Quit);
        }

        void BuildPause(RectTransform root)
        {
            var overlay = EnsureImg(root, "PausePanel", null, new Color(0f, 0f, 0f, 0.64f), true);
            Anchor(overlay.rectTransform, Vector2.zero, Vector2.one);
            _pauseGroup = overlay.GetComponent<CanvasGroup>();
            if (_pauseGroup == null) _pauseGroup = overlay.gameObject.AddComponent<CanvasGroup>();

            var panel = EnsureImg(overlay.transform, "Panel", panelSprite != null ? panelSprite : ZumaArt.Panel, new Color(0.16f, 0.115f, 0.075f, 0.99f));
            Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.rectTransform.sizeDelta = new Vector2(820f, 500f);
            _pausePanel = panel.rectTransform;

            var title = EnsureLabel(panel.transform, "PauseTitle", "PAUSED", 68, Gold, TextAnchor.MiddleCenter, true);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            title.rectTransform.sizeDelta = new Vector2(720f, 90f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 164f);

            var sub = EnsureLabel(panel.transform, "PauseSub", "GAME BERHENTI SEMENTARA", 20,
                new Color(0.92f, 0.89f, 0.78f, 0.80f), TextAnchor.MiddleCenter);
            Anchor(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            sub.rectTransform.sizeDelta = new Vector2(720f, 34f);
            sub.rectTransform.anchoredPosition = new Vector2(0f, 108f);

            EnsureIconButton(panel.transform, "ResumeButton", iconPlaySprite != null ? iconPlaySprite : ZumaArt.IconPlay, new Vector2(-195f, -14f), 146f, Resume);
            EnsureIconButton(panel.transform, "RestartButton", iconRestartSprite != null ? iconRestartSprite : ZumaArt.IconRestart, new Vector2(0f, -14f), 146f, Restart);
            EnsureIconButton(panel.transform, "QuitButton", iconQuitSprite != null ? iconQuitSprite : ZumaArt.IconQuit, new Vector2(195f, -14f), 146f, Quit);

            var foot = EnsureLabel(panel.transform, "PauseFoot", "ESC / P UNTUK LANJUT", 17,
                new Color(0.90f, 0.86f, 0.72f, 0.60f), TextAnchor.MiddleCenter);
            Anchor(foot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            foot.rectTransform.sizeDelta = new Vector2(720f, 28f);
            foot.rectTransform.anchoredPosition = new Vector2(0f, -196f);
        }

        void Update()
        {
            if (!Application.isPlaying || !_built) return;
            float udt = Time.unscaledDeltaTime;

            // Smooth rolling score + punch scale
            if (_scoreText != null)
            {
                _displayScore = Mathf.MoveTowards(_displayScore, _targetScore,
                    Mathf.Max(60f, Mathf.Abs(_targetScore - _displayScore) * 12f) * udt);
                _scoreText.text = Mathf.RoundToInt(_displayScore).ToString("N0");

                _scorePunch = Mathf.Lerp(_scorePunch, 0f, 1f - Mathf.Exp(-14f * udt));
                _scoreText.transform.localScale = Vector3.one * (1f + _scorePunch * 0.16f);
            }

            // Smooth life gem transition
            if (_lives != null)
            {
                for (int i = 0; i < _lives.Length; i++)
                {
                    if (_lives[i] == null) continue;
                    bool alive = i < _currentLives;
                    Color targetCol = alive ? Color.white : Dim;
                    Vector3 targetScale = alive ? Vector3.one : Vector3.one * 0.78f;
                    _lives[i].color = Color.Lerp(_lives[i].color, targetCol, 1f - Mathf.Exp(-10f * udt));
                    _lives[i].transform.localScale = Vector3.Lerp(_lives[i].transform.localScale, targetScale, 1f - Mathf.Exp(-10f * udt));
                }
            }

            // Hint meredup lembut setelah beberapa detik bermain
            if (_hintText != null)
            {
                _hintTimer += Time.deltaTime;
                float targetAlpha = _hintTimer > 6f ? 0.28f : 0.68f;
                Color hc = _hintText.color;
                hc.a = Mathf.Lerp(hc.a, targetAlpha, 1f - Mathf.Exp(-2f * udt));
                _hintText.color = hc;
            }

            // Auto-hide banner jika berupa toast sementara
            if (_bannerAutoHideTimer > 0f)
            {
                _bannerAutoHideTimer -= Time.deltaTime;
                if (_bannerAutoHideTimer <= 0f)
                    HideBanner();
            }

            // Smooth fade & scale untuk Banner
            if (_bannerGroup != null)
            {
                _bannerAlpha = Mathf.MoveTowards(_bannerAlpha, _bannerTargetAlpha, udt * 6.5f);
                float ease = 1f - Mathf.Pow(1f - _bannerAlpha, 3f);
                _bannerGroup.alpha = ease;
                if (_bannerPanel != null)
                    _bannerPanel.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, ease);
            }

            // Smooth fade & scale untuk Pause Menu
            if (_pauseGroup != null)
            {
                _pauseAlpha = Mathf.MoveTowards(_pauseAlpha, _pauseTargetAlpha, udt * 7f);
                float ease = 1f - Mathf.Pow(1f - _pauseAlpha, 3f);
                _pauseGroup.alpha = ease;
                if (_pausePanel != null)
                    _pausePanel.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, ease);
            }
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var existing = FindFirstObjectByType<EventSystem>();
            if (existing != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        Image EnsureImg(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            Transform t = parent.Find(name);
            GameObject go = t != null ? t.gameObject : new GameObject(name, typeof(RectTransform));
            if (t == null) go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        Text EnsureLabel(Transform parent, string name, string text, int size, Color color, TextAnchor anchor, bool outline = false)
        {
            Transform t = parent.Find(name);
            GameObject go = t != null ? t.gameObject : new GameObject(name, typeof(RectTransform));
            if (t == null) go.transform.SetParent(parent, false);

            var lbl = go.GetComponent<Text>();
            if (lbl == null) lbl = go.AddComponent<Text>();
            lbl.font = UiFont;
            lbl.fontSize = size;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = color;
            lbl.alignment = anchor;
            lbl.text = text;
            lbl.raycastTarget = false;
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            lbl.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = go.GetComponent<Shadow>();
            if (shadow == null) shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(2.5f, -2.5f);

            if (outline)
            {
                var o = go.GetComponent<Outline>();
                if (o == null) o = go.AddComponent<Outline>();
                o.effectColor = new Color(0.14f, 0.08f, 0.02f, 0.92f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return lbl;
        }

        Button EnsureButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, System.Action action)
        {
            var img = EnsureImg(parent, name, panelSmallSprite != null ? panelSmallSprite : ZumaArt.PanelSmall, Wood, true);
            Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            img.rectTransform.sizeDelta = size;
            img.rectTransform.anchoredPosition = pos;

            var btn = img.GetComponent<Button>();
            if (btn == null) btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.09f, 0.97f, 1f);
            cb.pressedColor = new Color(0.80f, 0.75f, 0.66f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => { if (action != null) action(); });

            if (img.GetComponent<UIButtonFX>() == null) img.gameObject.AddComponent<UIButtonFX>();

            var t = EnsureLabel(img.transform, "Text", text, 28, Gold, TextAnchor.MiddleCenter, true);
            Anchor(t.rectTransform, Vector2.zero, Vector2.one);
            return btn;
        }

        Button EnsureIconButton(Transform parent, string name, Sprite icon, Vector2 pos, float diameter, System.Action action)
        {
            var ring = EnsureImg(parent, name, ringSprite != null ? ringSprite : ZumaArt.Ring, Color.white, true);
            Anchor(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            ring.rectTransform.sizeDelta = new Vector2(diameter, diameter);
            ring.rectTransform.anchoredPosition = pos;

            var btn = ring.GetComponent<Button>();
            if (btn == null) btn = ring.gameObject.AddComponent<Button>();
            btn.targetGraphic = ring;
            var cb = btn.colors;
            cb.normalColor = new Color(0.94f, 0.77f, 0.30f, 1f);
            cb.highlightedColor = new Color(1f, 0.94f, 0.58f, 1f);
            cb.pressedColor = new Color(0.60f, 0.45f, 0.16f, 1f);
            cb.selectedColor = cb.normalColor;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => { if (action != null) action(); });

            if (ring.GetComponent<UIButtonFX>() == null) ring.gameObject.AddComponent<UIButtonFX>();

            var fill = EnsureImg(ring.transform, "Fill", discSprite != null ? discSprite : ZumaArt.Disc, new Color(0.135f, 0.100f, 0.062f, 1f));
            Anchor(fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(7f, 7f), new Vector2(-7f, -7f));

            var gloss = EnsureImg(ring.transform, "Gloss", discSprite != null ? discSprite : ZumaArt.Disc, new Color(1f, 0.88f, 0.55f, 0.10f));
            Anchor(gloss.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            gloss.rectTransform.sizeDelta = new Vector2(diameter * 0.54f, diameter * 0.30f);
            gloss.rectTransform.anchoredPosition = new Vector2(0f, diameter * 0.20f);

            var ic = EnsureImg(ring.transform, "Icon", icon, Gold);
            Anchor(ic.rectTransform, Vector2.zero, Vector2.one, new Vector2(36f, 36f), new Vector2(-36f, -36f));

            return btn;
        }

        static void Anchor(RectTransform rt, Vector2 min, Vector2 max)
        {
            Anchor(rt, min, max, Vector2.zero, Vector2.zero);
        }

        static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
        }

        void TogglePause() { if (gameMenu != null) gameMenu.TogglePause(); else if (gameManager != null) gameManager.TogglePause(); }
        void Resume() { if (gameMenu != null) gameMenu.ResumeGame(); else if (gameManager != null) gameManager.ResumeGame(); }
        void Restart() { if (gameMenu != null) gameMenu.RestartGame(); else if (gameManager != null) gameManager.RestartGame(); }
        void Quit() { if (gameMenu != null) gameMenu.QuitGame(); else if (gameManager != null) gameManager.QuitGame(); }

        public void SetScore(int score)
        {
            if (score > _targetScore) _scorePunch = 1f;
            _targetScore = score;
        }

        public void SetScoreImmediate(int score)
        {
            _targetScore = score;
            _displayScore = score;
            _scorePunch = 0f;
            if (_scoreText != null) _scoreText.text = score.ToString("N0");
        }

        public void SetBest(int best)
        {
            if (_bestText != null) _bestText.text = "BEST " + best.ToString("N0");
        }

        public void SetLives(int lives)
        {
            _currentLives = lives;
            if (!Application.isPlaying && _lives != null)
            {
                for (int i = 0; i < _lives.Length; i++)
                {
                    if (_lives[i] == null) continue;
                    _lives[i].color = i < lives ? Color.white : Dim;
                    _lives[i].transform.localScale = i < lives ? Vector3.one : Vector3.one * 0.78f;
                }
            }
        }

        public void SetFlash(float amount)
        {
            if (_flash == null) return;
            _flash.color = new Color(0.88f, 0.06f, 0.06f, Mathf.Clamp01(amount) * 0.32f);
        }

        public void ShowBanner(string title, string sub, bool interactive = false, float autoHideSeconds = -1f)
        {
            if (_bannerGroup == null) return;
            if (_bannerTitle != null) _bannerTitle.text = title;
            if (_bannerSub != null) _bannerSub.text = sub;
            if (_bannerBtn != null) _bannerBtn.gameObject.SetActive(interactive);
            if (_bannerQuitBtn != null) _bannerQuitBtn.gameObject.SetActive(interactive);

            _bannerTargetAlpha = 1f;
            _bannerAutoHideTimer = autoHideSeconds;
            _bannerGroup.blocksRaycasts = interactive;
            _bannerGroup.interactable = interactive;
        }

        public void HideBanner()
        {
            if (_bannerGroup == null) return;
            if (!Application.isPlaying) { SetBannerImmediate(false); return; }
            _bannerTargetAlpha = 0f;
            _bannerAutoHideTimer = -1f;
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
        }

        void SetBannerImmediate(bool visible)
        {
            if (_bannerGroup == null) return;
            _bannerAlpha = visible ? 1f : 0f;
            _bannerTargetAlpha = _bannerAlpha;
            _bannerGroup.alpha = _bannerAlpha;
            _bannerGroup.blocksRaycasts = visible;
            _bannerGroup.interactable = visible;
            if (_bannerBtn != null) _bannerBtn.gameObject.SetActive(visible);
            if (_bannerQuitBtn != null) _bannerQuitBtn.gameObject.SetActive(visible);
        }

        public void ShowPause()
        {
            if (_pauseGroup == null) return;
            _pauseTargetAlpha = 1f;
            _pauseGroup.blocksRaycasts = true;
            _pauseGroup.interactable = true;
        }

        public void HidePause()
        {
            if (_pauseGroup == null) return;
            if (!Application.isPlaying) { SetPauseImmediate(false); return; }
            _pauseTargetAlpha = 0f;
            _pauseGroup.blocksRaycasts = false;
            _pauseGroup.interactable = false;
        }

        void SetPauseImmediate(bool visible)
        {
            if (_pauseGroup == null) return;
            _pauseAlpha = visible ? 1f : 0f;
            _pauseTargetAlpha = _pauseAlpha;
            _pauseGroup.alpha = _pauseAlpha;
            _pauseGroup.blocksRaycasts = visible;
            _pauseGroup.interactable = visible;
        }

        public static bool PointerOverUI()
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject();
        }
    }
}
