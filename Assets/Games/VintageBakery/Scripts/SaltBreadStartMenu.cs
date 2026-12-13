using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

namespace VintageBakery
{
    public class SaltBreadStartMenu : MonoBehaviour
    {
        private static Sprite smoothButtonSprite;

        private static bool isHookRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InitOnSceneLoad()
        {
            if (!isHookRegistered)
            {
                isHookRegistered = true;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }

            TrySpawnForScene(SceneManager.GetActiveScene());
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnForScene(scene);
        }

        static void TrySpawnForScene(Scene scene)
        {
            if (scene.name != "Scene_VintageBakery")
                return;

            if (FindObjectOfType<SaltBreadStartMenu>() != null)
                return;

            GameObject go = new GameObject("SaltBreadStartMenu");
            go.AddComponent<SaltBreadStartMenu>();
        }

        void Start()
        {
            if (PlayerPrefs.GetInt("IsRestarting", 0) != 1)
            {
                BuildPlayOverlay();
            }

            try
            {
                SetupGameOverPanel();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("SetupGameOverPanel skipped: " + e.Message);
            }
        }

        void BuildPlayOverlay()
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            if (smoothButtonSprite == null)
                smoothButtonSprite = CreateSmoothRoundedSprite();

            // Sembunyikan StartMenuPanel lama jika ada
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "StartMenuPanel")
                    t.gameObject.SetActive(false);
            }

            // Overlay gelap hangat tipis
            GameObject overlay = new GameObject("SaltBreadPlayOverlay");
            overlay.transform.SetParent(canvas.transform, false);
            overlay.transform.SetAsLastSibling();

            RectTransform ort = overlay.AddComponent<RectTransform>();
            ort.anchorMin = Vector2.zero;
            ort.anchorMax = Vector2.one;
            ort.offsetMin = Vector2.zero;
            ort.offsetMax = Vector2.zero;

            Image oImg = overlay.AddComponent<Image>();
            oImg.color = new Color(20f / 255f, 12f / 255f, 8f / 255f, 0.55f);

            // Judul "VINTAGE BAKERY" di atas tombol PLAY
            GameObject titleObj = new GameObject("VintageBakeryTitle");
            titleObj.transform.SetParent(overlay.transform, false);

            RectTransform titleRt = titleObj.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = new Vector2(0f, 110f);
            titleRt.sizeDelta = new Vector2(600f, 90f);

            TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "VINTAGE BAKERY";
            titleTmp.fontSize = 48;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 4f;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = HexColor("#FFF5E1");
            titleTmp.outlineWidth = 0.22f;
            titleTmp.outlineColor = HexColor("#4E2A14");

            // Tombol PLAY bersih & mulus (260 x 85)
            GameObject btnObj = new GameObject("PlayButton");
            btnObj.transform.SetParent(overlay.transform, false);

            RectTransform brt = btnObj.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
            brt.localScale = Vector3.one;
            brt.sizeDelta = new Vector2(200f, 65f);

            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = smoothButtonSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = HexColor("#E8A848");

            Outline btnOutline = btnObj.AddComponent<Outline>();
            btnOutline.effectColor = HexColor("#4E2A14");
            btnOutline.effectDistance = new Vector2(3f, -3f);

            Shadow btnShadow = btnObj.AddComponent<Shadow>();
            btnShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            btnShadow.effectDistance = new Vector2(0f, -6f);

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = HexColor("#E8A848");
            cb.highlightedColor = HexColor("#F5BC62");
            cb.pressedColor = HexColor("#C98A32");
            cb.selectedColor = HexColor("#E8A848");
            btn.colors = cb;

            btnObj.AddComponent<SaltBreadButtonPulse>();

            // Teks PLAY bersih di tengah tombol
            GameObject txtObj = new GameObject("PlayText");
            txtObj.transform.SetParent(btnObj.transform, false);

            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "PLAY";
            tmp.fontSize = 28;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = HexColor("#FFFDF7");
            tmp.outlineWidth = 0.12f;
            tmp.outlineColor = HexColor("#4E2A14");

            // Hubungkan ke GameManager
            if (GameManager.instance != null)
            {
                GameManager.instance.startMenuPanel = overlay;
                GameManager.instance.playButton = btn;
                btn.onClick.AddListener(GameManager.instance.StartGame);

                if (GameManager.instance.pauseButton != null)
                    GameManager.instance.pauseButton.gameObject.SetActive(false);
                if (GameManager.instance.pausePanel != null)
                    GameManager.instance.pausePanel.SetActive(false);
                if (GameManager.instance.gameOverPanel != null)
                    GameManager.instance.gameOverPanel.SetActive(false);
            }

            // Tombol KELUAR di bawah tombol PLAY (240 x 72)
            GameObject exitObj = new GameObject("ExitButton");
            exitObj.transform.SetParent(overlay.transform, false);

            RectTransform ert = exitObj.AddComponent<RectTransform>();
            ert.anchorMin = new Vector2(0.5f, 0.5f);
            ert.anchorMax = new Vector2(0.5f, 0.5f);
            ert.pivot = new Vector2(0.5f, 0.5f);
            ert.anchoredPosition = new Vector2(0f, -80f);
            ert.localScale = Vector3.one;
            ert.sizeDelta = new Vector2(180f, 56f);

            Image exitImg = exitObj.AddComponent<Image>();
            exitImg.sprite = smoothButtonSprite;
            exitImg.type = Image.Type.Sliced;
            exitImg.color = HexColor("#C87A32");

            Outline exitOutline = exitObj.AddComponent<Outline>();
            exitOutline.effectColor = HexColor("#4E2A14");
            exitOutline.effectDistance = new Vector2(3f, -3f);

            Shadow exitShadow = exitObj.AddComponent<Shadow>();
            exitShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            exitShadow.effectDistance = new Vector2(0f, -6f);

            Button exitBtn = exitObj.AddComponent<Button>();
            ColorBlock ecb = exitBtn.colors;
            ecb.normalColor = HexColor("#C87A32");
            ecb.highlightedColor = HexColor("#DC8C42");
            ecb.pressedColor = HexColor("#A66224");
            ecb.selectedColor = HexColor("#C87A32");
            exitBtn.colors = ecb;

            exitObj.AddComponent<SaltBreadButtonPulse>();
            exitBtn.onClick.AddListener(ExitGame);

            GameObject exitTxtObj = new GameObject("ExitText");
            exitTxtObj.transform.SetParent(exitObj.transform, false);

            RectTransform etrt = exitTxtObj.AddComponent<RectTransform>();
            etrt.anchorMin = Vector2.zero;
            etrt.anchorMax = Vector2.one;
            etrt.offsetMin = Vector2.zero;
            etrt.offsetMax = Vector2.zero;

            TextMeshProUGUI exitTmp = exitTxtObj.AddComponent<TextMeshProUGUI>();
            exitTmp.text = "KELUAR";
            exitTmp.fontSize = 22;
            exitTmp.fontStyle = FontStyles.Bold;
            exitTmp.characterSpacing = 4f;
            exitTmp.alignment = TextAlignmentOptions.Center;
            exitTmp.color = HexColor("#FFFDF7");
            exitTmp.outlineWidth = 0.12f;
            exitTmp.outlineColor = HexColor("#4E2A14");

            overlay.SetActive(true);
            Time.timeScale = 0f;
            if (GameManager.instance != null && GameManager.instance.bgmSource != null)
            {
                GameManager.instance.bgmSource.Pause();
            }
        }

        void SetupGameOverPanel()
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            if (smoothButtonSprite == null)
                smoothButtonSprite = CreateSmoothRoundedSprite();

            Transform goTf = null;
            foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "GameOverPanel")
                {
                    goTf = t;
                    break;
                }
            }
            if (goTf == null) return;

            GameObject goPanel = goTf.gameObject;
            RectTransform goRt = goPanel.GetComponent<RectTransform>();
            if (goRt != null)
            {
                goRt.anchorMin = Vector2.zero;
                goRt.anchorMax = Vector2.one;
                goRt.offsetMin = Vector2.zero;
                goRt.offsetMax = Vector2.zero;
            }

            // Paksa judul "GAME OVER!" simetris di tengah atas (0, 100)
            TextMeshProUGUI titleTmp = goPanel.GetComponentInChildren<TextMeshProUGUI>(true);
            if (titleTmp != null)
            {
                titleTmp.alignment = TextAlignmentOptions.Center;
                RectTransform firstChildRt = titleTmp.GetComponent<RectTransform>();
                if (firstChildRt != null)
                {
                    firstChildRt.anchorMin = new Vector2(0.5f, 0.5f);
                    firstChildRt.anchorMax = new Vector2(0.5f, 0.5f);
                    firstChildRt.pivot = new Vector2(0.5f, 0.5f);
                    firstChildRt.anchoredPosition = new Vector2(0f, 100f);
                }
            }

            // Tombol MAIN LAGI di (0, 0), 190 x 56
            try
            {
                CreateGameOverButton(
                    goTf,
                    "MainLagiButton",
                    "MAIN LAGI",
                    new Vector2(0f, 0f),
                    new Vector2(190f, 56f),
                    "#E8A848",
                    "#F5BC62",
                    "#C98A32",
                    () =>
                    {
                        PlayerPrefs.SetInt("IsRestarting", 1);
                        Time.timeScale = 1f;
                        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                    }
                );
            }
            catch (System.Exception e) { Debug.LogWarning("MainLagiButton: " + e.Message); }

            // Tombol KELUAR di (0, -72), 175 x 52
            try
            {
                CreateGameOverButton(
                    goTf,
                    "GameOverExitButton",
                    "KELUAR",
                    new Vector2(0f, -72f),
                    new Vector2(175f, 52f),
                    "#C87A32",
                    "#DC8C42",
                    "#A66224",
                    () => ExitGame()
                );
            }
            catch (System.Exception e) { Debug.LogWarning("GameOverExitButton: " + e.Message); }
        }

        void CreateGameOverButton(Transform parent, string objName, string label, Vector2 pos, Vector2 size, string normalHex, string hoverHex, string pressHex, UnityEngine.Events.UnityAction onClick)
        {
            if (parent.Find(objName) != null) return;

            GameObject btnObj = new GameObject(objName);
            btnObj.transform.SetParent(parent, false);

            RectTransform brt = btnObj.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = pos;
            brt.localScale = Vector3.one;
            brt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = smoothButtonSprite;
            img.type = Image.Type.Sliced;
            img.color = HexColor(normalHex);
            img.raycastTarget = true;

            Outline ol = btnObj.AddComponent<Outline>();
            ol.effectColor = HexColor("#4E2A14");
            ol.effectDistance = new Vector2(3f, -3f);

            Shadow sh = btnObj.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -6f);

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = HexColor(normalHex);
            cb.highlightedColor = HexColor(hoverHex);
            cb.pressedColor = HexColor(pressHex);
            cb.selectedColor = HexColor(normalHex);
            btn.colors = cb;

            btnObj.AddComponent<SaltBreadButtonPulse>();
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);

            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 20;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 3f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = HexColor("#FFFDF7");
            tmp.outlineWidth = 0.12f;
            tmp.outlineColor = HexColor("#4E2A14");
        }

        void ExitGame()
        {
            PlayerPrefs.SetInt("IsRestarting", 0);
            Time.timeScale = 1f;
            if (GameManager.instance != null && GameManager.instance.bgmSource != null)
            {
                GameManager.instance.bgmSource.Stop();
            }
            if (Application.CanStreamedLevelBeLoaded("Scene_MainMenu"))
            {
                SceneManager.LoadScene("Scene_MainMenu");
            }
            else
            {
                Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
            }
        }

        Sprite CreateSmoothRoundedSprite()
        {
            int w = 256, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float radius = 28f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Min(x, w - 1 - x);
                    float dy = Mathf.Min(y, h - 1 - y);

                    float alpha = 1f;
                    if (dx < radius && dy < radius)
                    {
                        float dist = Mathf.Sqrt((radius - dx) * (radius - dx) + (radius - dy) * (radius - dy));
                        alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    }

                    // Sorotan lembut di bagian atas
                    float shade = Mathf.Lerp(0.92f, 1.06f, (float)y / h);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(36, 36, 36, 36));
        }

        Color HexColor(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }
    }

    public class SaltBreadButtonPulse : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private bool isHovered = false;
        private bool isPressed = false;

        void Update()
        {
            float target = isPressed ? 0.95f : (isHovered ? 1.05f : 1f);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * target, Time.unscaledDeltaTime * 14f);
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) => isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => isPressed = false;
    }
}
