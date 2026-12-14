using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: ITEM_PENGUAT_CORE]
    // Entitas Kapsul Power-Up yang Jatuh (PowerUpItem):
    // Dijatuhkan dari balok khusus (Oker = Bola Kembar Tiga, Terracotta = Pelindung Bawah).
    // Menggunakan Rigidbody2D Kinematik + BoxCollider2D Trigger agar OnTriggerEnter2D pasti aktif saat menyentuh Pemukul atau ZonaJatuh.
    // Dirujuk oleh PengelolaPermainan dan ZonaJatuh.
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemPenguat : MonoBehaviour
    {
        [Header("Pengaturan Jatuh")]
        // [KEYWORD: KECEPATAN_JATUH_PENGUAT]
        // Kecepatan turun konstan kapsul penguat ke arah bawah arena (satuan world/detik).
        [SerializeField] private float kecepatanJatuh = 3.2f;

        [Header("Gambar per Jenis Penguat")]
        // [KEYWORD: VISUAL_PENGUAT_REFS]
        // Referensi SpriteRenderer dan 2 sprite kapsul penguat (Bola Kembar Tiga & Pelindung Bawah).
        [SerializeField] private SpriteRenderer penampilGambar;
        [SerializeField] private Sprite gambarBolaKembarTiga;
        [SerializeField] private Sprite gambarPelindungBawah;

        private JenisPenguat jenisPenguat;
        private PengelolaPermainan pengelolaPermainan;
        // Pengaman agar 1 item penguat hanya dapat diproses tepat 1 kali (tertangkap atau terlewat).
        private bool sudahDipakai;

        // [KEYWORD: PENGUAT_AWAKE_KINEMATIK]
        // Mengatur BoxCollider2D.isTrigger = true dan RigidbodyType2D.Kinematic agar Unity 2D Physics selalu memicu OnTriggerEnter2D.
        private void Awake()
        {
            if (penampilGambar == null)
            {
                penampilGambar = GetComponent<SpriteRenderer>();
            }

            BoxCollider2D kotak = GetComponent<BoxCollider2D>();
            kotak.isTrigger = true;

            Rigidbody2D tubuhFisika = GetComponent<Rigidbody2D>();
            tubuhFisika.bodyType = RigidbodyType2D.Kinematic;
            tubuhFisika.gravityScale = 0f;
            tubuhFisika.freezeRotation = true;
            tubuhFisika.simulated = true;
        }

        // [KEYWORD: INISIALISASI_PENGUAT]
        // Dipanggil PengelolaPermainan saat kapsul muncul: menetapkan jenis penguat dan memasang sprite yang sesuai.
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

        // [KEYWORD: GERAK_JATUH_PENGUAT]
        // Menggerakkan kapsul turun ke bawah memakai Vector3.down * kecepatanJatuh * Time.deltaTime selama permainan aktif.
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

        // [KEYWORD: DETEKSI_TANGKAP_PEMUKUL]
        // ALUR DATA: Saat trigger kapsul menyentuh PengendaliPemukul -> MENGIRIM DATA (this, jenisPenguat) ke PengelolaPermainan.TanganiPenguatTertangkap()
        //            agar PengelolaPermainan mengaktifkan Bola Kembar Tiga atau Pelindung Bawah, lalu kapsul dihapus via Destroy().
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

        // [KEYWORD: PENGUAT_TERLEWAT]
        // ALUR DATA: Dipanggil oleh ZonaJatuh.OnTriggerEnter2D() -> melapor ke PengelolaPermainan.TanganiPenguatTerlewat() untuk hapus dari daftar aktif,
        //            lalu kapsul dihapus via Destroy() tanpa mengurangi nyawa pemain.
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
