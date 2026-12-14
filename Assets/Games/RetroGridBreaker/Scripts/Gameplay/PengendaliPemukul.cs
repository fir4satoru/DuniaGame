using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: PENGENDALI_PEMUKUL_CORE]
    // Pengendali Gerakan Pemukul (Paddle Controller):
    // Menggerakkan pemukul secara mendatar lewat papan ketik (A/D, Panah Kiri/Kanan) dan tetikus opsional tanpa konflik input.
    // Dirujuk oleh PengelolaPermainan (reset posisi & spawn bola), PengendaliBola (hitung sudut pantul), dan ItemPenguat (deteksi tangkap).
    [RequireComponent(typeof(BoxCollider2D))]
    public class PengendaliPemukul : MonoBehaviour
    {
        [Header("Pengaturan Gerak Pemukul")]
        // [KEYWORD: PARAMETER_GERAK_PEMUKUL]
        // Kecepatan gerak horizontal pemukul saat dikendalikan dengan papan ketik (satuan world/detik).
        [SerializeField] private float kecepatanGerak = 13.5f;
        // Mengaktifkan atau menonaktifkan kontrol gerakan horizontal menggunakan tetikus.
        [SerializeField] private bool aktifkanKontrolTetikus = true;
        // Jarak piksel minimal pergeseran tetikus sebelum kontrol beralih dari papan ketik ke tetikus (mencegah bentrok input).
        [SerializeField] private float ambangGerakTetikus = 2.0f;
        // Posisi awal pemukul di bagian bawah arena saat ronde dimulai atau setelah kehilangan nyawa.
        [SerializeField] private Vector3 posisiAwal = new Vector3(0f, -3.85f, 0f);

        [Header("Referensi")]
        // [KEYWORD: REFERENSI_BATAS_ARENA]
        // Referensi ke BatasArena untuk mengunci posisi X pemukul agar tetap di dalam dinding kiri dan kanan.
        [SerializeField] private BatasArena batasArena;

        // Komponen BoxCollider2D untuk menghitung setengah lebar dan setengah tinggi pemukul.
        private BoxCollider2D kotakTabrakan;
        // Referensi Camera.main untuk mengonversi posisi layar tetikus ke koordinat dunia (ScreenToWorldPoint).
        private Camera kameraUtama;
        // Penanda apakah pemain saat ini sedang menggerakkan pemukul memakai tetikus.
        private bool sedangPakaiTetikus;
        // Posisi X layar tetikus pada frame sebelumnya untuk mendeteksi apakah tetikus benar-benar digerakkan.
        private float posisiTetikusTerakhirX;

        // [KEYWORD: DIMENSI_PEMUKUL]
        // Properti baca-saja setengah lebar & setengah tinggi dari BoxCollider2D.bounds.extents (dirujuk PengendaliBola).
        public float SetengahLebar => kotakTabrakan != null ? kotakTabrakan.bounds.extents.x : 1.15f;
        public float SetengahTinggi => kotakTabrakan != null ? kotakTabrakan.bounds.extents.y : 0.19f;

        // [KEYWORD: PEMUKUL_AWAKE]
        // Mengambil komponen BoxCollider2D, Camera.main, dan mencari BatasArena otomatis lewat FindFirstObjectByType.
        private void Awake()
        {
            kotakTabrakan = GetComponent<BoxCollider2D>();
            kameraUtama = Camera.main;

            if (batasArena == null)
            {
                batasArena = FindFirstObjectByType<BatasArena>();
            }
        }

        // [KEYWORD: PEMUKUL_START]
        // Mencatat posisi X tetikus awal agar pemukul tidak langsung melompat saat permainan baru dimulai.
        private void Start()
        {
            posisiTetikusTerakhirX = Input.mousePosition.x;
        }

        // [KEYWORD: KONTROL_INPUT_PEMUKUL]
        // ALUR DATA:
        //   - MENGAMBIL status bermain dari PengelolaPermainan.Instansi.StatusSaatIni.
        //   - MENGAMBIL masukan pemain dari papan ketik (Input.GetAxisRaw) atau tetikus (Input.mousePosition -> ScreenToWorldPoint).
        //   - MENGIRIM tujuanX ke BatasArena.BatasiPosisiPemukulX() lalu menerapkannya ke transform.position pemukul.
        // FUNGSI MATH & UNITY:
        //   - Mathf.Abs(x): mengambil nilai positif untuk mengecek apakah tombol ditekan atau mouse digeser melewati ambang.
        //   - Time.deltaTime: menyamakan kecepatan gerak pemukul di semua FPS.
        //   - Mathf.Clamp(Input.mousePosition.x, 0f, Screen.width): menjaga kursor tetap di dalam lebar layar sebelum dikonversi.
        //   - kameraUtama.ScreenToWorldPoint(): mengubah posisi piksel layar menjadi koordinat dunia 2D Unity.
        private void Update()
        {
            if (PengelolaPermainan.Instansi != null && PengelolaPermainan.Instansi.StatusSaatIni != StatusPermainan.Bermain)
            {
                posisiTetikusTerakhirX = Input.mousePosition.x;
                return;
            }

            if (Time.timeScale <= 0f)
            {
                return;
            }

            float masukanPapanKetik = Input.GetAxisRaw("Horizontal");
            float tujuanX = transform.position.x;

            if (Mathf.Abs(masukanPapanKetik) > 0.01f)
            {
                sedangPakaiTetikus = false;
                tujuanX += masukanPapanKetik * kecepatanGerak * Time.deltaTime;
                posisiTetikusTerakhirX = Input.mousePosition.x;
            }
            else if (aktifkanKontrolTetikus)
            {
                float posisiTetikusSaatIniX = Input.mousePosition.x;
                if (Mathf.Abs(posisiTetikusSaatIniX - posisiTetikusTerakhirX) > ambangGerakTetikus)
                {
                    sedangPakaiTetikus = true;
                    posisiTetikusTerakhirX = posisiTetikusSaatIniX;
                }

                if (sedangPakaiTetikus)
                {
                    if (kameraUtama == null)
                    {
                        kameraUtama = Camera.main;
                    }

                    if (kameraUtama != null)
                    {
                        Vector3 posisiLayar = new Vector3(
                            Mathf.Clamp(Input.mousePosition.x, 0f, Screen.width),
                            Input.mousePosition.y,
                            Mathf.Abs(kameraUtama.transform.position.z)
                        );
                        Vector3 posisiDunia = kameraUtama.ScreenToWorldPoint(posisiLayar);
                        tujuanX = posisiDunia.x;
                    }
                }
            }

            if (batasArena != null)
            {
                tujuanX = batasArena.BatasiPosisiPemukulX(tujuanX, SetengahLebar);
            }
            else
            {
                tujuanX = Mathf.Clamp(tujuanX, -7.0f, 7.0f);
            }

            transform.position = new Vector3(tujuanX, posisiAwal.y, 0f);
        }

        // [KEYWORD: RESET_POSISI_PEMUKUL]
        // Mengembalikan pemukul ke titik tengah bawah saat mulai tingkat baru atau setelah kehilangan nyawa.
        public void AturUlangPosisi()
        {
            sedangPakaiTetikus = false;
            posisiTetikusTerakhirX = Input.mousePosition.x;
            transform.position = posisiAwal;
        }

        // [KEYWORD: POSISI_AWAL_BOLA]
        // Menghitung koordinat tepat di atas pemukul (posisi Y + SetengahTinggi + jariJariBola + celah 0.06) untuk menempelkan bola.
        public Vector3 AmbilPosisiAwalBola(float jariJariBola)
        {
            float y = transform.position.y + SetengahTinggi + jariJariBola + 0.06f;
            return new Vector3(transform.position.x, y, 0f);
        }
    }
}
