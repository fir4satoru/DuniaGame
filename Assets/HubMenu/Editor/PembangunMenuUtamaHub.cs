#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DuniaGame.HubMenu;

namespace DuniaGame.HubMenu.EditorTools
{
    /// <summary>
    /// Pembangun otomatis Landing Page / Hub Main Menu "Dunia Game - Kelompok 4"
    /// dengan tema Retro 70s Vintage Arcade yang selaras dengan Tiki Ball Zone, Vintage Bakery, Lobo Run, dan Grid Breaker.
    /// </summary>
    public static class PembangunMenuUtamaHub
    {
        private const string FolderSprites = "Assets/HubMenu/Sprites";
        private const string FolderScenes = "Assets/HubMenu/Scenes";
        private const string JalurSceneMainMenu = "Assets/HubMenu/Scenes/Scene_MainMenu.unity";

        // Palet Warna Retro 70-an Vintage (selaras dengan keempat game)
        private static readonly Color WarnaUnguLatar    = UbahHex("#312938");
        private static readonly Color WarnaUnguGelap    = UbahHex("#231D29");
        private static readonly Color WarnaKartu        = UbahHex("#2B2333");
        private static readonly Color WarnaHijauSage    = UbahHex("#89A194");
        private static readonly Color WarnaKrem         = UbahHex("#CFC89A");
        private static readonly Color WarnaOker         = UbahHex("#CB883A");
        private static readonly Color WarnaTerracotta   = UbahHex("#A14016");

        /// <summary>
        /// Versi otomatis tanpa dialog untuk eksekusi batchmode Unity.
        /// </summary>
        public static void BuatLandingPageHubBatch()
        {
            PastikanFolder();
            BuatIkonDanLatarRetro();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BangunSceneMainMenu();
            DaftarkanDiBuildSettingsIndexNol();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PembangunMenuUtamaHub] BATCH BERHASIL: Scene_MainMenu.unity & Build Settings selesai dibuat.");
        }

        [MenuItem("Alat/DuniaGame Hub/Buat Landing Page (Scene_MainMenu)")]
        public static void BuatLandingPageHub()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Matikan Mode Bermain Dulu",
                    "Matikan tombol Play (▶) terlebih dahulu sebelum menjalankan pembangun Landing Page.",
                    "Baik"
                );
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("DuniaGame Hub", "Menyiapkan folder & ikon retro...", 0.2f);
                PastikanFolder();
                BuatIkonDanLatarRetro();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                EditorUtility.DisplayProgressBar("DuniaGame Hub", "Membangun Scene_MainMenu.unity (16:9)...", 0.65f);
                BangunSceneMainMenu();

                EditorUtility.DisplayProgressBar("DuniaGame Hub", "Mendaftarkan Scene_MainMenu di indeks 0 Build Settings...", 0.90f);
                DaftarkanDiBuildSettingsIndexNol();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.ClearProgressBar();
                Debug.Log("[PembangunMenuUtamaHub] BERHASIL: Assets/HubMenu/Scenes/Scene_MainMenu.unity selesai dibuat dan didaftarkan di indeks 0 Build Settings.");
                EditorUtility.DisplayDialog(
                    "Landing Page Kelompok 4 - Selesai",
                    "Landing Page 'Dunia Game - Kelompok 4' dengan 4 pilihan game (Tiki Ball Zone, Vintage Bakery, Lobo Run, Grid Breaker) berhasil dibuat!\n\nBuka Assets/HubMenu/Scenes/Scene_MainMenu.unity lalu tekan Play (▶) untuk melihat tampilannya.",
                    "Baik"
                );
            }
            catch (Exception ex)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Galat Pembangun Hub", $"Terjadi kesalahan: {ex.Message}", "Tutup");
            }
        }

        private static void PastikanFolder()
        {
            if (!Directory.Exists(FolderSprites)) Directory.CreateDirectory(FolderSprites);
            if (!Directory.Exists(FolderScenes)) Directory.CreateDirectory(FolderScenes);
        }

        // ==================== 1. IKON PIKSEL RETRO 4 GAME ====================

        private static void BuatIkonDanLatarRetro()
        {
            SimpanIkonTiki($"{FolderSprites}/Ikon_TikiBallZone.png");
            SimpanIkonBakery($"{FolderSprites}/Ikon_VintageBakery.png");
            SimpanIkonLobo($"{FolderSprites}/Ikon_LoboRun.png");
            SimpanIkonGridBreaker($"{FolderSprites}/Ikon_GridBreaker.png");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string[] jalur =
            {
                $"{FolderSprites}/Ikon_TikiBallZone.png",
                $"{FolderSprites}/Ikon_VintageBakery.png",
                $"{FolderSprites}/Ikon_LoboRun.png",
                $"{FolderSprites}/Ikon_GridBreaker.png"
            };

            foreach (string p in jalur)
            {
                TextureImporter imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Point;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }
        }

        // Ikon 1: Tiki Ball Zone (Bola-bola puzzle melingkar + totem tiki)
        private static void SimpanIkonTiki(string path)
        {
            const int s = 48;
            Texture2D tex = BuatKanvasIkon(s, WarnaUnguGelap, WarnaHijauSage);
            GambarLingkaran(tex, 16, 30, 6, WarnaTerracotta);
            GambarLingkaran(tex, 26, 33, 6, WarnaOker);
            GambarLingkaran(tex, 34, 26, 6, WarnaHijauSage);
            GambarLingkaran(tex, 24, 17, 7, WarnaKrem);
            GambarKotak(tex, 21, 16, 2, 2, WarnaUnguGelap);
            GambarKotak(tex, 25, 16, 2, 2, WarnaUnguGelap);
            GambarKotak(tex, 21, 13, 6, 2, WarnaTerracotta);
            TulisPng(tex, path);
        }

        // Ikon 2: Vintage Bakery (Roti / kue hangat di keranjang vintage)
        private static void SimpanIkonBakery(string path)
        {
            const int s = 48;
            Texture2D tex = BuatKanvasIkon(s, WarnaUnguGelap, WarnaKrem);
            // Keranjang anyaman bawah
            GambarKotak(tex, 10, 10, 28, 12, WarnaOker);
            for (int x = 12; x < 36; x += 4) GambarKotak(tex, x, 10, 2, 12, WarnaTerracotta);
            GambarKotak(tex, 8, 20, 32, 4, WarnaKrem);
            // Roti / croissant & cupcake di atas keranjang
            GambarLingkaran(tex, 18, 28, 6, WarnaOker);
            GambarLingkaran(tex, 30, 28, 6, WarnaKrem);
            GambarLingkaran(tex, 24, 32, 6, WarnaTerracotta);
            GambarKotak(tex, 23, 37, 3, 3, WarnaKrem);
            TulisPng(tex, path);
        }

        // Ikon 3: Lobo Run (Gurun Wild West + kaktus & jalan)
        private static void SimpanIkonLobo(string path)
        {
            const int s = 48;
            Texture2D tex = BuatKanvasIkon(s, WarnaUnguGelap, WarnaOker);
            // Pasir & jalan gurun
            GambarKotak(tex, 4, 4, 40, 14, WarnaOker);
            GambarKotak(tex, 4, 18, 40, 12, UbahKecerahan(WarnaTerracotta, 0.7f));
            // Kaktus piksel hijau sage
            GambarKotak(tex, 12, 26, 4, 14, WarnaHijauSage);
            GambarKotak(tex, 8, 31, 4, 3, WarnaHijauSage);
            GambarKotak(tex, 16, 33, 4, 3, WarnaHijauSage);
            // Karakter pelari / serigala mini di jalan
            GambarKotak(tex, 26, 20, 10, 8, WarnaKrem);
            GambarKotak(tex, 32, 26, 4, 4, WarnaKrem);
            GambarKotak(tex, 34, 27, 2, 2, WarnaUnguGelap);
            TulisPng(tex, path);
        }

        // Ikon 4: Grid Breaker (Susunan balok warna + bola + pemukul)
        private static void SimpanIkonGridBreaker(string path)
        {
            const int s = 48;
            Texture2D tex = BuatKanvasIkon(s, WarnaUnguGelap, WarnaTerracotta);
            // 2 baris balok retro
            GambarKotak(tex, 7, 34, 10, 5, WarnaHijauSage);
            GambarKotak(tex, 19, 34, 10, 5, WarnaOker);
            GambarKotak(tex, 31, 34, 10, 5, WarnaKrem);

            GambarKotak(tex, 7, 27, 10, 5, WarnaTerracotta);
            GambarKotak(tex, 19, 27, 10, 5, WarnaHijauSage);
            GambarKotak(tex, 31, 27, 10, 5, WarnaOker);

            // Bola & pemukul
            GambarLingkaran(tex, 24, 19, 3, WarnaKrem);
            GambarKotak(tex, 13, 9, 22, 4, WarnaOker);
            GambarKotak(tex, 13, 9, 3, 4, WarnaKrem);
            GambarKotak(tex, 32, 9, 3, 4, WarnaKrem);
            TulisPng(tex, path);
        }

        private static Texture2D BuatKanvasIkon(int s, Color isi, Color bingkai)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool tepi = x < 3 || x >= s - 3 || y < 3 || y >= s - 3;
                    tex.SetPixel(x, y, tepi ? bingkai : isi);
                }
            }
            return tex;
        }

        // ==================== 2. PEMBANGUNAN SCENE_MAINMENU (16:9) ====================

        private static void BangunSceneMainMenu()
        {
            Scene adegan = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Kamera Utama
            GameObject camGo = new GameObject("KameraUtama");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WarnaUnguLatar;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            TambahkanCahayaGlobal2DJikaUrp();

            // EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // Kanvas 16:9 (1920x1080)
            GameObject canvasGo = new GameObject("KanvasLandingPage");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            PengelolaMenuUtamaHub pengelola = canvasGo.AddComponent<PengelolaMenuUtamaHub>();

            // Dekorasi Bingkai Kabinet Vintage di sekeliling layar
            BuatBingkaiLayar(canvas.transform);

            // Panel Kontainer Utama (tengah, lega & rapi)
            GameObject wadahUtama = BuatPanelBerbingkai(canvas.transform, "WadahLandingPage", new Vector2(1580f, 920f), WarnaUnguGelap, WarnaOker, 6f);

            // Strip retro 3 warna di atas dalam wadah
            BuatGaris(wadahUtama.transform, "StripAtas1", new Vector2(0f, 434f), new Vector2(1520f, 6f), WarnaHijauSage);
            BuatGaris(wadahUtama.transform, "StripAtas2", new Vector2(0f, 424f), new Vector2(1520f, 6f), WarnaOker);
            BuatGaris(wadahUtama.transform, "StripAtas3", new Vector2(0f, 414f), new Vector2(1520f, 6f), WarnaTerracotta);

            // Header: A.T.E.S ARCADE + KELOMPOK 4
            BuatTeksTmp(wadahUtama.transform, "JudulUtama", "A.T.E.S ARCADE", 72, WarnaKrem, new Vector2(0f, 345f), new Vector2(960f, 90f), FontStyles.Bold);

            // Pita Badge "KELOMPOK 4"
            GameObject pitaKelompok = BuatKotakWarna(wadahUtama.transform, "PitaKelompok4", new Vector2(0f, 266f), new Vector2(360f, 48f), WarnaTerracotta);
            BuatTeksTmp(pitaKelompok.transform, "TeksKelompok4", "KELOMPOK 4", 28, WarnaKrem, Vector2.zero, new Vector2(340f, 44f), FontStyles.Bold);

            BuatTeksTmp(wadahUtama.transform, "SubjudulPilih", "PILIH PERMAINAN UNTUK MULAI BERMAIN", 22, WarnaHijauSage, new Vector2(0f, 210f), new Vector2(900f, 36f), FontStyles.Bold);

            // 4 Kartu Pilihan Game (Grid 2 x 2)
            Button btnTiki = BuatKartuGame(
                wadahUtama.transform, "Kartu_TikiBallZone",
                new Vector2(-365f, 52f), new Vector2(680f, 236f),
                "TIKI BALL ZONE", "Puzzle Shooter Klasik",
                MuatSprite("Ikon_TikiBallZone"), WarnaHijauSage, WarnaUnguGelap
            );

            Button btnBakery = BuatKartuGame(
                wadahUtama.transform, "Kartu_VintageBakery",
                new Vector2(365f, 52f), new Vector2(680f, 236f),
                "VINTAGE BAKERY", "Arkade Tangkap Roti Vintage",
                MuatSprite("Ikon_VintageBakery"), WarnaKrem, WarnaUnguGelap
            );

            Button btnLobo = BuatKartuGame(
                wadahUtama.transform, "Kartu_LoboRun",
                new Vector2(-365f, -214f), new Vector2(680f, 236f),
                "LOBO RUN", "Wild West Crossing",
                MuatSprite("Ikon_LoboRun"), WarnaOker, WarnaUnguGelap
            );

            Button btnGrid = BuatKartuGame(
                wadahUtama.transform, "Kartu_GridBreaker",
                new Vector2(365f, -214f), new Vector2(680f, 236f),
                "GRID BREAKER", "Arkade Klasik 70-an",
                MuatSprite("Ikon_GridBreaker"), WarnaTerracotta, WarnaKrem
            );

            // Footer: Kredit kecil + Tombol Keluar
            BuatTeksTmp(wadahUtama.transform, "TeksFooter", "KOLEKSI PERMAINAN 2D RETRO  •  UNITY 2023", 20, WarnaKrem, new Vector2(-420f, -395f), new Vector2(620f, 40f), FontStyles.Normal)
                .alignment = TextAlignmentOptions.MidlineLeft;
            Button btnKeluar = BuatTombolRetro(wadahUtama.transform, "TombolKeluar", "KELUAR", new Vector2(565f, -395f), new Vector2(260f, 58f), WarnaTerracotta, WarnaKrem);

            // Panel Notifikasi (muncul jika salah satu scene game teman belum didaftarkan di Build Settings)
            GameObject panelPesan = BuatPanelLapisan(canvas.transform, "PanelNotifikasiHub", new Vector2(860f, 400f));
            BuatTeksTmp(panelPesan.transform, "JudulNotifikasi", "INFORMASI ADEGAN", 38, WarnaOker, new Vector2(0f, 125f), new Vector2(760f, 55f), FontStyles.Bold);
            TMP_Text teksPesan = BuatTeksTmp(panelPesan.transform, "IsiNotifikasi", "Adegan belum terdaftar.", 26, WarnaKrem, new Vector2(0f, 15f), new Vector2(760f, 150f), FontStyles.Normal);
            Button btnTutupPesan = BuatTombolRetro(panelPesan.transform, "TombolTutupNotifikasi", "MENGERTI", new Vector2(0f, -120f), new Vector2(300f, 62f), WarnaOker, WarnaUnguGelap);
            panelPesan.SetActive(false);

            // Hubungkan referensi PengelolaMenuUtamaHub
            AturBidangSerial(pengelola, "tombolTikiBallZone", btnTiki);
            AturBidangSerial(pengelola, "tombolVintageBakery", btnBakery);
            AturBidangSerial(pengelola, "tombolLoboRun", btnLobo);
            AturBidangSerial(pengelola, "tombolGridBreaker", btnGrid);
            AturBidangSerial(pengelola, "tombolKeluar", btnKeluar);
            AturBidangSerial(pengelola, "panelPesan", panelPesan);
            AturBidangSerial(pengelola, "teksPesan", teksPesan);
            AturBidangSerial(pengelola, "tombolTutupPesan", btnTutupPesan);

            EditorSceneManager.SaveScene(adegan, JalurSceneMainMenu);
        }

        private static void DaftarkanDiBuildSettingsIndexNol()
        {
            string[] adeganWajib =
            {
                JalurSceneMainMenu,
                "Assets/Games/RetroGridBreaker/Scenes/Scene_RetroGridBreaker.unity",
                "Assets/Games/VintageBakery/Scenes/Scene_VintageBakery.unity",
                "Assets/LoboRun/Scenes/LoboRun_Main.unity",
                "Assets/Games/TikiBallZone/Scenes/Scene_TikiBallZone.unity"
            };

            List<EditorBuildSettingsScene> daftar = new List<EditorBuildSettingsScene>();
            HashSet<string> sudahAda = new HashSet<string>();

            foreach (string jalur in adeganWajib)
            {
                if (File.Exists(jalur) && sudahAda.Add(jalur))
                {
                    daftar.Add(new EditorBuildSettingsScene(jalur, true));
                }
            }

            foreach (EditorBuildSettingsScene sc in EditorBuildSettings.scenes)
            {
                if (File.Exists(sc.path) && sudahAda.Add(sc.path))
                {
                    daftar.Add(sc);
                }
            }

            EditorBuildSettings.scenes = daftar.ToArray();
        }

        // ==================== HELPER UI ====================

        private static void BuatBingkaiLayar(Transform induk)
        {
            // Garis halus vertikal kiri & kanan ala wallpaper vintage
            for (int i = -840; i <= 840; i += 120)
            {
                BuatGaris(induk, $"GarisLatar_{i}", new Vector2(i, 0f), new Vector2(2f, 1080f), new Color(0.81f, 0.78f, 0.60f, 0.06f));
            }
        }

        private static Button BuatKartuGame(
            Transform induk, string nama, Vector2 posisi, Vector2 ukuran,
            string judul, string genre, Sprite ikon, Color warnaAksen, Color warnaTeksTombol)
        {
            GameObject kartu = BuatPanelBerbingkai(induk, nama, ukuran, WarnaKartu, warnaAksen, 5f);
            kartu.GetComponent<RectTransform>().anchoredPosition = posisi;

            // Strip aksen kiri di dalam kartu
            BuatGaris(kartu.transform, "StripKiri", new Vector2(-ukuran.x * 0.5f + 16f, 0f), new Vector2(8f, ukuran.y - 28f), warnaAksen);

            // Ikon Retro di sisi kiri kartu
            GameObject ikonGo = new GameObject("IkonGame", typeof(RectTransform), typeof(Image));
            ikonGo.transform.SetParent(kartu.transform, false);
            RectTransform rtIkon = ikonGo.GetComponent<RectTransform>();
            rtIkon.anchoredPosition = new Vector2(-210f, 0f);
            rtIkon.sizeDelta = new Vector2(150f, 150f);
            Image imgIkon = ikonGo.GetComponent<Image>();
            imgIkon.sprite = ikon;
            imgIkon.preserveAspect = true;

            // Judul & Genre di kanan ikon
            TMP_Text txtJudul = BuatTeksTmp(kartu.transform, "JudulGame", judul, 34, WarnaKrem, new Vector2(95f, 58f), new Vector2(410f, 50f), FontStyles.Bold);
            txtJudul.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text txtGenre = BuatTeksTmp(kartu.transform, "GenreGame", genre, 22, warnaAksen, new Vector2(95f, 12f), new Vector2(410f, 36f), FontStyles.Normal);
            txtGenre.alignment = TextAlignmentOptions.MidlineLeft;

            // Tombol MAIN
            Button btnMain = BuatTombolRetro(kartu.transform, $"TombolMain_{nama}", "MAIN SEKARANG", new Vector2(55f, -58f), new Vector2(330f, 58f), warnaAksen, warnaTeksTombol);
            return btnMain;
        }

        private static GameObject BuatPanelLapisan(Transform induk, string nama, Vector2 ukuranKartu)
        {
            GameObject gelap = new GameObject(nama, typeof(RectTransform), typeof(Image));
            gelap.transform.SetParent(induk, false);
            RectTransform rt = gelap.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            gelap.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.10f, 0.82f);

            BuatPanelBerbingkai(gelap.transform, $"{nama}_Kartu", ukuranKartu, WarnaUnguGelap, WarnaOker, 6f);
            return gelap;
        }

        private static GameObject BuatPanelBerbingkai(Transform induk, string nama, Vector2 ukuran, Color warnaIsi, Color warnaBingkai, float tebalBingkai)
        {
            GameObject luar = new GameObject(nama, typeof(RectTransform), typeof(Image));
            luar.transform.SetParent(induk, false);
            RectTransform rt = luar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = ukuran;
            luar.GetComponent<Image>().color = warnaBingkai;

            GameObject dalam = new GameObject("LatarDalam", typeof(RectTransform), typeof(Image));
            dalam.transform.SetParent(luar.transform, false);
            RectTransform rtDalam = dalam.GetComponent<RectTransform>();
            rtDalam.anchorMin = Vector2.zero;
            rtDalam.anchorMax = Vector2.one;
            rtDalam.offsetMin = new Vector2(tebalBingkai, tebalBingkai);
            rtDalam.offsetMax = new Vector2(-tebalBingkai, -tebalBingkai);
            dalam.GetComponent<Image>().color = warnaIsi;

            return luar;
        }

        private static GameObject BuatKotakWarna(Transform induk, string nama, Vector2 pos, Vector2 ukuran, Color warna)
        {
            GameObject go = new GameObject(nama, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(induk, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = ukuran;
            go.GetComponent<Image>().color = warna;
            return go;
        }

        private static void BuatGaris(Transform induk, string nama, Vector2 pos, Vector2 ukuran, Color warna)
        {
            BuatKotakWarna(induk, nama, pos, ukuran, warna);
        }

        private static TMP_Text BuatTeksTmp(Transform induk, string nama, string isi, float ukuranHuruf, Color warna, Vector2 pos, Vector2 ukuran, FontStyles gaya)
        {
            GameObject go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = ukuran;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = isi;
            tmp.fontSize = ukuranHuruf;
            tmp.color = warna;
            tmp.fontStyle = gaya;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;

            TMP_FontAsset font = AmbilHurufTmpAman();
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button BuatTombolRetro(Transform induk, string nama, string label, Vector2 pos, Vector2 ukuran, Color warnaLatar, Color warnaTeks)
        {
            GameObject go = new GameObject(nama, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(induk, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = ukuran;

            go.GetComponent<Image>().color = Color.white;
            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = warnaLatar;
            cb.highlightedColor = UbahKecerahan(warnaLatar, 1.15f);
            cb.pressedColor = UbahKecerahan(warnaLatar, 0.85f);
            cb.selectedColor = warnaLatar;
            cb.colorMultiplier = 1f;
            btn.colors = cb;

            TMP_Text lbl = BuatTeksTmp(go.transform, "TeksTombol", label, 24, warnaTeks, Vector2.zero, ukuran - new Vector2(16f, 8f), FontStyles.Bold);
            lbl.raycastTarget = false;
            return btn;
        }

        private static void TambahkanCahayaGlobal2DJikaUrp()
        {
            Type tipe = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (tipe == null) return;

            GameObject go = new GameObject("CahayaGlobal2D");
            Component comp = go.AddComponent(tipe);
            SerializedObject so = new SerializedObject(comp);
            SerializedProperty lt = so.FindProperty("m_LightType");
            if (lt != null) lt.intValue = 4;
            SerializedProperty inten = so.FindProperty("m_Intensity");
            if (inten != null) inten.floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_FontAsset AmbilHurufTmpAman()
        {
            try
            {
                if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                    return TMP_Settings.defaultFontAsset;
            }
            catch { }

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids != null && guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }

        private static Sprite MuatSprite(string nama) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{FolderSprites}/{nama}.png");

        private static void AturBidangSerial(UnityEngine.Object sasaran, string bidang, UnityEngine.Object nilai)
        {
            SerializedObject so = new SerializedObject(sasaran);
            SerializedProperty p = so.FindProperty(bidang);
            if (p != null)
            {
                p.objectReferenceValue = nilai;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void GambarKotak(Texture2D tex, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h && y < tex.height; y++)
                for (int x = x0; x < x0 + w && x < tex.width; x++)
                    if (x >= 0 && y >= 0) tex.SetPixel(x, y, c);
        }

        private static void GambarLingkaran(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                            tex.SetPixel(x, y, c);
        }

        private static void TulisPng(Texture2D tex, string path)
        {
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Color UbahHex(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;

        private static Color UbahKecerahan(Color c, float f) =>
            new Color(Mathf.Clamp01(c.r * f), Mathf.Clamp01(c.g * f), Mathf.Clamp01(c.b * f), c.a);
    }
}
#endif
