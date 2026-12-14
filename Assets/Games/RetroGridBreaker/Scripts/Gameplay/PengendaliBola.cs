using UnityEngine;
using UnityEngine.EventSystems;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Mengendalikan fisika bola, peluncuran dari pemukul, pembatasan kecepatan agar tidak tembus dinding,
    /// serta pencegahan pantulan mendatar atau tegak murni.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class PengendaliBola : MonoBehaviour
    {
        [Header("Pengaturan Kecepatan & Stabilitas Fisika")]
        [SerializeField] private float kecepatanSasaran = 8.5f;
        [SerializeField] private float kecepatanMinimum = 7.0f;
        [SerializeField] private float kecepatanMaksimum = 13.0f;
        [SerializeField] private float tambahanKecepatanPantulPemukul = 0.15f;
        [SerializeField] private float sudutMaksPantulPemukul = 62f;
        [SerializeField] private float rasioTegakMinimum = 0.24f;
        [SerializeField] private float rasioMendatarMinimum = 0.14f;

        private Rigidbody2D tubuhFisika;
        private CircleCollider2D lingkaranTabrakan;
        private PengendaliPemukul pemukulTerpasang;
        private float kecepatanSaatIni;

        public bool SudahDiluncurkan { get; private set; }
        public Vector2 ArahSaatIni => tubuhFisika != null && tubuhFisika.velocity.sqrMagnitude > 0.001f ? tubuhFisika.velocity.normalized : Vector2.up;

        private void Awake()
        {
            tubuhFisika = GetComponent<Rigidbody2D>();
            lingkaranTabrakan = GetComponent<CircleCollider2D>();

            // Pastikan fisika bola stabil, tanpa gravitasi/gesekan udara, dan anti tembus
            tubuhFisika.gravityScale = 0f;
            tubuhFisika.drag = 0f;
            tubuhFisika.angularDrag = 0f;
            tubuhFisika.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            tubuhFisika.interpolation = RigidbodyInterpolation2D.Interpolate;
            tubuhFisika.freezeRotation = true;

            kecepatanSaatIni = Mathf.Clamp(kecepatanSasaran, kecepatanMinimum, kecepatanMaksimum);
        }

        private void Update()
        {
            if (SudahDiluncurkan)
            {
                return;
            }

            if (PengelolaPermainan.Instansi != null && PengelolaPermainan.Instansi.StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            // Bola menempel di atas pemukul sebelum diluncurkan
            if (pemukulTerpasang != null)
            {
                float jariJari = lingkaranTabrakan != null ? lingkaranTabrakan.bounds.extents.y : 0.18f;
                transform.position = pemukulTerpasang.AmbilPosisiAwalBola(jariJari);
            }

            // Luncurkan bola dengan Spasi atau Klik Kiri (abaikan klik pada tombol antarmuka)
            bool tekanSpasi = Input.GetKeyDown(KeyCode.Space);
            bool tekanKlikKiri = Input.GetMouseButtonDown(0) && !ApakahKursorDiAtasAntarmuka();

            if (tekanSpasi || tekanKlikKiri)
            {
                float sudutAcak = Random.Range(-18f, 18f) * Mathf.Deg2Rad;
                Vector2 arahLuncur = new Vector2(Mathf.Sin(sudutAcak), Mathf.Cos(sudutAcak)).normalized;
                Luncurkan(arahLuncur);
            }
        }

        private void FixedUpdate()
        {
            if (!SudahDiluncurkan || tubuhFisika == null)
            {
                return;
            }

            // Jaga kecepatan bola tetap berada pada batas minimum dan maksimum yang aman
            Vector2 kecepatan = tubuhFisika.velocity;
            if (kecepatan.sqrMagnitude < 0.001f)
            {
                kecepatan = Vector2.up * kecepatanSaatIni;
            }

            Vector2 arahAman = JagaArahAman(kecepatan.normalized);
            float kecepatanTerbatas = Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);
            tubuhFisika.velocity = arahAman * kecepatanTerbatas;
        }

        // Menangani arah pantulan bola saat mengenai pemukul, pelindung bawah, dinding, atau balok
        private void OnCollisionEnter2D(Collision2D tabrakan)
        {
            if (!SudahDiluncurkan || tubuhFisika == null)
            {
                return;
            }

            // Pantulan khusus pada Pemukul berdasarkan titik sentuh terhadap pusat pemukul
            PengendaliPemukul pemukul = tabrakan.gameObject.GetComponent<PengendaliPemukul>();
            if (pemukul != null)
            {
                float selisihX = transform.position.x - pemukul.transform.position.x;
                float faktorSentuh = Mathf.Clamp(selisihX / Mathf.Max(0.1f, pemukul.SetengahLebar), -1f, 1f);
                float sudutPantulRad = faktorSentuh * sudutMaksPantulPemukul * Mathf.Deg2Rad;

                // Variasi mikro bila menyentuh tepat di tengah agar tidak memantul tegak lurus terus-menerus
                if (Mathf.Abs(faktorSentuh) < 0.05f)
                {
                    sudutPantulRad += Random.Range(-6f, 6f) * Mathf.Deg2Rad;
                }

                Vector2 arahBaru = new Vector2(Mathf.Sin(sudutPantulRad), Mathf.Cos(sudutPantulRad)).normalized;
                kecepatanSaatIni = Mathf.Clamp(kecepatanSaatIni + tambahanKecepatanPantulPemukul, kecepatanMinimum, kecepatanMaksimum);
                tubuhFisika.velocity = JagaArahAman(arahBaru) * kecepatanSaatIni;

                if (PengelolaSuara.Instansi != null)
                {
                    PengelolaSuara.Instansi.PutarPantulPemukul();
                }
                return;
            }

            // Pantulan pada Pelindung Bawah
            PengendaliPelindungBawah pelindung = tabrakan.gameObject.GetComponent<PengendaliPelindungBawah>();
            if (pelindung != null)
            {
                Vector2 arah = tubuhFisika.velocity.normalized;
                if (arah.y < rasioTegakMinimum)
                {
                    arah.y = Mathf.Max(rasioTegakMinimum, Mathf.Abs(arah.y));
                    arah.Normalize();
                }
                tubuhFisika.velocity = JagaArahAman(arah) * Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);

                if (PengelolaSuara.Instansi != null)
                {
                    PengelolaSuara.Instansi.PutarPantulPelindung();
                }
                return;
            }

            // Pantulan pada dinding atau balok: cegah sudut terlalu mendatar atau terlalu tegak
            Vector2 arahAman = JagaArahAman(tubuhFisika.velocity.normalized);
            tubuhFisika.velocity = arahAman * Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);

            if (tabrakan.gameObject.GetComponent<Balok>() == null)
            {
                if (PengelolaSuara.Instansi != null)
                {
                    PengelolaSuara.Instansi.PutarPantulDinding();
                }
            }
        }

        /// <summary>
        /// Mengatur kecepatan bola sesuai konfigurasi tingkat aktif.
        /// </summary>
        public void AturKecepatan(float dasar, float minimum, float maksimum)
        {
            kecepatanMinimum = Mathf.Max(3f, minimum);
            kecepatanMaksimum = Mathf.Max(kecepatanMinimum + 1f, maksimum);
            kecepatanSasaran = Mathf.Clamp(dasar, kecepatanMinimum, kecepatanMaksimum);
            kecepatanSaatIni = kecepatanSasaran;
        }

        /// <summary>
        /// Menempelkan bola di atas pemukul dalam keadaan siap diluncurkan.
        /// </summary>
        public void TempelKePemukul(PengendaliPemukul pemukul)
        {
            pemukulTerpasang = pemukul;
            SudahDiluncurkan = false;

            if (tubuhFisika != null)
            {
                tubuhFisika.velocity = Vector2.zero;
                tubuhFisika.isKinematic = true;
            }

            if (pemukulTerpasang != null)
            {
                float jariJari = lingkaranTabrakan != null ? lingkaranTabrakan.bounds.extents.y : 0.18f;
                transform.position = pemukulTerpasang.AmbilPosisiAwalBola(jariJari);
            }
        }

        /// <summary>
        /// Meluncurkan bola dari pemukul ke arah tertentu.
        /// </summary>
        public void Luncurkan(Vector2 arah)
        {
            pemukulTerpasang = null;
            SudahDiluncurkan = true;

            if (tubuhFisika != null)
            {
                tubuhFisika.isKinematic = false;
                Vector2 arahAman = JagaArahAman(arah.normalized);
                tubuhFisika.velocity = arahAman * Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);
            }

            if (PengelolaSuara.Instansi != null)
            {
                PengelolaSuara.Instansi.PutarPantulPemukul();
            }
        }

        /// <summary>
        /// Langsung meluncurkan bola tambahan (digunakan oleh penguat Bola Kembar Tiga).
        /// </summary>
        public void LuncurkanLangsung(Vector2 arah)
        {
            pemukulTerpasang = null;
            SudahDiluncurkan = true;

            if (tubuhFisika != null)
            {
                tubuhFisika.isKinematic = false;
                Vector2 arahAman = JagaArahAman(arah.normalized);
                tubuhFisika.velocity = arahAman * Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);
            }
        }

        /// <summary>
        /// Memastikan arah gerak bola tidak terlalu mendatar atau terlalu tegak murni.
        /// </summary>
        private Vector2 JagaArahAman(Vector2 arah)
        {
            if (arah.sqrMagnitude < 0.001f)
            {
                arah = new Vector2(0.25f, 0.96f).normalized;
            }

            bool diubah = false;

            if (Mathf.Abs(arah.y) < rasioTegakMinimum)
            {
                float tandaY = arah.y >= 0f ? 1f : -1f;
                arah.y = tandaY * (rasioTegakMinimum + Random.Range(0.02f, 0.06f));
                diubah = true;
            }

            if (Mathf.Abs(arah.x) < rasioMendatarMinimum)
            {
                float tandaX = arah.x >= 0f ? 1f : -1f;
                arah.x = tandaX * (rasioMendatarMinimum + Random.Range(0.02f, 0.06f));
                diubah = true;
            }

            return diubah ? arah.normalized : arah;
        }

        // Mengecek apakah kursor sedang berada di atas tombol UI agar klik tombol tidak meluncurkan bola
        private static bool ApakahKursorDiAtasAntarmuka()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
