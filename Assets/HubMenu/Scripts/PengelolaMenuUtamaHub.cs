using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace DuniaGame.HubMenu
{
    // [KEYWORD: HUB_MAIN_MENU_CORE]
    // Pengendali Landing Page Gabungan "A.T.E.S ARCADE - Kelompok 4" (Scene_MainMenu):
    // Menghubungkan 4 tombol pilihan permainan (Tiki Ball Zone, Vintage Bakery, Lobo Run, Grid Breaker)
    // ke masing-masing scene menggunakan SceneManager.LoadScene(), selalu mereset Time.timeScale = 1f,
    // serta menampilkan notifikasi aman bila suatu scene belum terdaftar di Build Settings.
    public class PengelolaMenuUtamaHub : MonoBehaviour
    {
        [Header("Nama Adegan (Scene) Masing-Masing Game")]
        // [KEYWORD: TARGET_SCENE_4_GAME]
        // Nama file scene (.unity) milik keempat anggota tim yang dapat disesuaikan langsung di Unity Inspector.
        [Tooltip("Ubah di Inspector sesuai nama file .unity milik masing-masing anggota tim.")]
        [SerializeField] private string namaAdeganTikiBallZone = "Scene_TikiBallZone";
        [SerializeField] private string namaAdeganVintageBakery = "Scene_VintageBakery";
        [SerializeField] private string namaAdeganLoboRun = "LoboRun_Main";
        [SerializeField] private string namaAdeganGridBreaker = "Scene_RetroGridBreaker";

        [Header("Tombol Pilihan 4 Game")]
        // [KEYWORD: HUB_BUTTON_REFS]
        // Referensi 4 tombol MAIN SEKARANG pada masing-masing kartu game dan tombol KELUAR aplikasi.
        [SerializeField] private Button tombolTikiBallZone;
        [SerializeField] private Button tombolVintageBakery;
        [SerializeField] private Button tombolLoboRun;
        [SerializeField] private Button tombolGridBreaker;
        [SerializeField] private Button tombolKeluar;

        [Header("Notifikasi Status (Jika Adegan Belum Terdaftar di Build Settings)")]
        // [KEYWORD: HUB_NOTIFIKASI_REFS]
        // Panel pop-up informasi bila pemain menekan game yang scenenya belum masuk File > Build Settings.
        [SerializeField] private GameObject panelPesan;
        [SerializeField] private TMP_Text teksPesan;
        [SerializeField] private Button tombolTutupPesan;

        // [KEYWORD: HUB_AWAKE]
        // Mereset Time.timeScale = 1f (pengaman setelah keluar dari game yang sempat Pause/Game Over) dan mengikat tombol UI.
        private void Awake()
        {
            Time.timeScale = 1f;
            HubungkanTombol();
        }

        // [KEYWORD: HUB_START]
        // Memastikan Time.timeScale normal dan panel notifikasi tersembunyi saat Landing Page pertama kali muncul.
        private void Start()
        {
            Time.timeScale = 1f;
            if (panelPesan != null)
            {
                panelPesan.SetActive(false);
            }
        }

        // [KEYWORD: HUB_BIND_TOMBOL]
        // Menghubungkan event Button.onClick keempat kartu game ke BukaPermainan() dan tombol Keluar ke KeluarAplikasi().
        private void HubungkanTombol()
        {
            if (tombolTikiBallZone != null)
                tombolTikiBallZone.onClick.AddListener(() => BukaPermainan("Tiki Ball Zone", namaAdeganTikiBallZone));

            if (tombolVintageBakery != null)
                tombolVintageBakery.onClick.AddListener(() => BukaPermainan("Vintage Bakery", namaAdeganVintageBakery));

            if (tombolLoboRun != null)
                tombolLoboRun.onClick.AddListener(() => BukaPermainan("Lobo Run", namaAdeganLoboRun));

            if (tombolGridBreaker != null)
                tombolGridBreaker.onClick.AddListener(() => BukaPermainan("Grid Breaker", namaAdeganGridBreaker, "PermainanUtama"));

            if (tombolKeluar != null)
                tombolKeluar.onClick.AddListener(KeluarAplikasi);

            if (tombolTutupPesan != null)
                tombolTutupPesan.onClick.AddListener(TutupPesan);
        }

        // [KEYWORD: BUKA_SCENE_GAME_AMAN]
        // ALUR DATA: MENERIMA klik tombol kartu game dari pemain -> mengecek Build Settings lewat Application.CanStreamedLevelBeLoaded()
        //            -> bila tersedia, mengirim perpindahan scene ke Unity via SceneManager.LoadScene() menuju game tujuan (Tiki Ball Zone / Vintage Bakery / Lobo Run / Grid Breaker).
        //            -> bila belum terdaftar, mengirim pesan panduan ke TampilkanPesan() agar game tidak error/crash.
        public void BukaPermainan(string judulGame, string namaAdegan, string namaAdeganCadangan = null)
        {
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(namaAdegan) && Application.CanStreamedLevelBeLoaded(namaAdegan))
            {
                SceneManager.LoadScene(namaAdegan);
                return;
            }

            if (!string.IsNullOrEmpty(namaAdeganCadangan) && Application.CanStreamedLevelBeLoaded(namaAdeganCadangan))
            {
                SceneManager.LoadScene(namaAdeganCadangan);
                return;
            }

            TampilkanPesan(
                $"Permainan \"{judulGame}\" belum terdaftar di Build Settings.\n\n" +
                $"Pastikan adegan \"{namaAdegan}.unity\" sudah digabung dan ditambahkan ke File > Build Settings > Scenes In Build."
            );
        }

        // [KEYWORD: KONTROL_PANEL_PESAN]
        // Menampilkan atau menyembunyikan panel informasi status adegan.
        private void TampilkanPesan(string isi)
        {
            if (panelPesan != null && teksPesan != null)
            {
                teksPesan.text = isi;
                panelPesan.SetActive(true);
            }
            else
            {
                Debug.LogWarning($"[PengelolaMenuUtamaHub] {isi}");
            }
        }

        private void TutupPesan()
        {
            if (panelPesan != null)
            {
                panelPesan.SetActive(false);
            }
        }

        // [KEYWORD: KELUAR_APLIKASI_HUB]
        // Mereset Time.timeScale = 1f lalu menghentikan Play Mode (di Editor) atau menutup aplikasi (saat hasil Build).
        private void KeluarAplikasi()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
