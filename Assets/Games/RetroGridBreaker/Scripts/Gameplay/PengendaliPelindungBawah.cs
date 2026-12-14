using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Penghalang mendatar sementara di bawah pemukul (di atas ZonaJatuh)
    /// yang memantulkan bola selama durasi penguat "Pelindung Bawah" aktif.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PengendaliPelindungBawah : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D kotakPelindung;
        [SerializeField] private SpriteRenderer penampilPelindung;

        public bool SedangAktif { get; private set; }

        // Saat awal ronde, pelindung bawah selalu dalam keadaan nonaktif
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

        /// <summary>
        /// Mengaktifkan atau menonaktifkan tampilan dan tabrakan pelindung bawah.
        /// </summary>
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
