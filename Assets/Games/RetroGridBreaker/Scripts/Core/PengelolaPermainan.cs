using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using RetroGridBreaker.Permainan;

namespace RetroGridBreaker.Inti
{
    /// <summary>
    /// Pengendali utama alur permainan "Retro Grid Breaker".
    /// Mengatur tingkat, skor, nyawa, bola kembar tiga, penguat terpusat, jeda, dan perpindahan adegan.
    /// </summary>
    public class PengelolaPermainan : MonoBehaviour
    {
        public const string NamaAdeganUtama = "PermainanUtama";
        private const int BatasTotalBolaKembarTiga = 3;

        /// <summary>
        /// Indeks tingkat awal yang dipilih dari Menu Utama (0 = Tingkat 1, 1 = Tingkat 2, 2 = Tingkat 3).
        /// </summary>
        public static int IndeksTingkatAwal { get; set; } = 0;

        public static PengelolaPermainan Instansi { get; private set; }

        [Header("Konfigurasi Tingkat (Minimal 3 Tingkat)")]
        [SerializeField] private KonfigurasiTingkat[] daftarTingkat;

        [Header("Aturan Permainan")]
        [SerializeField] private int nyawaAwal = 3;
        [SerializeField] private float durasiPelindungBawah = 8f;

        [Header("Referensi Cetakan (Prefab)")]
        [SerializeField] private PengendaliBola cetakanBola;
        [SerializeField] private Balok cetakanBalok;
        [SerializeField] private ItemPenguat cetakanItemPenguat;

        [Header("Referensi Objek di Adegan Permainan")]
        [SerializeField] private PengendaliPemukul pemukul;
        [SerializeField] private PengendaliPelindungBawah pelindungBawah;
        [SerializeField] private BatasArena batasArena;
        [SerializeField] private Transform wadahBalok;
        [SerializeField] private Transform wadahObjekDinamis;

        // Kejadian untuk memperbarui antarmuka saat nilai berubah (tanpa alokasi teks di Update)
        public event Action<int> SaatSkorBerubah;
        public event Action<int> SaatNyawaBerubah;
        public event Action<int, int, string> SaatTingkatBerubah;
        public event Action<StatusPermainan> SaatStatusBerubah;
        public event Action<int, int, bool> SaatTingkatSelesai;
        public event Action<int> SaatPermainanBerakhir;
        public event Action<bool, int> SaatStatusPelindungBerubah;

        public StatusPermainan StatusSaatIni { get; private set; } = StatusPermainan.MenuUtama;
        public int SkorSaatIni { get; private set; }
        public int NyawaSaatIni { get; private set; }
        public int IndeksTingkatSaatIni { get; private set; }
        public int TotalTingkat => daftarTingkat != null ? daftarTingkat.Length : 0;

        public KonfigurasiTingkat KonfigurasiTingkatAktif =>
            (daftarTingkat != null && IndeksTingkatSaatIni >= 0 && IndeksTingkatSaatIni < daftarTingkat.Length)
                ? daftarTingkat[IndeksTingkatSaatIni]
                : null;

        private readonly List<PengendaliBola> daftarBolaAktif = new List<PengendaliBola>();
        private readonly List<ItemPenguat> daftarPenguatAktif = new List<ItemPenguat>();
        private readonly List<Balok> daftarBalokAktif = new List<Balok>();

        private Coroutine prosesPelindungBawah;
        private int sisaBalok;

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

        private void Start()
        {
            Time.timeScale = 1f;
            KembaliKeMenuUtama(putarSuaraKlik: false);
        }

        private void Update()
        {
            // Tombol Escape atau P untuk jeda dan melanjutkan selama bermain atau dijeda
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

        // Mencari referensi komponen di adegan secara otomatis bila belum diisi di Inspector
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

        /// <summary>
        /// Memulai permainan langsung dari Menu Utama pada tingkat yang dipilih (0 = Tingkat 1, 1 = Tingkat 2, 2 = Tingkat 3).
        /// </summary>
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

        /// <summary>
        /// Memulai permainan baru dari tingkat yang dipilih (bawaan Tingkat 1) dengan skor 0 dan nyawa penuh.
        /// </summary>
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

        /// <summary>
        /// Mengulang permainan dari awal (Tingkat 1, skor kembali 0, nyawa penuh).
        /// </summary>
        public void UlangiPermainan()
        {
            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarKlikTombol();
                PengelolaSuara.Instansi.PutarMusikPermainan();
            }

            MulaiPermainanBaru();
        }

        /// <summary>
        /// Berpindah ke tingkat berikutnya sambil mempertahankan skor yang sudah terkumpul.
        /// </summary>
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

        /// <summary>
        /// Menjeda permainan dan menghentikan simulasi waktu secara aman.
        /// </summary>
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

        /// <summary>
        /// Melanjutkan permainan dari kondisi jeda.
        /// </summary>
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

        /// <summary>
        /// Membersihkan seluruh keadaan permainan dan kembali menampilkan Menu Utama dalam adegan yang sama.
        /// </summary>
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

        // Menyiapkan arena untuk tingkat tertentu: bersihkan sisa ronde, bangun balok, lalu pasang bola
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

        // Menyusun grid balok berdasarkan huruf pola pada aset KonfigurasiTingkat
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

        // Membuat 1 bola utama yang menempel di atas pemukul dan siap diluncurkan pemain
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

        /// <summary>
        /// Dipanggil oleh Balok tepat satu kali saat hancur.
        /// </summary>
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

            // Periksa apakah seluruh balok pada tingkat ini telah habis
            if (sisaBalok <= 0)
            {
                TanganiTingkatSelesai();
            }
        }

        // Menambah skor pemain dan mengirim event agar teks HUD ikut diperbarui
        private void TambahSkor(int tambahan)
        {
            if (tambahan <= 0)
            {
                return;
            }

            SkorSaatIni += tambahan;
            SaatSkorBerubah?.Invoke(SkorSaatIni);
        }

        // Menjatuhkan kapsul item penguat dari posisi balok khusus yang baru hancur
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

        /// <summary>
        /// Dipanggil ketika pemain menangkap item penguat menggunakan pemukul.
        /// </summary>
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

        /// <summary>
        /// Dipanggil ketika item penguat melewati batas bawah tanpa tertangkap pemukul.
        /// Tidak mengurangi nyawa pemain.
        /// </summary>
        public void TanganiPenguatTerlewat(ItemPenguat item)
        {
            daftarPenguatAktif.Remove(item);
        }

        /// <summary>
        /// Penguat "Bola Kembar Tiga": menghasilkan TOTAL 3 bola aktif (bukan 3 bola tambahan).
        /// </summary>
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
                // Sudah terdapat 3 bola aktif; berikan tambahan skor kecil tanpa melebihi 3 bola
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

                // Pastikan arah menyebar aman (tidak terlalu mendatar)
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

        /// <summary>
        /// Penguat "Pelindung Bawah": mengaktifkan penghalang bawah secara terpusat.
        /// Menghentikan proses lama sebelum memulai baru agar tidak ada efek ganda.
        /// </summary>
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

        // Menjalankan hitung mundur durasi Pelindung Bawah lalu mematikannya otomatis saat habis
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

        /// <summary>
        /// Dipanggil oleh ZonaJatuh ketika sebuah bola melewati batas bawah.
        /// Nyawa HANYA berkurang 1 kali ketika SELURUH bola aktif sudah habis.
        /// </summary>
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

            // Jika masih ada bola lain yang aktif (mode Bola Kembar Tiga), nyawa tidak berkurang
            if (daftarBolaAktif.Count > 0)
            {
                return;
            }

            // Seluruh bola aktif telah jatuh -> kurangi nyawa 1 kali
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

        // Dipanggil saat seluruh balok di tingkat aktif habis; tentukan lanjut tingkat atau tamat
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

        // Dipanggil saat nyawa mencapai 0 untuk menampilkan layar Permainan Berakhir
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

        /// <summary>
        /// Membersihkan seluruh objek sementara (bola, item penguat, proses durasi, pelindung bawah).
        /// Mencegah sisa keadaan aktif saat ulangi permainan, pindah tingkat, kalah, atau kembali ke Menu Utama.
        /// </summary>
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

        // Menghapus semua balok di arena sebelum memuat tingkat baru atau kembali ke menu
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

        private void HentikanSemuaProsesTerpusat()
        {
            if (prosesPelindungBawah != null)
            {
                StopCoroutine(prosesPelindungBawah);
                prosesPelindungBawah = null;
            }
        }

        private void AturStatus(StatusPermainan statusBaru)
        {
            StatusSaatIni = statusBaru;
            SaatStatusBerubah?.Invoke(statusBaru);
        }

        // Memutar arah vektor 2D sebesar sudut tertentu (dipakai untuk sebaran Bola Kembar Tiga)
        private static Vector2 PutarVektor(Vector2 vektor, float derajat)
        {
            float radian = derajat * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radian);
            float sin = Mathf.Sin(radian);
            return new Vector2(vektor.x * cos - vektor.y * sin, vektor.x * sin + vektor.y * cos);
        }
    }
}
