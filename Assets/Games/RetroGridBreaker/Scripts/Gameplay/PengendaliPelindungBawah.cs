using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: PELINDUNG_BAWAH_CORE]
    // Pengendali Penghalang Sementara di Bawah Pemukul (Bottom Shield Controller):
    // Mengaktifkan atau menonaktifkan BoxCollider2D dan SpriteRenderer penghalang horizontal di atas ZonaJatuh
    // untuk memantulkan bola selama durasi power-up Pelindung Bawah aktif. Dirujuk oleh PengelolaPermainan & PengendaliBola.
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PengendaliPelindungBawah : MonoBehaviour
    {
        // [KEYWORD: KOMPONEN_PELINDUNG]
        // Referensi BoxCollider2D (pemantul fisika bola) dan SpriteRenderer (tampilan garis pelindung Terracotta).
        [SerializeField] private BoxCollider2D kotakPelindung;
        [SerializeField] private SpriteRenderer penampilPelindung;

        // Status baca-saja apakah Pelindung Bawah sedang aktif.
        public bool SedangAktif { get; private set; }

        // [KEYWORD: PELINDUNG_AWAKE]
        // Mengambil referensi komponen dan memastikan pelindung selalu mati (nonaktif) saat adegan dimulai.
        private void Awake()
        {
            if (kotakPelindung == null)
            {
                kotakPelindung = GetComponent<BoxCollider2D>();
            }
            if (penampilPelindung == null)
            {
                penampilPelindung = GetComponent<SpriteRenderer>();
            }

            AturAktif(false);
        }

        // [KEYWORD: ATUR_AKTIF_PELINDUNG]
        // Dipanggil Coroutine di PengelolaPermainan: menghidupkan/mematikan collider dan gambar secara bersamaan.
        public void AturAktif(bool aktif)
        {
            SedangAktif = aktif;

            if (kotakPelindung != null)
            {
                kotakPelindung.enabled = aktif;
            }

            if (penampilPelindung != null)
            {
                penampilPelindung.enabled = aktif;
                if (aktif && penampilPelindung.sprite == null)
                {
                    penampilPelindung.color = PaletRetro.TerracottaAksen;
                }
            }
        }
    }
}
