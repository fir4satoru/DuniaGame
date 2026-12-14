using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Mengendalikan gerakan pemukul ke kiri dan kanan menggunakan papan ketik (A/D, Panah Kiri/Kanan)
    /// serta opsional gerakan mendatar tetikus saat permainan aktif dan tidak dijeda, tanpa bentrok masukan.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PengendaliPemukul : MonoBehaviour
    {
        [Header("Pengaturan Gerak Pemukul")]
        [SerializeField] private float kecepatanGerak = 13.5f;
        [SerializeField] private bool aktifkanKontrolTetikus = true;
        [SerializeField] private float ambangGerakTetikus = 2.0f;
        [SerializeField] private Vector3 posisiAwal = new Vector3(0f, -3.85f, 0f);

        [Header("Referensi")]
        [SerializeField] private BatasArena batasArena;

        private BoxCollider2D kotakTabrakan;
        private Camera kameraUtama;
        private bool sedangPakaiTetikus;
        private float posisiTetikusTerakhirX;

        public float SetengahLebar => kotakTabrakan != null ? kotakTabrakan.bounds.extents.x : 1.15f;
        public float SetengahTinggi => kotakTabrakan != null ? kotakTabrakan.bounds.extents.y : 0.19f;

        private void Awake()
        {
            kotakTabrakan = GetComponent<BoxCollider2D>();
            kameraUtama = Camera.main;

            if (batasArena == null)
            {
                batasArena = FindFirstObjectByType<BatasArena>();
            }
        }

        private void Start()
        {
            posisiTetikusTerakhirX = Input.mousePosition.x;
        }

        // Membaca input papan ketik/tetikus setiap frame lalu membatasi posisi pemukul di dalam arena
        private void Update()
        {
            // Hanya bergerak saat permainan aktif dan tidak dijeda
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
                // Utamakan papan ketik agar tidak bentrok dengan posisi tetikus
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

            // Batasi posisi X agar tetap berada di dalam dinding kiri dan kanan arena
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

        /// <summary>
        /// Mengembalikan pemukul ke posisi tengah awal.
        /// </summary>
        public void AturUlangPosisi()
        {
            sedangPakaiTetikus = false;
            posisiTetikusTerakhirX = Input.mousePosition.x;
            transform.position = posisiAwal;
        }

        /// <summary>
        /// Menghitung posisi awal bola tepat di atas permukaan pemukul.
        /// </summary>
        public Vector3 AmbilPosisiAwalBola(float jariJariBola)
        {
            float y = transform.position.y + SetengahTinggi + jariJariBola + 0.06f;
            return new Vector3(transform.position.x, y, 0f);
        }
    }
}
