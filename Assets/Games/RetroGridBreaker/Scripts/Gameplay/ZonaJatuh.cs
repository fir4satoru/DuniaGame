using UnityEngine;
using RetroGridBreaker.Inti;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Area pemicu di bagian paling bawah arena (di bawah Pelindung Bawah).
    /// Menghancurkan bola yang jatuh dan melaporkannya ke PengelolaPermainan,
    /// serta menghancurkan item penguat yang terlewat tanpa mengurangi nyawa.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZonaJatuh : MonoBehaviour
    {
        private void Awake()
        {
            BoxCollider2D kotak = GetComponent<BoxCollider2D>();
            kotak.isTrigger = true;
        }

        // Memproses bola yang jatuh (kurangi nyawa bila semua bola habis) atau penguat yang terlewat
        private void OnTriggerEnter2D(Collider2D objekLain)
        {
            // Jika bola jatuh melewati batas bawah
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

            // Jika item penguat tidak tertangkap dan melewati batas bawah -> hancurkan tanpa mengurangi nyawa
            ItemPenguat penguat = objekLain.GetComponent<ItemPenguat>();
            if (penguat != null)
            {
                penguat.SaatTerlewatPemukul();
            }
        }
    }
}
