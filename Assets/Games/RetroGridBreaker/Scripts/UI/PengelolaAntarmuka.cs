using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Antarmuka
{
    // [KEYWORD: PENGELOLA_ANTARMUKA_CORE]
    // Pengendali Seluruh Antarmuka Pengguna (UI Manager):
    // Mengatur Menu Utama (termasuk 3 tombol Pilih Tingkat), Cara Bermain, Pengaturan Suara (terhubung langsung ke PengelolaSuara),
    // Bilah Informasi Atas (HUD), Panel Jeda, Panel Kemenangan, dan Panel Permainan Berakhir dalam 1 adegan tunggal.
    // Seluruh pembaruan TMP_Text bersifat event-driven (berlangganan event PengelolaPermainan, tanpa alokasi string di Update).
    public class PengelolaAntarmuka : MonoBehaviour
    {
        [Header("Panel Menu Utama")]
        // [KEYWORD: UI_REFS_MENU_UTAMA]
        // Referensi panel Menu Utama, panel Cara Bermain, tombol Mulai, 3 tombol Pilih Tingkat (1-3), Pengaturan, dan Keluar.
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
        // [KEYWORD: UI_REFS_PENGATURAN_AUDIO]
        // Referensi panel Pengaturan, slider Volume Musik & Efek Suara, label persentase TMP_Text, dan tombol Tutup.
        [SerializeField] private GameObject panelPengaturan;
        [SerializeField] private Slider penggeserVolumeMusik;
        [SerializeField] private Slider penggeserVolumeEfek;
        [SerializeField] private TMP_Text teksNilaiVolumeMusik;
        [SerializeField] private TMP_Text teksNilaiVolumeEfek;
        [SerializeField] private Button tombolTutupPengaturan;

        [Header("Bilah Informasi Permainan")]
        // [KEYWORD: UI_REFS_HUD]
        // Bilah HUD atas (tersembunyi di Menu Utama) berisi teks Skor, Nyawa, Tingkat, Timer Pelindung Bawah, dan tombol Jeda.
        [SerializeField] private GameObject bilahInformasiAtas;
        [SerializeField] private TMP_Text teksSkor;
        [SerializeField] private TMP_Text teksNyawa;
        [SerializeField] private TMP_Text teksTingkat;
        [SerializeField] private TMP_Text teksStatusPelindung;
        [SerializeField] private Button tombolJedaBilahAtas;

        [Header("Panel Jeda")]
        // [KEYWORD: UI_REFS_JEDA]
        // Panel overlay saat permainan dijeda beserta tombol Lanjutkan, Ulangi Permainan, Pengaturan, dan Menu Utama.
        [SerializeField] private GameObject panelJeda;
        [SerializeField] private Button tombolLanjutkan;
        [SerializeField] private Button tombolUlangiDariJeda;
        [SerializeField] private Button tombolPengaturanDariJeda;
        [SerializeField] private Button tombolMenuUtamaDariJeda;

        [Header("Panel Kemenangan")]
        // [KEYWORD: UI_REFS_KEMENANGAN]
        // Panel overlay saat seluruh balok hancur; tombolLanjutTingkat otomatis disembunyikan pada tingkat terakhir (Tingkat 3).
        [SerializeField] private GameObject panelKemenangan;
        [SerializeField] private TMP_Text teksJudulKemenangan;
        [SerializeField] private TMP_Text teksPesanKemenangan;
        [SerializeField] private TMP_Text teksSkorKemenangan;
        [SerializeField] private Button tombolLanjutTingkat;
        [SerializeField] private Button tombolUlangiDariKemenangan;
        [SerializeField] private Button tombolMenuUtamaDariKemenangan;

        [Header("Panel Permainan Berakhir")]
        // [KEYWORD: UI_REFS_GAME_OVER]
        // Panel overlay saat seluruh nyawa habis beserta skor akhir, tombol Ulangi Permainan, dan Menu Utama.
        [SerializeField] private GameObject panelKalah;
        [SerializeField] private TMP_Text teksSkorKalah;
        [SerializeField] private Button tombolUlangiDariKalah;
        [SerializeField] private Button tombolMenuUtamaDariKalah;

        // Referensi PengelolaPermainan yang sedang dilanggani event-nya agar dapat dilepas dengan aman saat OnDestroy().
        private PengelolaPermainan pengelolaTerhubung;

        // [KEYWORD: UI_AWAKE]
        // Mendaftarkan seluruh listener tombol (Button.onClick) dan penggeser volume (Slider.onValueChanged).
        private void Awake()
        {
            HubungkanTombol();
            HubungkanPenggeser();
        }

        // [KEYWORD: UI_START]
        // Menyelaraskan nilai awal slider audio, menyembunyikan teks status pelindung, berlangganan event PengelolaPermainan,
        // lalu langsung menampilkan Menu Utama.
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

        // [KEYWORD: UI_ONDESTROY]
        // Melepas seluruh langganan event C# dan listener slider untuk mencegah memory leak saat pindah scene.
        private void OnDestroy()
        {
            BerhentiBerlangganan();
            LepaskanPenggeser();
        }

        // [KEYWORD: LANGGANAN_EVENT_GAME]
        // Menemukan PengelolaPermainan (via Instansi atau FindFirstObjectByType) lalu berlangganan 7 event perubahan state/HUD.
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

        // [KEYWORD: LEPAS_EVENT_GAME]
        // Melepas seluruh 7 langganan event dari PengelolaPermainan.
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

        // [KEYWORD: HUBUNGKAN_TOMBOL_ONCLICK]
        // Menyambungkan setiap Button.onClick.AddListener ke fungsi handler aksinya masing-masing.
        private void HubungkanTombol()
        {
            if (tombolMulai != null) tombolMulai.onClick.AddListener(SaatMulaiDitekan);
            if (tombolPilihTingkat1 != null) tombolPilihTingkat1.onClick.AddListener(() => SaatPilihTingkatDitekan(0));
            if (tombolPilihTingkat2 != null) tombolPilihTingkat2.onClick.AddListener(() => SaatPilihTingkatDitekan(1));
            if (tombolPilihTingkat3 != null) tombolPilihTingkat3.onClick.AddListener(() => SaatPilihTingkatDitekan(2));
            if (tombolPengaturanMenu != null) tombolPengaturanMenu.onClick.AddListener(SaatBukaPengaturanDitekan);
            if (tombolCaraBermain != null) tombolCaraBermain.onClick.AddListener(SaatBukaCaraBermainDitekan);
            if (tombolTutupCaraBermain != null) tombolTutupCaraBermain.onClick.AddListener(SaatTutupCaraBermainDitekan);
            if (tombolKeluar != null) tombolKeluar.onClick.AddListener(SaatKeluarDitekan);

            if (tombolTutupPengaturan != null) tombolTutupPengaturan.onClick.AddListener(SaatTutupPengaturanDitekan);

            if (tombolJedaBilahAtas != null) tombolJedaBilahAtas.onClick.AddListener(SaatJedaDitekan);
            if (tombolLanjutkan != null) tombolLanjutkan.onClick.AddListener(SaatLanjutkanDitekan);
            if (tombolUlangiDariJeda != null) tombolUlangiDariJeda.onClick.AddListener(SaatUlangiDitekan);
            if (tombolPengaturanDariJeda != null) tombolPengaturanDariJeda.onClick.AddListener(SaatBukaPengaturanDitekan);
            if (tombolMenuUtamaDariJeda != null) tombolMenuUtamaDariJeda.onClick.AddListener(SaatMenuUtamaDitekan);

            if (tombolLanjutTingkat != null) tombolLanjutTingkat.onClick.AddListener(SaatLanjutTingkatDitekan);
            if (tombolUlangiDariKemenangan != null) tombolUlangiDariKemenangan.onClick.AddListener(SaatUlangiDitekan);
            if (tombolMenuUtamaDariKemenangan != null) tombolMenuUtamaDariKemenangan.onClick.AddListener(SaatMenuUtamaDitekan);

            if (tombolUlangiDariKalah != null) tombolUlangiDariKalah.onClick.AddListener(SaatUlangiDitekan);
            if (tombolMenuUtamaDariKalah != null) tombolMenuUtamaDariKalah.onClick.AddListener(SaatMenuUtamaDitekan);
        }

        // [KEYWORD: HUBUNGKAN_SLIDER_AUDIO]
        // Mendaftarkan dan melepas listener Slider.onValueChanged untuk volume musik & efek suara.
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

        // [KEYWORD: SINKRONISASI_SLIDER_AUDIO]
        // ALUR DATA: MENGAMBIL nilai VolumeMusik & VolumeEfek dari PengelolaSuara.Instansi -> menampilkannya ke Slider & label "%" di UI.
        // FUNGSI UNITY: Slider.SetValueWithoutNotify() mengubah posisi tuas slider tanpa memicu event onValueChanged (mencegah penyimpanan PlayerPrefs berulang).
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

        // [KEYWORD: PERUBAHAN_VOLUME_SLIDER]
        // ALUR DATA: MENERIMA nilai float (0..1) dari Slider UI saat digeser pemain -> MENGIRIMkannya ke PengelolaSuara (AturVolumeMusik / AturVolumeEfek)
        //            untuk langsung diterapkan ke AudioSource dan disimpan ke PlayerPrefs, lalu memperbarui teks persentase.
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

        // [KEYWORD: FORMAT_TEKS_VOLUME]
        // ALUR DATA: Menerima nilai 0..1 -> menampilkan persentase bulat "0%".."100%" ke teksNilaiVolumeMusik & teksNilaiVolumeEfek.
        // FUNGSI MATH & TMP: Mathf.RoundToInt(x * 100f) membulatkan angka desimal ke bilangan bulat terdekat; TMP_Text.SetText() hemat alokasi memori.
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

        // [KEYWORD: HANDLER_EVENT_HUD]
        // ALUR DATA: MENERIMA DATA kiriman event dari PengelolaPermainan (SaatSkorBerubah, SaatNyawaBerubah, SaatTingkatBerubah, SaatStatusPelindungBerubah)
        //            -> menampilkannya langsung ke TMP_Text di HUD memakai SetText() (event-driven, nol alokasi di Update).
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

        // [KEYWORD: HANDLER_PERUBAHAN_STATUS]
        // Menyelaraskan panel yang tampil (MenuUtama, Bermain, atau Dijeda) setiap kali StatusPermainan berubah.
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

        // [KEYWORD: HANDLER_PANEL_KEMENANGAN]
        // Menampilkan informasi keberhasilan dan skor akhir; menyembunyikan tombol "Lanjut ke Tingkat Berikutnya" di Tingkat 3.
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

            if (tombolLanjutTingkat != null)
            {
                tombolLanjutTingkat.gameObject.SetActive(adaTingkatBerikutnya);
            }

            if (tombolUlangiDariKemenangan != null)
            {
                tombolUlangiDariKemenangan.gameObject.SetActive(!adaTingkatBerikutnya);
            }
        }

        // [KEYWORD: HANDLER_PANEL_GAME_OVER]
        // Menampilkan panel Permainan Berakhir beserta skor akhir ketika seluruh nyawa pemain telah habis.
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

        // [KEYWORD: AKSI_TOMBOL_NAVIGASI]
        // ALUR DATA: MENERIMA klik tombol dari pemain -> MENGIRIM perintah aksi ke PengelolaPermainan.Instansi
        //            (MulaiDariMenuUtama, JedaPermainan, LanjutkanPermainan, UlangiPermainan, LanjutKeTingkatBerikutnya, KembaliKeMenuUtama).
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

        // [KEYWORD: AKSI_KELUAR_KE_HUB]
        // Mereset Time.timeScale = 1f dan mengecek Application.CanStreamedLevelBeLoaded("Scene_MainMenu"):
        // Jika Landing Page Kelompok 4 (A.T.E.S ARCADE) terdaftar di Build Settings, hentikan musik lalu kembali ke Hub.
        private void SaatKeluarDitekan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }

            Time.timeScale = 1f;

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

        // [KEYWORD: KONTROL_VISIBILITAS_PANEL]
        // Mengatur tampil/sembunyinya panel Menu Utama dan seluruh overlay agar tidak pernah saling menumpuk.
        private void TampilkanTampilanMenuUtama()
        {
            SembunyikanSemuaPanel();
            if (bilahInformasiAtas != null) bilahInformasiAtas.SetActive(false);
            if (panelMenuUtama != null) panelMenuUtama.SetActive(true);
        }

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
