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
        // ALUR DATA: Menerima indeksTingkat (0/1/2) dari PengelolaAntarmuka (tombol MULAI / TINGKAT 1-3)
        //            -> menyimpannya ke IndeksTingkatAwal -> memanggil PengelolaSuara.PutarMusikPermainan() -> menjalankan MulaiPermainanBaru().
        // FUNGSI MATH: Mathf.Clamp(indeks, 0, batasMaks) mencegah indeks array keluar batas (IndexOutOfRangeException).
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
        // ALUR DATA: Mengatur SkorSaatIni = 0 & NyawaSaatIni = 3 -> MENGIRIM DATA ke PengelolaAntarmuka lewat event SaatSkorBerubah & SaatNyawaBerubah
        //            -> lalu memanggil MuatTingkat() untuk membangun grid balok dan bola.
        // FUNGSI MATH: Mathf.Max(1, nyawaAwal) menjamin pemain selalu mulai dengan minimal 1 nyawa; Mathf.Clamp() mengunci indeks tingkat.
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
                Debug.LogError("[PengelolaPermainan] Daftar KonfigurasiTingkat kosong! Pastikan aset KonfigurasiTingkat sudah dipasang di Inspector.");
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
        // ALUR DATA: MENGAMBIL DATA pola & ukuran dari aset KonfigurasiTingkat -> memunculkan prefab Balok via Instantiate()
        //            -> MENGIRIM DATA jenis, skor, ukuran, dan referensi PengelolaPermainan ke tiap Balok lewat Balok.Inisialisasi().
        // FUNGSI MATH:
        //   - Mathf.Max(1, konfigurasi.jumlahKolom) mencegah jumlah kolom bernilai 0/negatif.
        //   - posisiAwalX = -lebarTotal * 0.5f + lebarBalok * 0.5f menghitung titik kiri awal agar seluruh baris balok simetris tepat di tengah X = 0.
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
        // ALUR DATA: MENGAMBIL posisi awal bola dari PengendaliPemukul.AmbilPosisiAwalBola() dan data kecepatan dari KonfigurasiTingkat
        //            -> MENGIRIM DATA kecepatan & referensi pemukul ke PengendaliBola (AturKecepatan & TempelKePemukul).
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
        // ALUR DATA: MENERIMA DATA laporan dari Balok.Hancurkan() (referensi balok, jenis, nilaiSkor, posisi)
        //            -> mengirim tambahan skor ke TambahSkor() -> memanggil PengelolaSuara -> memunculkan ItemPenguat bila balok khusus.
        // FUNGSI MATH: Mathf.Max(0, sisaBalok - 1) memastikan penghitung sisaBalok tidak pernah turun di bawah 0.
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
        // ALUR DATA: Menambah SkorSaatIni -> MENGIRIM DATA skor terbaru ke PengelolaAntarmuka.TanganiSkorBerubah() melalui event SaatSkorBerubah?.Invoke().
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
        // ALUR DATA: Dipanggil saat ItemPenguat tertangkap pemukul -> MENGAMBIL arah & posisi dari bolaSumber (PengendaliBola)
        //            -> membuat 2 bola baru (total 3 bola aktif) dan MENGIRIM arah luncur ke PengendaliBola.LuncurkanLangsung().
        // FUNGSI MATH:
        //   - Mathf.Max(0, 3 - daftarBolaAktif.Count): menghitung kekurangan bola agar total tidak pernah melebihi 3.
        //   - sqrMagnitude < 0.01f: cek cepat panjang vektor kuadrat tanpa akar (lebih ringan daripada magnitude).
        //   - PutarVektor(arahDasar, ±25°).normalized: memutar arah bola lalu menormalisasi panjang vektor menjadi 1.
        //   - Mathf.Abs(arah.y) < 0.3f: mencegah arah bola baru terlalu datar secara horizontal.
        //   - Mathf.Clamp(posisiMuncul.x, ...): memastikan bola baru tidak muncul di luar dinding BatasArena.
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
        // ALUR DATA: Mengaktifkan PengendaliPelindungBawah.AturAktif(true) -> setiap detik MENGIRIM sisa waktu ke PengelolaAntarmuka.TanganiStatusPelindungBerubah()
        //            melalui event SaatStatusPelindungBerubah -> mematikan pelindung otomatis saat sisaWaktu habis.
        // FUNGSI MATH & WAKTU:
        //   - Mathf.CeilToInt(sisaWaktu): membulatkan sisa detik ke atas (misal 7.2 detik -> tampil "8 dtk") agar angka HUD rapi.
        //   - Time.deltaTime: durasi 1 frame (detik) agar hitungan 8 detik akurat di semua kecepatan FPS.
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
        // ALUR DATA: MENERIMA laporan bola jatuh dari ZonaJatuh.OnTriggerEnter2D() -> jika seluruh bola aktif habis (Count == 0),
        //            mengurangi NyawaSaatIni lalu MENGIRIM DATA nyawa baru ke PengelolaAntarmuka lewat event SaatNyawaBerubah.
        // FUNGSI MATH: Mathf.Max(0, NyawaSaatIni - 1) memastikan nyawa tidak pernah bernilai minus.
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
        // ALUR DATA: Menerima vektor arah bola utama & sudut derajat (±25°) dari AktifkanBolaKembarTiga() -> mengembalikan vektor arah baru.
        // FUNGSI MATH:
        //   - Mathf.Deg2Rad: mengubah sudut derajat menjadi radian (karena Mathf.Cos/Sin wajib menerima radian).
        //   - Rumus rotasi matriks 2D: x' = x*cos(θ) - y*sin(θ), y' = x*sin(θ) + y*cos(θ).
        private static Vector2 PutarVektor(Vector2 vektor, float derajat)
        {
            float radian = derajat * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radian);
            float sin = Mathf.Sin(radian);
            return new Vector2(vektor.x * cos - vektor.y * sin, vektor.x * sin + vektor.y * cos);
        }
    }
}
