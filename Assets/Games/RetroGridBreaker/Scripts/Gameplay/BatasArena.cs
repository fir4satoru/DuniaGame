using UnityEngine;

namespace RetroGridBreaker.Permainan
{
    /// <summary>
    /// Menyimpan batas geometris area bermain (dinding kiri, kanan, dan atas)
    /// agar pemukul serta bola selalu terkunci di dalam arena 16:9 dengan rapi.
    /// </summary>
    public class BatasArena : MonoBehaviour
    {
        [Header("Batas Dalam Arena (Koordinat Dunia 16:9)")]
        [SerializeField] private float batasKiriDalam = -8.2f;
        [SerializeField] private float batasKananDalam = 8.2f;
        [SerializeField] private float batasAtasDalam = 4.10f;
        [SerializeField] private float batasBawahDalam = -4.90f;

        [Header("Referensi Dinding Arena (Opsional untuk Hitung Otomatis)")]
        [SerializeField] private BoxCollider2D dindingKiri;
        [SerializeField] private BoxCollider2D dindingKanan;
        [SerializeField] private BoxCollider2D dindingAtas;

        // Mengambil tepi dalam dinding dari collider bila tersedia, atau pakai koordinat cadangan
        public float BatasKiriDalam => dindingKiri != null ? dindingKiri.bounds.max.x : batasKiriDalam;
        public float BatasKananDalam => dindingKanan != null ? dindingKanan.bounds.min.x : batasKananDalam;
        public float BatasAtasDalam => dindingAtas != null ? dindingAtas.bounds.min.y : batasAtasDalam;
        public float BatasBawahDalam => batasBawahDalam;

        /// <summary>
        /// Membatasi posisi X pemukul agar tepi kiri dan kanannya tidak menembus dinding.
        /// </summary>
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
