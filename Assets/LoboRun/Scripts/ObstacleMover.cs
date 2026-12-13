using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Menggerakkan rintangan (gerobak kayu) secara horizontal dan menghapusnya
    /// ketika sudah melewati batas luar layar.
    /// </summary>
    public class ObstacleMover : MonoBehaviour
    {
        [Header("Pengaturan Gerak Gerobak")]
        [Tooltip("Kecepatan gerak horizontal gerobak")]
        public float speed = 4f;

        [Tooltip("Arah gerak: +1 ke kanan, -1 ke kiri")]
        public int direction = 1;

        private SpriteRenderer spriteRenderer;

        /// <summary>
        /// Menyesuaikan arah hadap sprite gerobak berdasarkan arah gerak.
        /// </summary>
        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            // Sprite wagon.png menghadap ke KANAN secara default,
            // jika bergerak ke kiri (-1) maka sprite di-flip horizontal.
            if (spriteRenderer != null && direction < 0)
            {
                spriteRenderer.flipX = true;
            }
        }

        /// <summary>
        /// Menggerakkan gerobak setiap frame dan menghancurkannya jika sudah di luar batas.
        /// </summary>
        private void Update()
        {
            transform.Translate(Vector2.right * (direction * speed * Time.deltaTime), Space.World);

            if (Mathf.Abs(transform.position.x) > 16.5f)
            {
                Destroy(gameObject);
            }
        }
    }
}
