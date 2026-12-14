using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: BALOK_GRID_CORE]
    // Entitas Kotak Balok (Brick):
    // Menentukan tampilan visual sesuai JenisBalok (Biasa, Bola Kembar Tiga, Pelindung Bawah, Bonus),
    // menyesuaikan skala ke ukuran sel grid, dan menjamin skor/power-up hanya dipicu tepat 1 kali (anti double-hit).
    // Dirujuk oleh PengelolaPermainan dan PengendaliBola.
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class Balok : MonoBehaviour
    {
        [Header("Referensi Tampilan")]
        // [KEYWORD: VISUAL_BALOK_REFS]
        // Komponen SpriteRenderer, BoxCollider2D, dan 4 sprite Retro 70-an untuk tiap jenis balok.
        [SerializeField] private SpriteRenderer penampilGambar;
        [SerializeField] private BoxCollider2D kotakTabrakan;
        [SerializeField] private Sprite gambarBalokBiasa;
        [SerializeField] private Sprite gambarBalokBolaKembarTiga;
        [SerializeField] private Sprite gambarBalokPelindungBawah;
        [SerializeField] private Sprite gambarBalokBonus;

        // Data internal balok yang diisi lewat Inisialisasi() oleh PengelolaPermainan.
        private JenisBalok jenisBalok = JenisBalok.Biasa;
        private int nilaiSkor = 100;
        private PengelolaPermainan pengelolaPermainan;
        // Penanda pengaman anti double-hit agar dua bola yang menyentuh di frame yang sama tidak memberi skor ganda.
        private bool sudahHancur;

        // [KEYWORD: BALOK_AWAKE]
        // Memastikan referensi SpriteRenderer dan BoxCollider2D terisi saat balok dibuat.
        private void Awake()
        {
            if (penampilGambar == null)
            {
                penampilGambar = GetComponent<SpriteRenderer>();
            }
            if (kotakTabrakan == null)
            {
                kotakTabrakan = GetComponent<BoxCollider2D>();
            }
        }

        // [KEYWORD: INISIALISASI_BALOK]
        // ALUR DATA: MENERIMA DATA jenis, skor, lebar, tinggi, dan referensi PengelolaPermainan dari PengelolaPermainan.BangunSusunanBalok()
        //            -> meneruskannya ke TerapkanTampilan() agar warna & ukuran balok sesuai KonfigurasiTingkat.
        public void Inisialisasi(JenisBalok jenis, int skor, float lebar, float tinggi, PengelolaPermainan pengelola)
        {
            jenisBalok = jenis;
            nilaiSkor = skor;
            pengelolaPermainan = pengelola;
            sudahHancur = false;

            if (kotakTabrakan != null)
            {
                kotakTabrakan.enabled = true;
            }

            TerapkanTampilan(lebar, tinggi);
        }

        // [KEYWORD: TERAPKAN_VISUAL_DAN_SKALA_BALOK]
        // Memasang sprite sesuai JenisBalok (atau warna cadangan PaletRetro) lalu menghitung localScale agar pas dengan ukuran grid.
        private void TerapkanTampilan(float lebar, float tinggi)
        {
            if (penampilGambar == null)
            {
                return;
            }

            Sprite gambarTerpilih = gambarBalokBiasa;
            Color warnaCadangan = PaletRetro.HijauSageBiasa;

            switch (jenisBalok)
            {
                case JenisBalok.Biasa:
                    gambarTerpilih = gambarBalokBiasa;
                    warnaCadangan = PaletRetro.HijauSageBiasa;
                    break;
                case JenisBalok.BolaKembarTiga:
                    gambarTerpilih = gambarBalokBolaKembarTiga;
                    warnaCadangan = PaletRetro.OkerPemukul;
                    break;
                case JenisBalok.PelindungBawah:
                    gambarTerpilih = gambarBalokPelindungBawah;
                    warnaCadangan = PaletRetro.TerracottaAksen;
                    break;
                case JenisBalok.Bonus:
                    gambarTerpilih = gambarBalokBonus;
                    warnaCadangan = PaletRetro.KremBolaTeks;
                    break;
            }

            if (gambarTerpilih != null)
            {
                penampilGambar.sprite = gambarTerpilih;
                penampilGambar.color = Color.white;
            }
            else
            {
                penampilGambar.color = warnaCadangan;
            }

            Vector2 ukuranGambar = penampilGambar.sprite != null
                ? penampilGambar.sprite.bounds.size
                : Vector2.one;

            float skalaX = ukuranGambar.x > 0.001f ? lebar / ukuranGambar.x : lebar;
            float skalaY = ukuranGambar.y > 0.001f ? tinggi / ukuranGambar.y : tinggi;
            transform.localScale = new Vector3(skalaX, skalaY, 1f);
        }

        // [KEYWORD: DETEKSI_BENTURAN_BOLA]
        // Dipanggil Unity saat collider balok ditabrak bola (OnCollisionEnter2D); langsung diabaikan jika sudahHancur == true.
        private void OnCollisionEnter2D(Collision2D tabrakan)
        {
            if (sudahHancur)
            {
                return;
            }

            if (tabrakan.gameObject.GetComponent<PengendaliBola>() == null)
            {
                return;
            }

            Hancurkan();
        }

        // [KEYWORD: HANCURKAN_BALOK_ANTI_DOUBLE_HIT]
        // ALUR DATA: Setelah ditabrak PengendaliBola -> mematikan collider & sprite -> MENGIRIM DATA (balok, jenisBalok, nilaiSkor, transform.position)
        //            ke PengelolaPermainan.TanganiBalokHancur() untuk menambah skor & menjatuhkan ItemPenguat, lalu memanggil Destroy().
        private void Hancurkan()
        {
            if (sudahHancur)
            {
                return;
            }

            sudahHancur = true;

            if (kotakTabrakan != null)
            {
                kotakTabrakan.enabled = false;
            }

            if (penampilGambar != null)
            {
                penampilGambar.enabled = false;
            }

            if (pengelolaPermainan != null)
            {
                pengelolaPermainan.TanganiBalokHancur(this, jenisBalok, nilaiSkor, transform.position);
            }

            Destroy(gameObject);
        }
    }
}
