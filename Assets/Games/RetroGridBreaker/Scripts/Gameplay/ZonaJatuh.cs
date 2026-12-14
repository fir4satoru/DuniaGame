using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: ZONA_JATUH_CORE]
    // Area Pemicu Batas Bawah Arena (KillZone):
    // Terletak di bawah Pelindung Bawah dengan BoxCollider2D (isTrigger = true).
    // Menangkap bola yang jatuh untuk dilaporkan ke PengelolaPermainan, serta menghancurkan ItemPenguat yang terlewat tanpa kurangi nyawa.
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaJatuh : MonoBehaviour
    {
        // [KEYWORD: ZONA_JATUH_AWAKE]
        // Memastikan BoxCollider2D selalu bertipe Trigger agar bola/item langsung melewatinya tanpa memantul.
        private void Awake()
        {
            BoxCollider2D kotak = GetComponent<BoxCollider2D>();
            kotak.isTrigger = true;
        }

        // [KEYWORD: DETEKSI_OBJEK_JATUH]
        // ALUR DATA (OnTriggerEnter2D):
        //   - Jika objekLain memiliki PengendaliBola -> MENGIRIM referensi bola ke PengelolaPermainan.TanganiBolaJatuh(bola) untuk evaluasi nyawa.
        //   - Jika objekLain memiliki ItemPenguat -> memanggil penguat.SaatTerlewatPemukul() agar dihapus tanpa mengurangi nyawa.
        private void OnTriggerEnter2D(Collider2D objekLain)
        {
            PengendaliBola bola = objekLain.GetComponent<PengendaliBola>();
            if (bola != null)
            {
                if (PengelolaPermainan.Instansi != null)
                {
                    PengelolaPermainan.Instansi.TanganiBolaJatuh(bola);
                }
                else
                {
                    Destroy(bola.gameObject);
                }
                return;
            }

            ItemPenguat penguat = objekLain.GetComponent<ItemPenguat>();
            if (penguat != null)
            {
                penguat.SaatTerlewatPemukul();
            }
        }
    }
}
