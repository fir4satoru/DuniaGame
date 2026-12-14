using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using RetroGridBreaker.Permainan;

namespace RetroGridBreaker.Inti
{
    // [KEYWORD: PENGELOLA_PERMAINAN_CORE]
    // Pengendali Utama Siklus Permainan (Core Game Loop & State Manager):
    // Mengatur status global (MenuUtama, Bermain, Dijeda, TingkatSelesai, SemuaTingkatSelesai, Kalah),
    // pembuatan grid balok per tingkat, sistem 3 nyawa, skor akumulatif, Bola Kembar Tiga (total 3 bola),
    // durasi Coroutine Pelindung Bawah secara terpusat, serta penyiaran event ke PengelolaAntarmuka.
    // Menjadi pusat rujukan bagi PengelolaAntarmuka, PengendaliPemukul, PengendaliBola, Balok, ItemPenguat, dan ZonaJatuh.
    public class PengelolaPermainan : MonoBehaviour
    {
        // [KEYWORD: KONSTANTA_PERMAINAN]
        // Nama adegan utama dan batas total maksimum bola saat power-up Bola Kembar Tiga aktif (total 3, bukan +3).
        public const string NamaAdeganUtama = "PermainanUtama";
        private const int BatasTotalBolaKembarTiga = 3;

        // [KEYWORD: INDEKS_TINGKAT_AWAL]
        // Menyimpan tingkat awal yang dipilih pemain dari Menu Utama (0 = Tingkat 1, 1 = Tingkat 2, 2 = Tingkat 3).
        public static int IndeksTingkatAwal { get; set; } = 0;

        // [KEYWORD: PENGELOLA_PERMAINAN_SINGLETON]
        // Referensi statis global agar skrip lain dapat mengakses status/fungsi lewat "PengelolaPermainan.Instansi".
        public static PengelolaPermainan Instansi { get; private set; }

        [Header("Konfigurasi Tingkat (Minimal 3 Tingkat)")]
        // [KEYWORD: DAFTAR_KONFIGURASI_TINGKAT]
        // Array berisi aset ScriptableObject Tingkat_01, Tingkat_02, dan Tingkat_03.
        [SerializeField] private KonfigurasiTingkat[] daftarTingkat;

        [Header("Aturan Permainan")]
        // [KEYWORD: PARAMETER_ATURAN_GAME]
        // Jumlah nyawa awal pemain (default: 3 nyawa).
        [SerializeField] private int nyawaAwal = 3;
        // Durasi aktif penghalang Pelindung Bawah dalam satuan detik (default: 8 detik).
        [SerializeField] private float durasiPelindungBawah = 8f;

        [Header("Referensi Cetakan (Prefab)")]
        // [KEYWORD: REFERENSI_PREFAB]
        // Prefab bola, balok, dan item penguat yang di-Instantiate secara dinamis selama permainan berlangsung.
        [SerializeField] private PengendaliBola cetakanBola;
        [SerializeField] private Balok cetakanBalok;
        [SerializeField] private ItemPenguat cetakanItemPenguat;

        [Header("Referensi Objek di Adegan Permainan")]
        // [KEYWORD: REFERENSI_OBJEK_ARENA]
        // Referensi objek di scene (Pemukul, Pelindung Bawah, Batas Arena, serta wadah Hierarchy untuk Balok & Objek Dinamis).
        [SerializeField] private PengendaliPemukul pemukul;
        [SerializeField] private PengendaliPelindungBawah pelindungBawah;
        [SerializeField] private BatasArena batasArena;
        [SerializeField] private Transform wadahBalok;
        [SerializeField] private Transform wadahObjekDinamis;

        // [KEYWORD: EVENT_UI_EVENT_DRIVEN]
        // Kumpulan C# Action event untuk memperbarui PengelolaAntarmuka hanya saat nilai berubah (menghindari alokasi string di Update).
        public event Action<int> SaatSkorBerubah;
        public event Action<int> SaatNyawaBerubah;
        public event Action<int, int, string> SaatTingkatBerubah;
        public event Action<StatusPermainan> SaatStatusBerubah;
        public event Action<int, int, bool> SaatTingkatSelesai;
        public event Action<int> SaatPermainanBerakhir;
        public event Action<bool, int> SaatStatusPelindungBerubah;

        // [KEYWORD: PROPERTI_STATUS_GLOBAL]
        // Properti baca-saja status permainan, skor, nyawa, indeks tingkat, dan konfigurasi tingkat yang sedang aktif.
        public StatusPermainan StatusSaatIni { get; private set; } = StatusPermainan.MenuUtama;
        public int SkorSaatIni { get; private set; }
        public int NyawaSaatIni { get; private set; }
        public int IndeksTingkatSaatIni { get; private set; }
        public int TotalTingkat => daftarTingkat != null ? daftarTingkat.Length : 0;

        public KonfigurasiTingkat KonfigurasiTingkatAktif =>
            (daftarTingkat != null && IndeksTingkatSaatIni >= 0 && IndeksTingkatSaatIni < daftarTingkat.Length)
                ? daftarTingkat[IndeksTingkatSaatIni]
                : null;

        // [KEYWORD: PELACAK_OBJEK_AKTIF]
        // Daftar referensi seluruh bola, item penguat, dan balok yang sedang aktif agar mudah dibersihkan saat transisi.
        private readonly List<PengendaliBola> daftarBolaAktif = new List<PengendaliBola>();
        private readonly List<ItemPenguat> daftarPenguatAktif = new List<ItemPenguat>();
        private readonly List<Balok> daftarBalokAktif = new List<Balok>();

        // Referensi Coroutine tunggal Pelindung Bawah agar bisa dihentikan/diperbarui tanpa duplikasi.
        private Coroutine prosesPelindungBawah;
        // Penghitung jumlah balok tersisa pada tingkat aktif (mencapai 0 -> Tingkat Selesai).
        private int sisaBalok;

        // [KEYWORD: GAME_MANAGER_AWAKE]
        // Menetapkan pola Singleton dan melengkapi referensi objek scene secara otomatis bila belum terpasang di Inspector.
        private void Awake()
        {
            if (Instansi != null && Instansi != this)
            {
                Destroy(gameObject);
                return;
            }

            Instansi = this;
            TemukanReferensiAdegan();
        }

        // [KEYWORD: GAME_MANAGER_START]
        // Memastikan Time.timeScale = 1f lalu langsung masuk ke kondisi MenuUtama dalam adegan tunggal.
        private void Start()
        {
            Time.timeScale = 1f;
            KembaliKeMenuUtama(putarSuaraKlik: false);
        }

        // [KEYWORD: INPUT_JEDA_KEYBOARD]
        // Mendeteksi tombol Escape atau P (Input.GetKeyDown) untuk beralih antara status Bermain dan Dijeda.
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (StatusSaatIni == StatusPermainan.Bermain)
                {
                    JedaPermainan();
                }
                else if (StatusSaatIni == StatusPermainan.Dijeda)
                {
                    LanjutkanPermainan();
                }
            }
        }

        // [KEYWORD: PEMBERSIHAN_SIKLUS_OBJEK]
        // Menghentikan seluruh Coroutine saat objek nonaktif dan selalu mengembalikan Time.timeScale = 1f saat dihancurkan.
        private void OnDisable()
        {
            HentikanSemuaProsesTerpusat();
        }

        private void OnDestroy()
        {
            if (Instansi == this)
            {
                Instansi = null;
            }
            Time.timeScale = 1f;
        }

        // [KEYWORD: CARI_REFERENSI_OTOMATIS]
        // Menggunakan FindFirstObjectByType<T>() (API standar Unity 2023) untuk menemukan Pemukul, Pelindung, dan BatasArena jika kosong.
        private void TemukanReferensiAdegan()
        {
            if (pemukul == null)
            {
                pemukul = FindFirstObjectByType<PengendaliPemukul>();
            }
            if (pelindungBawah == null)
            {
                pelindungBawah = FindFirstObjectByType<PengendaliPelindungBawah>();
            }
            if (batasArena == null)
            {
                batasArena = FindFirstObjectByType<BatasArena>();
            }
            if (wadahBalok == null)
            {
                GameObject objek = new GameObject("WadahBalok");
                wadahBalok = objek.transform;
            }
            if (wadahObjekDinamis == null)
            {
                GameObject objek = new GameObject("WadahObjekDinamis");
                wadahObjekDinamis = objek.transform;
            }
        }

        // [KEYWORD: MULAI_DARI_MENU_UTAMA]
        // Dipanggil PengelolaAntarmuka saat pemain klik MULAI PERMAINAN atau TINGKAT 1/2/3:
        // Membatasi indeks dengan Mathf.Clamp, memutar musik permainan, mengaktifkan pemukul, lalu memulai permainan baru.
        public void MulaiDariMenuUtama(int indeksTingkat)
        {
            int batasMaks = daftarTingkat != null && daftarTingkat.Length > 0 ? daftarTingkat.Length - 1 : 0;
            IndeksTingkatAwal = Mathf.Clamp(indeksTingkat, 0, batasMaks);

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
                PengelolaSuara.Instansi.PutarMusikPermainan();
            }

            if (pemukul != null)
            {
                pemukul.gameObject.SetActive(true);
            }

            MulaiPermainanBaru();
        }

        // [KEYWORD: MULAI_PERMAINAN_BARU]
        // Mereset Time.timeScale ke 1f, membersihkan sisa ronde, mereset skor ke 0 dan nyawa ke 3 (Mathf.Max), lalu memuat tingkat terpilih.
        public void MulaiPermainanBaru()
        {
            Time.timeScale = 1f;
            BersihkanKeadaanSementara();

            if (pemukul != null)
            {
                pemukul.gameObject.SetActive(true);
            }

            SkorSaatIni = 0;
            NyawaSaatIni = Mathf.Max(1, nyawaAwal);
            int batasMaks = daftarTingkat != null && daftarTingkat.Length > 0 ? daftarTingkat.Length - 1 : 0;
            IndeksTingkatSaatIni = Mathf.Clamp(IndeksTingkatAwal, 0, batasMaks);

            SaatSkorBerubah?.Invoke(SkorSaatIni);
            SaatNyawaBerubah?.Invoke(NyawaSaatIni);

            MuatTingkat(IndeksTingkatSaatIni);
        }

        // [KEYWORD: ULANGI_PERMAINAN]
        // Dihubungkan ke tombol "ULANGI PERMAINAN" pada panel Jeda, Kemenangan (Tingkat 3), dan Permainan Berakhir.
        public void UlangiPermainan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
                PengelolaSuara.Instansi.PutarMusikPermainan();
            }

            MulaiPermainanBaru();
        }

        // [KEYWORD: LANJUT_TINGKAT_BERIKUTNYA]
        // Berpindah ke tingkat selanjutnya sambil mempertahankan SkorSaatIni yang sudah terkumpul.
        public void LanjutKeTingkatBerikutnya()
        {
            if (daftarTingkat == null || IndeksTingkatSaatIni + 1 >= daftarTingkat.Length)
            {
                return;
            }

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
                PengelolaSuara.Instansi.PutarMusikPermainan();
            }

            Time.timeScale = 1f;
            IndeksTingkatSaatIni++;
            MuatTingkat(IndeksTingkatSaatIni);
        }

        // [KEYWORD: JEDA_DAN_LANJUTKAN]
        // Menghentikan simulasi waktu (Time.timeScale = 0f) saat dijeda dan memulihkannya (Time.timeScale = 1f) saat dilanjutkan.
        public void JedaPermainan()
        {
            if (StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            AturStatus(StatusPermainan.Dijeda);
            Time.timeScale = 0f;

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }
        }

        public void LanjutkanPermainan()
        {
            if (StatusSaatIni != StatusPermainan.Dijeda)
            {
                return;
            }

            Time.timeScale = 1f;
            AturStatus(StatusPermainan.Bermain);

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
            }
        }

        // [KEYWORD: KEMBALI_KE_MENU_UTAMA]
        // Membersihkan bola, penguat, coroutine, dan balok, menyembunyikan pemukul, mengembalikan musik menu, dan reset Time.timeScale = 1f.
        public void KembaliKeMenuUtama(bool putarSuaraKlik = true)
        {
            if (PengelolaSuara.Instansi != null)
            {
                if (putarSuaraKlik)
                {
                    PengelolaSuara.Instansi.PutarKlikTombol();
                }
                PengelolaSuara.Instansi.PutarMusikMenuUtama();
            }

            Time.timeScale = 1f;
            BersihkanKeadaanSementara();
            BersihkanSemuaBalok();

            if (pemukul != null)
            {
                pemukul.gameObject.SetActive(false);
            }

            AturStatus(StatusPermainan.MenuUtama);
        }

        // [KEYWORD: MUAT_TINGKAT_FLOW]
        // Menyiapkan arena untuk indeksTingkat tertentu: bersihkan arena lama, reset posisi pemukul, bangun grid balok, dan pasang bola utama.
        private void MuatTingkat(int indeksTingkat)
        {
            BersihkanKeadaanSementara();
            BersihkanSemuaBalok();

            if (daftarTingkat == null || daftarTingkat.Length == 0)
            {
                Debug.LogError("[PengelolaPermainan] Daftar KonfigurasiTingkat kosong! Jalankan menu Alat > Retro Grid Breaker > Buat Aset dan Adegan.");
                return;
            }

            IndeksTingkatSaatIni = Mathf.Clamp(indeksTingkat, 0, daftarTingkat.Length - 1);
            KonfigurasiTingkat konfigurasi = daftarTingkat[IndeksTingkatSaatIni];

            if (pemukul != null)
            {
                pemukul.AturUlangPosisi();
            }

            BangunSusunanBalok(konfigurasi);
            MunculkanBolaDiPemukul(konfigurasi);

            AturStatus(StatusPermainan.Bermain);
            SaatTingkatBerubah?.Invoke(konfigurasi.nomorTingkat, daftarTingkat.Length, konfigurasi.judulTingkat);
        }

        // [KEYWORD: BANGUN_GRID_BALOK]
        // Membaca barisPola dari KonfigurasiTingkat, menghitung posisi X simetris di tengah layar, lalu memunculkan tiap Balok via Instantiate().
        private void BangunSusunanBalok(KonfigurasiTingkat konfigurasi)
        {
            sisaBalok = 0;

            if (konfigurasi == null || konfigurasi.barisPola == null || cetakanBalok == null)
            {
                Debug.LogError("[PengelolaPermainan] Konfigurasi tingkat atau cetakanBalok tidak valid.");
                return;
            }

            int jumlahBaris = konfigurasi.barisPola.Length;
            int jumlahKolom = Mathf.Max(1, konfigurasi.jumlahKolom);

            float lebarTotal = (jumlahKolom * konfigurasi.lebarBalok) + ((jumlahKolom - 1) * konfigurasi.jarakMendatar);
            float posisiAwalX = -lebarTotal * 0.5f + konfigurasi.lebarBalok * 0.5f;

            for (int baris = 0; baris < jumlahBaris; baris++)
            {
                for (int kolom = 0; kolom < jumlahKolom; kolom++)
                {
                    JenisBalok jenis = konfigurasi.AmbilJenisBalok(baris, kolom);
                    if (jenis == JenisBalok.Kosong)
                    {
                        continue;
                    }

                    float x = posisiAwalX + kolom * (konfigurasi.lebarBalok + konfigurasi.jarakMendatar);
                    float y = konfigurasi.posisiAtasSusunanY - baris * (konfigurasi.tinggiBalok + konfigurasi.jarakTegak);

                    Balok balok = Instantiate(cetakanBalok, new Vector3(x, y, 0f), Quaternion.identity, wadahBalok);
                    balok.name = $"Balok_{baris}_{kolom}_{jenis}";
                    balok.Inisialisasi(jenis, konfigurasi.AmbilSkorUntukJenis(jenis), konfigurasi.lebarBalok, konfigurasi.tinggiBalok, this);

                    daftarBalokAktif.Add(balok);
                    sisaBalok++;
                }
            }
        }

        // [KEYWORD: MUNCULKAN_BOLA_UTAMA]
        // Memunculkan 1 bola baru dari cetakanBola, mengatur kecepatan sesuai tingkat aktif, lalu menempelkannya di atas pemukul.
        private void MunculkanBolaDiPemukul(KonfigurasiTingkat konfigurasi)
        {
            if (cetakanBola == null || pemukul == null)
            {
                Debug.LogError("[PengelolaPermainan] cetakanBola atau pemukul belum terhubung.");
                return;
            }

            PengendaliBola bola = Instantiate(cetakanBola, pemukul.AmbilPosisiAwalBola(0.18f), Quaternion.identity, wadahObjekDinamis);
            bola.name = "Bola_Utama";
            float dasar = konfigurasi != null ? konfigurasi.kecepatanDasarBola : 8.5f;
            float minimum = konfigurasi != null ? konfigurasi.kecepatanMinimumBola : 7.0f;
            float maksimum = konfigurasi != null ? konfigurasi.kecepatanMaksimumBola : 13.0f;
            bola.AturKecepatan(dasar, minimum, maksimum);
            bola.TempelKePemukul(pemukul);

            daftarBolaAktif.Add(bola);
        }

        // [KEYWORD: TANGANI_BALOK_HANCUR]
        // Dipanggil oleh Balok tepat satu kali (anti double-hit):
        // Mengurangi sisaBalok, menambah skor, memutar SFX, menjatuhkan item penguat bila balok khusus, dan mengecek kondisi menang.
        public void TanganiBalokHancur(Balok balok, JenisBalok jenis, int nilaiSkor, Vector3 posisi)
        {
            if (StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            daftarBalokAktif.Remove(balok);
            sisaBalok = Mathf.Max(0, sisaBalok - 1);

            TambahSkor(nilaiSkor);

            if (PengelolaSuara.Instansi != null)
            {
                if (jenis == JenisBalok.Bonus)
                {
                    PengelolaSuara.Instansi.PutarBalokBonus();
                }
                else
                {
                    PengelolaSuara.Instansi.PutarBalokHancur();
                }
            }

            // Jatuhkan item penguat dari balok khusus
            if (jenis == JenisBalok.BolaKembarTiga)
            {
                MunculkanItemPenguat(JenisPenguat.BolaKembarTiga, posisi);
            }
            else if (jenis == JenisBalok.PelindungBawah)
            {
                MunculkanItemPenguat(JenisPenguat.PelindungBawah, posisi);
            }

            // Jika seluruh balok habis -> masuk layar Kemenangan
            if (sisaBalok <= 0)
            {
                TanganiTingkatSelesai();
            }
        }

        // [KEYWORD: TAMBAH_SKOR]
        // Menambah SkorSaatIni dan memicu event SaatSkorBerubah agar teks HUD langsung diperbarui.
        private void TambahSkor(int tambahan)
        {
            if (tambahan <= 0)
            {
                return;
            }

            SkorSaatIni += tambahan;
            SaatSkorBerubah?.Invoke(SkorSaatIni);
        }

        // [KEYWORD: MUNCULKAN_ITEM_PENGUAT]
        // Memunculkan prefab ItemPenguat di posisi balok khusus yang hancur dan mencatatnya ke daftarPenguatAktif.
        private void MunculkanItemPenguat(JenisPenguat jenis, Vector3 posisiMuncul)
        {
            if (cetakanItemPenguat == null)
            {
                return;
            }

            ItemPenguat item = Instantiate(cetakanItemPenguat, posisiMuncul, Quaternion.identity, wadahObjekDinamis);
            item.name = $"Penguat_{jenis}";
            item.Inisialisasi(jenis, this);
            daftarPenguatAktif.Add(item);
        }

        // [KEYWORD: TANGANI_PENGUAT_TERTANGKAP]
        // Dipanggil oleh ItemPenguat saat menyentuh pemukul: memutar SFX dan mengaktifkan Bola Kembar Tiga atau Pelindung Bawah.
        public void TanganiPenguatTertangkap(ItemPenguat item, JenisPenguat jenis)
        {
            daftarPenguatAktif.Remove(item);

            if (StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarAmbilPenguat();
            }

            switch (jenis)
            {
                case JenisPenguat.BolaKembarTiga:
                    AktifkanBolaKembarTiga();
                    break;
                case JenisPenguat.PelindungBawah:
                    AktifkanPelindungBawah(durasiPelindungBawah);
                    break;
            }
        }

        // [KEYWORD: TANGANI_PENGUAT_TERLEWAT]
        // Menghapus item penguat dari daftar aktif saat jatuh melewati ZonaJatuh tanpa mengurangi nyawa pemain.
        public void TanganiPenguatTerlewat(ItemPenguat item)
        {
            daftarPenguatAktif.Remove(item);
        }

        // [KEYWORD: LOGIKA_BOLA_KEMBAR_TIGA]
        // Menghasilkan TOTAL 3 bola aktif (bukan 3 bola tambahan):
        // Menghitung kekurangan bola dengan Mathf.Max(0, 3 - daftarBolaAktif.Count), memutar arah gerak dengan PutarVektor (-25° & +25°),
        // membatasi posisi X dengan Mathf.Clamp agar tidak menembus dinding, lalu langsung meluncurkannya.
        private void AktifkanBolaKembarTiga()
        {
            daftarBolaAktif.RemoveAll(b => b == null);

            if (daftarBolaAktif.Count == 0 || cetakanBola == null)
            {
                return;
            }

            KonfigurasiTingkat konfigurasi = KonfigurasiTingkatAktif;
            float kecepatanDasar = konfigurasi != null ? konfigurasi.kecepatanDasarBola : 8.5f;
            float kecepatanMin = konfigurasi != null ? konfigurasi.kecepatanMinimumBola : 7.0f;
            float kecepatanMaks = konfigurasi != null ? konfigurasi.kecepatanMaksimumBola : 13.0f;

            PengendaliBola bolaSumber = daftarBolaAktif[0];
            if (!bolaSumber.SudahDiluncurkan)
            {
                bolaSumber.Luncurkan(new Vector2(0f, 1f));
            }

            int bolaTambahanDiperlukan = Mathf.Max(0, BatasTotalBolaKembarTiga - daftarBolaAktif.Count);
            if (bolaTambahanDiperlukan == 0)
            {
                // Jika sudah ada 3 bola aktif, berikan bonus skor 50 tanpa menambah bola melewati batas 3
                TambahSkor(50);
                return;
            }

            Vector2 arahDasar = bolaSumber.ArahSaatIni;
            if (arahDasar.sqrMagnitude < 0.01f)
            {
                arahDasar = Vector2.up;
            }

            float[] sudutSebar = bolaTambahanDiperlukan == 2
                ? new float[] { -25f, 25f }
                : new float[] { 22f };

            for (int i = 0; i < bolaTambahanDiperlukan; i++)
            {
                Vector2 arah = PutarVektor(arahDasar, sudutSebar[i]).normalized;

                // Cegah arah menyebar terlalu datar agar bola tetap memantul naik/turun
                if (Mathf.Abs(arah.y) < 0.3f)
                {
                    arah.y = arah.y >= 0f ? 0.35f : -0.35f;
                    arah.Normalize();
                }

                Vector3 posisiMuncul = bolaSumber.transform.position + new Vector3((i == 0 ? -0.18f : 0.18f), 0.05f, 0f);
                if (batasArena != null)
                {
                    posisiMuncul.x = Mathf.Clamp(posisiMuncul.x, batasArena.BatasKiriDalam + 0.25f, batasArena.BatasKananDalam - 0.25f);
                }

                PengendaliBola bolaTambahan = Instantiate(cetakanBola, posisiMuncul, Quaternion.identity, wadahObjekDinamis);
                bolaTambahan.name = $"Bola_Tambahan_{i + 1}";
                bolaTambahan.AturKecepatan(kecepatanDasar, kecepatanMin, kecepatanMaks);
                bolaTambahan.LuncurkanLangsung(arah);

                daftarBolaAktif.Add(bolaTambahan);
            }

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarBolaKembarTiga();
            }
        }

        // [KEYWORD: COROUTINE_PELINDUNG_BAWAH]
        // Mengelola durasi Pelindung Bawah secara terpusat:
        // Memanggil StopCoroutine() bila sudah aktif lalu StartCoroutine() baru agar timer di-refresh tanpa duplikasi efek.
        private void AktifkanPelindungBawah(float durasi)
        {
            if (pelindungBawah == null)
            {
                return;
            }

            if (prosesPelindungBawah != null)
            {
                StopCoroutine(prosesPelindungBawah);
                prosesPelindungBawah = null;
            }

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarAktifPelindung();
            }

            prosesPelindungBawah = StartCoroutine(JalankanDurasiPelindungBawah(durasi));
        }

        // [KEYWORD: TIMER_PELINDUNG_BAWAH]
        // Menghitung mundur sisa waktu memakai Time.deltaTime dan Mathf.CeilToInt, lalu mengirim event ke HUD hanya saat angkanya berubah.
        private IEnumerator JalankanDurasiPelindungBawah(float durasi)
        {
            pelindungBawah.AturAktif(true);
            int detikTerakhirDilaporkan = -1;
            float sisaWaktu = durasi;

            while (sisaWaktu > 0f)
            {
                int detikBulat = Mathf.CeilToInt(sisaWaktu);
                if (detikBulat != detikTerakhirDilaporkan)
                {
                    detikTerakhirDilaporkan = detikBulat;
                    SaatStatusPelindungBerubah?.Invoke(true, detikBulat);
                }

                yield return null;
                sisaWaktu -= Time.deltaTime;
            }

            pelindungBawah.AturAktif(false);
            SaatStatusPelindungBerubah?.Invoke(false, 0);
            prosesPelindungBawah = null;
        }

        // [KEYWORD: LOGIKA_BOLA_JATUH_DAN_NYAWA]
        // Dipanggil ZonaJatuh saat sebuah bola keluar batas bawah:
        // 1. Menghancurkan bola tersebut dan menghapusnya dari daftarBolaAktif.
        // 2. Jika masih ada bola lain (daftarBolaAktif.Count > 0), nyawa TIDAK berkurang.
        // 3. Jika seluruh bola habis, nyawa berkurang 1; jika masih > 0 munculkan bola baru, jika 0 masuk Game Over.
        public void TanganiBolaJatuh(PengendaliBola bola)
        {
            daftarBolaAktif.Remove(bola);
            if (bola != null)
            {
                Destroy(bola.gameObject);
            }

            daftarBolaAktif.RemoveAll(b => b == null);

            if (StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            if (daftarBolaAktif.Count > 0)
            {
                return;
            }

            NyawaSaatIni = Mathf.Max(0, NyawaSaatIni - 1);
            SaatNyawaBerubah?.Invoke(NyawaSaatIni);

            if (NyawaSaatIni > 0)
            {
                if (PengelolaSuara.Instansi != null)
                {
                    PengelolaSuara.Instansi.PutarKehilanganNyawa();
                }

                if (pemukul != null)
                {
                    pemukul.AturUlangPosisi();
                }

                MunculkanBolaDiPemukul(KonfigurasiTingkatAktif);
            }
            else
            {
                TanganiPermainanBerakhir();
            }
        }

        // [KEYWORD: KONDISI_MENANG_TINGKAT]
        // Membersihkan objek sementara, mengecek apakah masih ada tingkat berikutnya, memutar SFX menang, dan memicu event panel Kemenangan.
        private void TanganiTingkatSelesai()
        {
            BersihkanKeadaanSementara();

            bool adaTingkatBerikutnya = daftarTingkat != null && (IndeksTingkatSaatIni + 1) < daftarTingkat.Length;
            AturStatus(adaTingkatBerikutnya ? StatusPermainan.TingkatSelesai : StatusPermainan.SemuaTingkatSelesai);

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarMenangTingkat();
            }

            int nomorTingkat = KonfigurasiTingkatAktif != null ? KonfigurasiTingkatAktif.nomorTingkat : (IndeksTingkatSaatIni + 1);
            SaatTingkatSelesai?.Invoke(nomorTingkat, SkorSaatIni, adaTingkatBerikutnya);
        }

        // [KEYWORD: KONDISI_GAME_OVER]
        // Membersihkan objek sementara, mengubah status ke Kalah, memutar SFX Game Over, dan memicu event panel Permainan Berakhir.
        private void TanganiPermainanBerakhir()
        {
            BersihkanKeadaanSementara();
            AturStatus(StatusPermainan.Kalah);

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarPermainanBerakhir();
            }

            SaatPermainanBerakhir?.Invoke(SkorSaatIni);
        }

        // [KEYWORD: BERSIHKAN_STATE_SEMENTARA]
        // Menghentikan coroutine penguat, mematikan Pelindung Bawah, serta menghancurkan seluruh bola dan item penguat jatuh.
        private void BersihkanKeadaanSementara()
        {
            HentikanSemuaProsesTerpusat();

            if (pelindungBawah != null)
            {
                pelindungBawah.AturAktif(false);
            }
            SaatStatusPelindungBerubah?.Invoke(false, 0);

            for (int i = daftarBolaAktif.Count - 1; i >= 0; i--)
            {
                if (daftarBolaAktif[i] != null)
                {
                    Destroy(daftarBolaAktif[i].gameObject);
                }
            }
            daftarBolaAktif.Clear();

            for (int i = daftarPenguatAktif.Count - 1; i >= 0; i--)
            {
                if (daftarPenguatAktif[i] != null)
                {
                    Destroy(daftarPenguatAktif[i].gameObject);
                }
            }
            daftarPenguatAktif.Clear();
        }

        // [KEYWORD: BERSIHKAN_SEMUA_BALOK]
        // Menghapus seluruh objek Balok di arena maupun anak transform wadahBalok sebelum memuat tingkat baru.
        private void BersihkanSemuaBalok()
        {
            for (int i = daftarBalokAktif.Count - 1; i >= 0; i--)
            {
                if (daftarBalokAktif[i] != null)
                {
                    Destroy(daftarBalokAktif[i].gameObject);
                }
            }
            daftarBalokAktif.Clear();

            if (wadahBalok != null)
            {
                for (int i = wadahBalok.childCount - 1; i >= 0; i--)
                {
                    Destroy(wadahBalok.GetChild(i).gameObject);
                }
            }

            sisaBalok = 0;
        }

        // [KEYWORD: HENTIKAN_COROUTINE_TERPUSAT]
        // Menghentikan Coroutine Pelindung Bawah jika masih berjalan agar tidak ada proses sisa di latar belakang.
        private void HentikanSemuaProsesTerpusat()
        {
            if (prosesPelindungBawah != null)
            {
                StopCoroutine(prosesPelindungBawah);
                prosesPelindungBawah = null;
            }
        }

        // [KEYWORD: UBAH_STATUS_PERMAINAN]
        // Mengubah StatusSaatIni dan menyiarkannya ke PengelolaAntarmuka lewat event SaatStatusBerubah.
        private void AturStatus(StatusPermainan statusBaru)
        {
            StatusSaatIni = statusBaru;
            SaatStatusBerubah?.Invoke(statusBaru);
        }

        // [KEYWORD: ROTASI_VEKTOR_2D]
        // Memutar vektor 2D sebesar sudut derajat menggunakan rumus rotasi trigonometri (Mathf.Deg2Rad, Mathf.Cos, Mathf.Sin).
        private static Vector2 PutarVektor(Vector2 vektor, float derajat)
        {
            float radian = derajat * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radian);
            float sin = Mathf.Sin(radian);
            return new Vector2(vektor.x * cos - vektor.y * sin, vektor.x * sin + vektor.y * cos);
        }
    }
}
