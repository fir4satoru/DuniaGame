using UnityEngine;
using UnityEngine.EventSystems;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: PENGENDALI_BOLA_CORE]
    // Pengendali Fisika & Peluncuran Bola (Ball Controller):
    // Mengatur penempelan bola di pemukul, peluncuran (Spasi / Klik Kiri), kestabilan kecepatan (Mathf.Clamp),
    // anti-tunneling (CollisionDetectionMode2D.Continuous), pantulan terarah di pemukul, dan anti pantulan datar/tegak murni.
    // Dirujuk oleh PengelolaPermainan, Balok, dan ZonaJatuh.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class PengendaliBola : MonoBehaviour
    {
        [Header("Pengaturan Kecepatan & Stabilitas Fisika")]
        // [KEYWORD: PARAMETER_FISIKA_BOLA]
        // Kecepatan dasar, batas minimum, dan batas maksimum bola (diatur ulang per tingkat lewat AturKecepatan).
        [SerializeField] private float kecepatanSasaran = 8.5f;
        [SerializeField] private float kecepatanMinimum = 7.0f;
        [SerializeField] private float kecepatanMaksimum = 13.0f;
        // Penambahan kecepatan kecil setiap kali bola memantul di pemukul agar permainan makin seru.
        [SerializeField] private float tambahanKecepatanPantulPemukul = 0.15f;
        // Sudut pantul maksimum dari garis tegak saat bola mengenai tepi paling kiri/kanan pemukul (62 derajat).
        [SerializeField] private float sudutMaksPantulPemukul = 62f;
        // Rasio komponen Y & X minimal agar bola tidak pernah terjebak pantulan mendatar atau tegak lurus selamanya.
        [SerializeField] private float rasioTegakMinimum = 0.24f;
        [SerializeField] private float rasioMendatarMinimum = 0.14f;

        // Komponen Rigidbody2D untuk mengendalikan kecepatan (velocity) dan deteksi tabrakan Continuous.
        private Rigidbody2D tubuhFisika;
        // Komponen CircleCollider2D untuk mengambil jari-jari bola saat ditempelkan ke pemukul.
        private CircleCollider2D lingkaranTabrakan;
        // Referensi pemukul saat bola masih menempel sebelum diluncurkan.
        private PengendaliPemukul pemukulTerpasang;
        // Nilai kecepatan bola yang sedang berlaku saat ini.
        private float kecepatanSaatIni;

        // Penanda apakah bola sudah diluncurkan (dirujuk PengelolaPermainan saat Bola Kembar Tiga).
        public bool SudahDiluncurkan { get; private set; }
        // Arah gerak bola ternormalisasi saat ini (dirujuk PengelolaPermainan untuk membuat sudut sebar Bola Kembar Tiga).
        public Vector2 ArahSaatIni => tubuhFisika != null && tubuhFisika.velocity.sqrMagnitude > 0.001f ? tubuhFisika.velocity.normalized : Vector2.up;

        // [KEYWORD: BOLA_AWAKE_ANTI_TUNNELING]
        // Mengatur Rigidbody2D tanpa gravitasi/gesekan udara, CollisionDetectionMode2D.Continuous (anti tembus),
        // dan RigidbodyInterpolation2D.Interpolate agar gerakan bola halus di segala frame rate.
        private void Awake()
        {
            tubuhFisika = GetComponent<Rigidbody2D>();
            lingkaranTabrakan = GetComponent<CircleCollider2D>();

            tubuhFisika.gravityScale = 0f;
            tubuhFisika.drag = 0f;
            tubuhFisika.angularDrag = 0f;
            tubuhFisika.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            tubuhFisika.interpolation = RigidbodyInterpolation2D.Interpolate;
            tubuhFisika.freezeRotation = true;

            kecepatanSaatIni = Mathf.Clamp(kecepatanSasaran, kecepatanMinimum, kecepatanMaksimum);
        }

        // [KEYWORD: PELUNCURAN_BOLA_UPDATE]
        // ALUR DATA:
        //   - MENGAMBIL posisi tempel dari PengendaliPemukul.AmbilPosisiAwalBola() selama belum diluncurkan.
        //   - MENGAMBIL input Spasi / Klik Kiri (sambil cek EventSystem) -> mengirim arah luncur ke fungsi Luncurkan().
        // FUNGSI MATH:
        //   - Random.Range(-18f, 18f) * Mathf.Deg2Rad: menghasilkan sudut acak sedikit miring dalam radian agar tidak lurus tegak.
        //   - new Vector2(Mathf.Sin(sudut), Mathf.Cos(sudut)).normalized: mengubah sudut menjadi vektor arah (x, y) berpanjang 1.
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

            if (pemukulTerpasang != null)
            {
                float jariJari = lingkaranTabrakan != null ? lingkaranTabrakan.bounds.extents.y : 0.18f;
                transform.position = pemukulTerpasang.AmbilPosisiAwalBola(jariJari);
            }

            bool tekanSpasi = Input.GetKeyDown(KeyCode.Space);
            bool tekanKlikKiri = Input.GetMouseButtonDown(0) && !ApakahKursorDiAtasAntarmuka();

            if (tekanSpasi || tekanKlikKiri)
            {
                float sudutAcak = Random.Range(-18f, 18f) * Mathf.Deg2Rad;
                Vector2 arahLuncur = new Vector2(Mathf.Sin(sudutAcak), Mathf.Cos(sudutAcak)).normalized;
                Luncurkan(arahLuncur);
            }
        }

        // [KEYWORD: STABILISASI_KECEPATAN_FIXEDUPDATE]
        // ALUR DATA: Membaca tubuhFisika.velocity -> mengoreksi arah lewat JagaArahAman() -> menulis balik ke Rigidbody2D.velocity.
        // FUNGSI MATH:
        //   - sqrMagnitude < 0.001f: cek cepat apakah bola hampir berhenti (menghindari operasi akar).
        //   - Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum): mengunci laju bola agar stabil & anti-tunneling.
        private void FixedUpdate()
        {
            if (!SudahDiluncurkan || tubuhFisika == null)
            {
                return;
            }

            Vector2 kecepatan = tubuhFisika.velocity;
            if (kecepatan.sqrMagnitude < 0.001f)
            {
                kecepatan = Vector2.up * kecepatanSaatIni;
            }

            Vector2 arahAman = JagaArahAman(kecepatan.normalized);
            float kecepatanTerbatas = Mathf.Clamp(kecepatanSaatIni, kecepatanMinimum, kecepatanMaksimum);
            tubuhFisika.velocity = arahAman * kecepatanTerbatas;
        }

        // [KEYWORD: LOGIKA_PANTULAN_COLLISION]
        // ALUR DATA:
        //   - MENERIMA data tabrakan (Collision2D) dari fisika Unity -> memeriksa apakah mengenai PengendaliPemukul, PengendaliPelindungBawah, atau Dinding.
        //   - MENGIRIM pemicu bunyi ke PengelolaSuara.Instansi (PutarPantulPemukul / PutarPantulPelindung / PutarPantulDinding).
        // FUNGSI MATH:
        //   - faktorSentuh = Mathf.Clamp(selisihX / Mathf.Max(0.1f, SetengahLebar), -1f, 1f): mengubah jarak titik sentuh menjadi rasio -1 (tepi kiri) s.d. +1 (tepi kanan).
        //   - Mathf.Sin(sudutPantulRad) & Mathf.Cos(sudutPantulRad): mengubah sudut pantul (±62°) menjadi vektor arah pantul 2D.
        //   - Mathf.Clamp(kecepatanSaatIni + tambahan, min, maks): menaikkan kecepatan bertahap tanpa melewati batas maksimum.
        private void OnCollisionEnter2D(Collision2D tabrakan)
        {
            if (!SudahDiluncurkan || tubuhFisika == null)
            {
                return;
            }

            PengendaliPemukul pemukul = tabrakan.gameObject.GetComponent<PengendaliPemukul>();
            if (pemukul != null)
            {
                float selisihX = transform.position.x - pemukul.transform.position.x;
                float faktorSentuh = Mathf.Clamp(selisihX / Mathf.Max(0.1f, pemukul.SetengahLebar), -1f, 1f);
                float sudutPantulRad = faktorSentuh * sudutMaksPantulPemukul * Mathf.Deg2Rad;

                // Variasi mikro bila tepat di tengah pemukul agar tidak memantul tegak lurus terus-menerus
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

        // [KEYWORD: KONFIGURASI_KECEPATAN_BOLA]
        // Dipanggil PengelolaPermainan saat memuat tingkat agar kecepatan bola sesuai KonfigurasiTingkat aktif.
        public void AturKecepatan(float dasar, float minimum, float maksimum)
        {
            kecepatanMinimum = Mathf.Max(3f, minimum);
            kecepatanMaksimum = Mathf.Max(kecepatanMinimum + 1f, maksimum);
            kecepatanSasaran = Mathf.Clamp(dasar, kecepatanMinimum, kecepatanMaksimum);
            kecepatanSaatIni = kecepatanSasaran;
        }

        // [KEYWORD: TEMPEL_BOLA_KE_PEMUKUL]
        // Mengubah Rigidbody2D menjadi isKinematic = true (diam mengikuti pemukul) sampai pemain menekan Spasi/Klik Kiri.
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

        // [KEYWORD: LUNCURKAN_BOLA]
        // Melepaskan bola dari pemukul (isKinematic = false), menerapkan arah aman * kecepatan, dan memutar SFX pantul.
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

        // [KEYWORD: LUNCURKAN_BOLA_TAMBAHAN]
        // Digunakan oleh Bola Kembar Tiga agar bola ekstra langsung melesat tanpa memicu suara pantul pemukul berulang.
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

        // [KEYWORD: ANTI_PANTULAN_DATAR_TEGAK]
        // ALUR DATA: Menerima vektor arah mentah dari FixedUpdate/OnCollisionEnter2D/Luncurkan -> mengembalikan vektor arah aman berpanjang 1.
        // FUNGSI MATH:
        //   - Mathf.Abs(arah.y) < rasioTegakMinimum: mendeteksi arah terlalu mendatar (kiri-kanan saja), lalu mendorong Y dengan Random.Range.
        //   - Mathf.Abs(arah.x) < rasioMendatarMinimum: mendeteksi arah terlalu tegak (atas-bawah saja), lalu mendorong X dengan Random.Range.
        //   - dir.normalized: menyamakan panjang vektor menjadi 1 agar besar kecepatan murni dikendalikan oleh kecepatanSaatIni.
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

        // [KEYWORD: CEK_KLIK_DI_ATAS_UI]
        // Menggunakan EventSystem.current.IsPointerOverGameObject() agar klik tombol JEDA tidak ikut meluncurkan bola.
        private static bool ApakahKursorDiAtasAntarmuka()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
