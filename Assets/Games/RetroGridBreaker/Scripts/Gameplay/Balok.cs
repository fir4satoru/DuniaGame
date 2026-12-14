using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Mewakili satu kotak balok pada susunan permainan.
    /// Dilengkapi pengaman anti sentuh ganda agar skor dan item penguat hanya diberikan tepat 1 kali.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class Balok : MonoBehaviour
    {
        [Header("Referensi Tampilan (Diatur Otomatis oleh Pembangun)")]
        [SerializeField] private SpriteRenderer penampilGambar;
        [SerializeField] private BoxCollider2D kotakTabrakan;
        [SerializeField] private Sprite gambarBalokBiasa;
        [SerializeField] private Sprite gambarBalokBolaKembarTiga;
        [SerializeField] private Sprite gambarBalokPelindungBawah;
        [SerializeField] private Sprite gambarBalokBonus;

        private JenisBalok jenisBalok = JenisBalok.Biasa;
        private int nilaiSkor = 100;
        private PengelolaPermainan pengelolaPermainan;
        private bool sudahHancur;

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

        /// <summary>
        /// Mengatur jenis balok, nilai skor, ukuran kotak, dan tampilan warna Retro 70-an.
        /// </summary>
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

        // Memilih gambar sesuai jenis balok dan menyesuaikan skalanya ke ukuran sel grid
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

            // Sesuaikan skala tepat dengan ukuran sel susunan dari KonfigurasiTingkat
            Vector2 ukuranGambar = penampilGambar.sprite != null
                ? penampilGambar.sprite.bounds.size
                : Vector2.one;

            float skalaX = ukuranGambar.x > 0.001f ? lebar / ukuranGambar.x : lebar;
            float skalaY = ukuranGambar.y > 0.001f ? tinggi / ukuranGambar.y : tinggi;
            transform.localScale = new Vector3(skalaX, skalaY, 1f);
        }

        private void OnCollisionEnter2D(Collision2D tabrakan)
        {
            // Pengaman mutlak mencegah sentuh ganda / skor ganda dalam satu langkah fisika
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

        // Menandai balok hancur, menonaktifkan collider agar tidak double-hit, lalu lapor ke PengelolaPermainan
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
