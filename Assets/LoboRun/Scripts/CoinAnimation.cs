using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Memberikan animasi denyut skala halus pada koin emas berdasarkan skala awalnya.
    /// </summary>
    public class CoinAnimation : MonoBehaviour
    {
        [Header("Pengaturan Animasi")]
        [Tooltip("Kecepatan denyut animasi koin")]
        public float pulseSpeed = 4f;

        [Tooltip("Besar perubahan skala (persentase dari skala awal)")]
        public float pulseAmount = 0.12f;

        private Vector3 initialScale;

        /// <summary>
        /// Menyimpan skala awal hasil auto-scale agar animasi tidak merusak ukuran koin.
        /// </summary>
        private void Start()
        {
            initialScale = transform.localScale;
        }

        /// <summary>
        /// Mengubah skala koin naik-turun menggunakan fungsi Sinus.
        /// </summary>
        private void Update()
        {
            float scaleFactor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            transform.localScale = initialScale * scaleFactor;
        }
    }
}
