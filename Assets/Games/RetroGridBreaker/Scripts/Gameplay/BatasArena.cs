using UnityEngine;

namespace RetroGridBreaker.Permainan
{
    // [KEYWORD: BATAS_ARENA_CORE]
    // Pengelola Batas Geometris Arena 16:9:
    // Menyimpan koordinat tepi dalam dinding kiri, kanan, dan atas arena bermain agar pemukul serta bola
    // tidak pernah keluar atau menembus dinding. Dirujuk oleh PengendaliPemukul dan PengelolaPermainan.
    public class BatasArena : MonoBehaviour
    {
        [Header("Batas Dalam Arena (Koordinat Dunia 16:9)")]
        // [KEYWORD: KOORDINAT_CADANGAN_ARENA]
        // Koordinat cadangan bila referensi BoxCollider2D dinding belum diisi di Inspector.
        [SerializeField] private float batasKiriDalam = -8.2f;
        [SerializeField] private float batasKananDalam = 8.2f;
        [SerializeField] private float batasAtasDalam = 4.10f;
        [SerializeField] private float batasBawahDalam = -4.90f;

        [Header("Referensi Dinding Arena (Opsional untuk Hitung Otomatis)")]
        // [KEYWORD: COLLIDER_DINDING]
        // Referensi BoxCollider2D DindingKiri, DindingKanan, dan DindingAtas untuk pembacaan tepi dalam secara otomatis.
        [SerializeField] private BoxCollider2D dindingKiri;
        [SerializeField] private BoxCollider2D dindingKanan;
        [SerializeField] private BoxCollider2D dindingAtas;

        // [KEYWORD: PROPERTI_TEPI_DALAM]
        // Membaca sisi dalam collider lewat bounds.max.x / bounds.min.x / bounds.min.y agar selalu akurat mengikuti ukuran dinding.
        public float BatasKiriDalam => dindingKiri != null ? dindingKiri.bounds.max.x : batasKiriDalam;
        public float BatasKananDalam => dindingKanan != null ? dindingKanan.bounds.min.x : batasKananDalam;
        public float BatasAtasDalam => dindingAtas != null ? dindingAtas.bounds.min.y : batasAtasDalam;
        public float BatasBawahDalam => batasBawahDalam;

        // [KEYWORD: CLAMP_POSISI_PEMUKUL]
        // ALUR DATA: Menerima posisiTujuanX & setengahLebarPemukul dari PengendaliPemukul.Update()
        //            -> menghitung batas kiri/kanan berdasarkan BoxCollider2D dinding -> mengembalikan koordinat X aman ke PengendaliPemukul.
        // FUNGSI MATH: Mathf.Clamp(posisiTujuanX, batasMin, batasMaks) menjepit nilai X agar tidak pernah lebih kecil dari batasMin atau lebih besar dari batasMaks.
        public float BatasiPosisiPemukulX(float posisiTujuanX, float setengahLebarPemukul, float jarakAman = 0.04f)
        {
            float batasMin = BatasKiriDalam + setengahLebarPemukul + jarakAman;
            float batasMaks = BatasKananDalam - setengahLebarPemukul - jarakAman;

            if (batasMin > batasMaks)
            {
                return (BatasKiriDalam + BatasKananDalam) * 0.5f;
            }

            return Mathf.Clamp(posisiTujuanX, batasMin, batasMaks);
        }
    }
}
