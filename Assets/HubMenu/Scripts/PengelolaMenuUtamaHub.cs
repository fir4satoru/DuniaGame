using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace DuniaGame.HubMenu
{
    /// <summary>
    /// Pengelola Landing Page / Hub Menu Utama "Dunia Game - Kelompok 4".
    /// Menyediakan navigasi ke 4 permainan (Tiki Ball Zone, Vintage Bakery, Lobo Run, Grid Breaker)
    /// dengan pengaman reset Time.timeScale dan pemeriksaan ketersediaan adegan di Build Settings.
    /// </summary>
    public class PengelolaMenuUtamaHub : MonoBehaviour
    {
        [Header("Nama Adegan (Scene) Masing-Masing Game")]
        [Tooltip("Ubah di Inspector sesuai nama file .unity milik masing-masing anggota tim.")]
        [SerializeField] private string namaAdeganTikiBallZone = "Scene_TikiBallZone";
        [SerializeField] private string namaAdeganVintageBakery = "Scene_VintageBakery";
        [SerializeField] private string namaAdeganLoboRun = "LoboRun_Main";
        [SerializeField] private string namaAdeganGridBreaker = "Scene_RetroGridBreaker";

        [Header("Tombol Pilihan 4 Game")]
        [SerializeField] private Button tombolTikiBallZone;
        [SerializeField] private Button tombolVintageBakery;
        [SerializeField] private Button tombolLoboRun;
        [SerializeField] private Button tombolGridBreaker;
        [SerializeField] private Button tombolKeluar;

        [Header("Notifikasi Status (Jika Adegan Belum Terdaftar di Build Settings)")]
        [SerializeField] private GameObject panelPesan;
        [SerializeField] private TMP_Text teksPesan;
        [SerializeField] private Button tombolTutupPesan;

        private void Awake()
        {
            // Selalu pastikan waktu normal saat masuk ke Landing Page
            Time.timeScale = 1f;
            HubungkanTombol();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (panelPesan != null)
            {
                panelPesan.SetActive(false);
            }
        }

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

        /// <summary>
        /// Membuka adegan permainan yang dipilih dengan aman.
        /// Jika adegan belum masuk Build Settings, menampilkan pemberitahuan tanpa galat.
        /// </summary>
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
