using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Item penguat yang jatuh ke bawah dari balok khusus.
    /// Jika tertangkap pemukul akan mengaktifkan efeknya; jika jatuh melewati batas bawah akan dihancurkan tanpa mengurangi nyawa.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPenguat : MonoBehaviour
    {
        [Header("Pengaturan Jatuh")]
        [SerializeField] private float kecepatanJatuh = 3.2f;

        [Header("Gambar per Jenis Penguat")]
        [SerializeField] private SpriteRenderer penampilGambar;
        [SerializeField] private Sprite gambarBolaKembarTiga;
        [SerializeField] private Sprite gambarPelindungBawah;

        private JenisPenguat jenisPenguat;
        private PengelolaPermainan pengelolaPermainan;
        private bool sudahDipakai;

        private void Awake()
        {
            if (penampilGambar == null)
            {
                penampilGambar = GetComponent<SpriteRenderer>();
            }

            BoxCollider2D kotak = GetComponent<BoxCollider2D>();
            kotak.isTrigger = true;

            // Rigidbody2D Kinematik wajib agar OnTriggerEnter2D aktif saat menyentuh Pemukul atau ZonaJatuh
            Rigidbody2D tubuhFisika = GetComponent<Rigidbody2D>();
            tubuhFisika.bodyType = RigidbodyType2D.Kinematic;
            tubuhFisika.gravityScale = 0f;
            tubuhFisika.freezeRotation = true;
            tubuhFisika.simulated = true;
        }

        /// <summary>
        /// Mengatur jenis penguat dan gambarnya saat muncul.
        /// </summary>
        public void Inisialisasi(JenisPenguat jenis, PengelolaPermainan pengelola)
        {
            jenisPenguat = jenis;
            pengelolaPermainan = pengelola;
            sudahDipakai = false;

            if (penampilGambar != null)
            {
                if (jenis == JenisPenguat.BolaKembarTiga)
                {
                    if (gambarBolaKembarTiga != null)
                    {
                        penampilGambar.sprite = gambarBolaKembarTiga;
                        penampilGambar.color = Color.white;
                    }
                    else
                    {
                        penampilGambar.color = PaletRetro.OkerPemukul;
                    }
                }
                else
                {
                    if (gambarPelindungBawah != null)
                    {
                        penampilGambar.sprite = gambarPelindungBawah;
                        penampilGambar.color = Color.white;
                    }
                    else
                    {
                        penampilGambar.color = PaletRetro.TerracottaAksen;
                    }
                }
            }
        }

        // Menggerakkan kapsul penguat turun perlahan selama permainan aktif
        private void Update()
        {
            if (sudahDipakai)
            {
                return;
            }

            if (PengelolaPermainan.Instansi != null && PengelolaPermainan.Instansi.StatusSaatIni != StatusPermainan.Bermain)
            {
                return;
            }

            transform.position += Vector3.down * (kecepatanJatuh * Time.deltaTime);
        }

        // Mendeteksi saat kapsul penguat tertangkap oleh pemukul pemain
        private void OnTriggerEnter2D(Collider2D objekLain)
        {
            if (sudahDipakai)
            {
                return;
            }

            if (objekLain.GetComponent<PengendaliPemukul>() != null)
            {
                sudahDipakai = true;
                if (pengelolaPermainan != null)
                {
                    pengelolaPermainan.TanganiPenguatTertangkap(this, jenisPenguat);
                }
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Dipanggil oleh ZonaJatuh ketika item penguat melewati batas bawah tanpa tertangkap.
        /// </summary>
        public void SaatTerlewatPemukul()
        {
            if (sudahDipakai)
            {
                return;
            }

            sudahDipakai = true;
            if (pengelolaPermainan != null)
            {
                pengelolaPermainan.TanganiPenguatTerlewat(this);
            }
            Destroy(gameObject);
        }
    }
}
