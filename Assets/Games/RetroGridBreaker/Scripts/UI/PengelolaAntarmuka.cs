using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Antarmuka
{
    /// <summary>
    /// Mengelola seluruh antarmuka (Menu Utama, Pilih Tingkat, Cara Bermain, Pengaturan Suara,
    /// Bilah Informasi Permainan, Jeda, Kemenangan, dan Permainan Berakhir) dalam satu adegan tunggal.
    /// Seluruh pembaruan teks TMP_Text hanya terjadi saat nilai berubah (tanpa alokasi teks di Update).
    /// </summary>
    public class PengelolaAntarmuka : MonoBehaviour
    {
        [Header("Panel Menu Utama")]
        [SerializeField] private GameObject panelMenuUtama;
        [SerializeField] private GameObject panelCaraBermain;
        [SerializeField] private Button tombolMulai;
        [SerializeField] private Button tombolPilihTingkat1;
        [SerializeField] private Button tombolPilihTingkat2;
        [SerializeField] private Button tombolPilihTingkat3;
        [SerializeField] private Button tombolPengaturanMenu;
        [SerializeField] private Button tombolCaraBermain;
        [SerializeField] private Button tombolTutupCaraBermain;
        [SerializeField] private Button tombolKeluar;

        [Header("Panel Pengaturan Suara")]
        [SerializeField] private GameObject panelPengaturan;
        [SerializeField] private Slider penggeserVolumeMusik;
        [SerializeField] private Slider penggeserVolumeEfek;
        [SerializeField] private TMP_Text teksNilaiVolumeMusik;
        [SerializeField] private TMP_Text teksNilaiVolumeEfek;
        [SerializeField] private Button tombolTutupPengaturan;

        [Header("Bilah Informasi Permainan")]
        [SerializeField] private GameObject bilahInformasiAtas;
        [SerializeField] private TMP_Text teksSkor;
        [SerializeField] private TMP_Text teksNyawa;
        [SerializeField] private TMP_Text teksTingkat;
        [SerializeField] private TMP_Text teksStatusPelindung;
        [SerializeField] private Button tombolJedaBilahAtas;

        [Header("Panel Jeda")]
        [SerializeField] private GameObject panelJeda;
        [SerializeField] private Button tombolLanjutkan;
        [SerializeField] private Button tombolUlangiDariJeda;
        [SerializeField] private Button tombolPengaturanDariJeda;
        [SerializeField] private Button tombolMenuUtamaDariJeda;

        [Header("Panel Kemenangan")]
        [SerializeField] private GameObject panelKemenangan;
        [SerializeField] private TMP_Text teksJudulKemenangan;
        [SerializeField] private TMP_Text teksPesanKemenangan;
        [SerializeField] private TMP_Text teksSkorKemenangan;
        [SerializeField] private Button tombolLanjutTingkat;
        [SerializeField] private Button tombolUlangiDariKemenangan;
        [SerializeField] private Button tombolMenuUtamaDariKemenangan;

        [Header("Panel Permainan Berakhir")]
        [SerializeField] private GameObject panelKalah;
        [SerializeField] private TMP_Text teksSkorKalah;
        [SerializeField] private Button tombolUlangiDariKalah;
        [SerializeField] private Button tombolMenuUtamaDariKalah;

        private PengelolaPermainan pengelolaTerhubung;

        private void Awake()
        {
            HubungkanTombol();
            HubungkanPenggeser();
        }

        private void Start()
        {
            SelaraskanPenggeserSuara();
            if (teksStatusPelindung != null)
            {
                teksStatusPelindung.gameObject.SetActive(false);
            }

            BerlanggananKePengelolaPermainan();
            TampilkanTampilanMenuUtama();
        }

        private void OnDestroy()
        {
            BerhentiBerlangganan();
            LepaskanPenggeser();
        }

        // Berlangganan semua event dari PengelolaPermainan agar UI hanya update saat data berubah
        private void BerlanggananKePengelolaPermainan()
        {
            pengelolaTerhubung = PengelolaPermainan.Instansi != null
                ? PengelolaPermainan.Instansi
                : FindFirstObjectByType<PengelolaPermainan>();

            if (pengelolaTerhubung == null)
            {
                return;
            }

            pengelolaTerhubung.SaatSkorBerubah += TanganiSkorBerubah;
            pengelolaTerhubung.SaatNyawaBerubah += TanganiNyawaBerubah;
            pengelolaTerhubung.SaatTingkatBerubah += TanganiTingkatBerubah;
            pengelolaTerhubung.SaatStatusBerubah += TanganiStatusBerubah;
            pengelolaTerhubung.SaatTingkatSelesai += TanganiTingkatSelesai;
            pengelolaTerhubung.SaatPermainanBerakhir += TanganiPermainanBerakhir;
            pengelolaTerhubung.SaatStatusPelindungBerubah += TanganiStatusPelindungBerubah;
        }

        // Melepas langganan event saat objek dihancurkan untuk mencegah kebocoran memori
        private void BerhentiBerlangganan()
        {
            if (pengelolaTerhubung == null)
            {
                return;
            }

            pengelolaTerhubung.SaatSkorBerubah -= TanganiSkorBerubah;
            pengelolaTerhubung.SaatNyawaBerubah -= TanganiNyawaBerubah;
            pengelolaTerhubung.SaatTingkatBerubah -= TanganiTingkatBerubah;
            pengelolaTerhubung.SaatStatusBerubah -= TanganiStatusBerubah;
            pengelolaTerhubung.SaatTingkatSelesai -= TanganiTingkatSelesai;
            pengelolaTerhubung.SaatPermainanBerakhir -= TanganiPermainanBerakhir;
            pengelolaTerhubung.SaatStatusPelindungBerubah -= TanganiStatusPelindungBerubah;
            pengelolaTerhubung = null;
        }

        // Menghubungkan seluruh tombol antarmuka ke fungsi aksinya masing-masing
        private void HubungkanTombol()
        {
            // Tombol Menu Utama
            if (tombolMulai != null) tombolMulai.onClick.AddListener(SaatMulaiDitekan);
            if (tombolPilihTingkat1 != null) tombolPilihTingkat1.onClick.AddListener(() => SaatPilihTingkatDitekan(0));
            if (tombolPilihTingkat2 != null) tombolPilihTingkat2.onClick.AddListener(() => SaatPilihTingkatDitekan(1));
            if (tombolPilihTingkat3 != null) tombolPilihTingkat3.onClick.AddListener(() => SaatPilihTingkatDitekan(2));
            if (tombolPengaturanMenu != null) tombolPengaturanMenu.onClick.AddListener(SaatBukaPengaturanDitekan);
            if (tombolCaraBermain != null) tombolCaraBermain.onClick.AddListener(SaatBukaCaraBermainDitekan);
            if (tombolTutupCaraBermain != null) tombolTutupCaraBermain.onClick.AddListener(SaatTutupCaraBermainDitekan);
            if (tombolKeluar != null) tombolKeluar.onClick.AddListener(SaatKeluarDitekan);

            // Tombol Pengaturan
            if (tombolTutupPengaturan != null) tombolTutupPengaturan.onClick.AddListener(SaatTutupPengaturanDitekan);

            // Tombol Bilah Atas & Jeda
            if (tombolJedaBilahAtas != null) tombolJedaBilahAtas.onClick.AddListener(SaatJedaDitekan);
            if (tombolLanjutkan != null) tombolLanjutkan.onClick.AddListener(SaatLanjutkanDitekan);
            if (tombolUlangiDariJeda != null) tombolUlangiDariJeda.onClick.AddListener(SaatUlangiDitekan);
            if (tombolPengaturanDariJeda != null) tombolPengaturanDariJeda.onClick.AddListener(SaatBukaPengaturanDitekan);
            if (tombolMenuUtamaDariJeda != null) tombolMenuUtamaDariJeda.onClick.AddListener(SaatMenuUtamaDitekan);

            // Tombol Kemenangan
            if (tombolLanjutTingkat != null) tombolLanjutTingkat.onClick.AddListener(SaatLanjutTingkatDitekan);
            if (tombolUlangiDariKemenangan != null) tombolUlangiDariKemenangan.onClick.AddListener(SaatUlangiDitekan);
            if (tombolMenuUtamaDariKemenangan != null) tombolMenuUtamaDariKemenangan.onClick.AddListener(SaatMenuUtamaDitekan);

            // Tombol Permainan Berakhir
            if (tombolUlangiDariKalah != null) tombolUlangiDariKalah.onClick.AddListener(SaatUlangiDitekan);
            if (tombolMenuUtamaDariKalah != null) tombolMenuUtamaDariKalah.onClick.AddListener(SaatMenuUtamaDitekan);
        }

        private void HubungkanPenggeser()
        {
            if (penggeserVolumeMusik != null)
            {
                penggeserVolumeMusik.onValueChanged.AddListener(SaatVolumeMusikDiubah);
            }
            if (penggeserVolumeEfek != null)
            {
                penggeserVolumeEfek.onValueChanged.AddListener(SaatVolumeEfekDiubah);
            }
        }

        private void LepaskanPenggeser()
        {
            if (penggeserVolumeMusik != null)
            {
                penggeserVolumeMusik.onValueChanged.RemoveListener(SaatVolumeMusikDiubah);
            }
            if (penggeserVolumeEfek != null)
            {
                penggeserVolumeEfek.onValueChanged.RemoveListener(SaatVolumeEfekDiubah);
            }
        }

        // Menyelaraskan posisi penggeser volume dengan nilai tersimpan di PengelolaSuara
        private void SelaraskanPenggeserSuara()
        {
            float musik = PengelolaSuara.Instansi != null ? PengelolaSuara.Instansi.VolumeMusik : 0.55f;
            float efek = PengelolaSuara.Instansi != null ? PengelolaSuara.Instansi.VolumeEfek : 0.85f;

            if (penggeserVolumeMusik != null)
            {
                penggeserVolumeMusik.SetValueWithoutNotify(musik);
            }
            if (penggeserVolumeEfek != null)
            {
                penggeserVolumeEfek.SetValueWithoutNotify(efek);
            }

            PerbaruiTeksPersenVolume(musik, efek);
        }

        private void SaatVolumeMusikDiubah(float nilai)
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.AturVolumeMusik(nilai);
            }
            PerbaruiTeksPersenVolume(nilai, penggeserVolumeEfek != null ? penggeserVolumeEfek.value : 0.85f);
        }

        private void SaatVolumeEfekDiubah(float nilai)
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.AturVolumeEfek(nilai);
            }
            PerbaruiTeksPersenVolume(penggeserVolumeMusik != null ? penggeserVolumeMusik.value : 0.55f, nilai);
        }

        private void PerbaruiTeksPersenVolume(float musik, float efek)
        {
            if (teksNilaiVolumeMusik != null)
            {
                teksNilaiVolumeMusik.SetText("{0}%", Mathf.RoundToInt(musik * 100f));
            }
            if (teksNilaiVolumeEfek != null)
            {
                teksNilaiVolumeEfek.SetText("{0}%", Mathf.RoundToInt(efek * 100f));
            }
        }

        // ==================== PENANGANAN KEJADIAN PERMAINAN ====================

        private void TanganiSkorBerubah(int skorBaru)
        {
            if (teksSkor != null)
            {
                teksSkor.SetText("SKOR: {0}", skorBaru);
            }
        }

        private void TanganiNyawaBerubah(int nyawaBaru)
        {
            if (teksNyawa != null)
            {
                teksNyawa.SetText("NYAWA: {0}", nyawaBaru);
            }
        }

        private void TanganiTingkatBerubah(int nomorTingkat, int jumlahTingkat, string judulTingkat)
        {
            if (teksTingkat != null)
            {
                teksTingkat.SetText("TINGKAT {0}/{1}", nomorTingkat, jumlahTingkat);
            }
        }

        private void TanganiStatusPelindungBerubah(bool aktif, int sisaDetik)
        {
            if (teksStatusPelindung == null)
            {
                return;
            }

            teksStatusPelindung.gameObject.SetActive(aktif);
            if (aktif)
            {
                teksStatusPelindung.SetText("PELINDUNG: {0} dtk", sisaDetik);
            }
        }

        private void TanganiStatusBerubah(StatusPermainan status)
        {
            switch (status)
            {
                case StatusPermainan.MenuUtama:
                    TampilkanTampilanMenuUtama();
                    break;
                case StatusPermainan.Bermain:
                    SembunyikanSemuaPanel();
                    if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(true);
                    break;
                case StatusPermainan.Dijeda:
                    SembunyikanSemuaPanel();
                    if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(true);
                    if (panelJeda != null) panelJeda.SetActive(true);
                    break;
            }
        }

        private void TanganiTingkatSelesai(int nomorTingkat, int skorAkhir, bool adaTingkatBerikutnya)
        {
            SembunyikanSemuaPanel();
            if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(true);

            if (panelKemenangan != null)
            {
                panelKemenangan.SetActive(true);
            }

            if (teksJudulKemenangan != null)
            {
                teksJudulKemenangan.text = adaTingkatBerikutnya
                    ? "TINGKAT SELESAI!"
                    : "SELURUH TINGKAT SELESAI!";
            }

            if (teksPesanKemenangan != null)
            {
                teksPesanKemenangan.text = adaTingkatBerikutnya
                    ? $"Selamat! Kamu berhasil menyelesaikan Tingkat {nomorTingkat}."
                    : "Luar biasa! Kamu telah menaklukkan seluruh tingkat Retro Grid Breaker!";
            }

            if (teksSkorKemenangan != null)
            {
                teksSkorKemenangan.SetText("SKOR AKHIR: {0}", skorAkhir);
            }

            // Tombol "Lanjut ke Tingkat Berikutnya" HANYA tampil bila masih ada tingkat selanjutnya
            if (tombolLanjutTingkat != null)
            {
                tombolLanjutTingkat.gameObject.SetActive(adaTingkatBerikutnya);
            }

            // Pada tingkat terakhir (Tingkat 3), tampilkan tombol Ulangi Permainan
            if (tombolUlangiDariKemenangan != null)
            {
                tombolUlangiDariKemenangan.gameObject.SetActive(!adaTingkatBerikutnya);
            }
        }

        private void TanganiPermainanBerakhir(int skorAkhir)
        {
            SembunyikanSemuaPanel();
            if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(true);

            if (panelKalah != null)
            {
                panelKalah.SetActive(true);
            }

            if (teksSkorKalah != null)
            {
                teksSkorKalah.SetText("SKOR AKHIR: {0}", skorAkhir);
            }
        }

        // ==================== AKSI TOMBOL ====================

        private void SaatMulaiDitekan()
        {
            SaatPilihTingkatDitekan(0);
        }

        private void SaatPilihTingkatDitekan(int indeksTingkat)
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.MulaiDariMenuUtama(indeksTingkat);
            }
        }

        private void SaatBukaPengaturanDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            SelaraskanPenggeserSuara();
            SembunyikanSemuaPanel();
            if (panelPengaturan != null) panelPengaturan.SetActive(true);
        }

        private void SaatTutupPengaturanDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            if (panelPengaturan != null) panelPengaturan.SetActive(false);

            if (PengelolaPermainan.Instansi == null || PengelolaPermainan.Instansi.StatusSaatIni == StatusPermainan.MenuUtama)
            {
                TampilkanTampilanMenuUtama();
            }
            else if (PengelolaPermainan.Instansi.StatusSaatIni == StatusPermainan.Dijeda)
            {
                if (panelJeda != null) panelJeda.SetActive(true);
            }
        }

        private void SaatBukaCaraBermainDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            SembunyikanSemuaPanel();
            if (panelCaraBermain != null) panelCaraBermain.SetActive(true);
        }

        private void SaatTutupCaraBermainDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            TampilkanTampilanMenuUtama();
        }

        private void SaatKeluarDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            Time.timeScale = 1f;

            // Jika sudah digabung dengan Hub Menu Utama tim (Scene_MainMenu), kembali ke Hub
            if (Application.CanStreamedLevelBeLoaded("Scene_MainMenu"))
            {
                if (PengelolaSuara.Instansi != null)
                {
                    PengelolaSuara.Instansi.HentikanMusik();
                }
                SceneManager.LoadScene("Scene_MainMenu");
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SaatJedaDitekan()
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.JedaPermainan();
            }
        }

        private void SaatLanjutkanDitekan()
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.LanjutkanPermainan();
            }
        }

        private void SaatUlangiDitekan()
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.UlangiPermainan();
            }
        }

        private void SaatLanjutTingkatDitekan()
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.LanjutKeTingkatBerikutnya();
            }
        }

        private void SaatMenuUtamaDitekan()
        {
            if (PengelolaPermainan.Instansi != null)
            {
                PengelolaPermainan.Instansi.KembaliKeMenuUtama();
            }
            else
            {
                TampilkanTampilanMenuUtama();
            }
        }

        // Menampilkan Menu Utama dan menyembunyikan bilah skor/nyawa permainan
        private void TampilkanTampilanMenuUtama()
        {
            SembunyikanSemuaPanel();
            if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(false);
            if (panelMenuUtama != null) panelMenuUtama.SetActive(true);
        }

        // Menyembunyikan seluruh panel lapisan sebelum membuka panel yang dituju
        private void SembunyikanSemuaPanel()
        {
            if (panelMenuUtama != null) panelMenuUtama.SetActive(false);
            if (panelCaraBermain != null) panelCaraBermain.SetActive(false);
            if (panelPengaturan != null) panelPengaturan.SetActive(false);
            if (panelJeda != null) panelJeda.SetActive(false);
            if (panelKemenangan != null) panelKemenangan.SetActive(false);
            if (panelKalah != null) panelKalah.SetActive(false);
        }
    }
}
