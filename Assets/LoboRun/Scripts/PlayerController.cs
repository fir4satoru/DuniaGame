using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Mengatur pergerakan pemain (Serigala) secara 4 arah (WASD / Arrow Keys),
    /// rotasi halus menghadap arah gerak, dan pembatasan area bermain.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Pengaturan Gerak")]
        [Tooltip("Kecepatan gerak pemain dalam unit per detik")]
        public float moveSpeed = 6f;

        [Tooltip("Kecepatan rotasi halus saat berbelok")]
        public float rotationSpeed = 12f;

        [Header("Batas Area Bermain")]
        public float minX = -10.5f;
        public float maxX = 10.5f;
        public float minY = 1f;
        public float maxY = 53f;

        private Rigidbody2D rb;
        private Vector2 moveInput;

        /// <summary>
        /// Inisialisasi komponen Rigidbody2D dan arah hadap awal pemain ke bawah (180 derajat).
        /// </summary>
        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Sprite wolf.png menghadap ke ATAS secara default,
            // sehingga di awal game menghadap ke ATAS (0 derajat).
            transform.rotation = Quaternion.identity;
        }

        /// <summary>
        /// Membaca input keyboard setiap frame dan memutar sprite sesuai arah gerak.
        /// </summary>
        private void Update()
        {
            // Hentikan input jika game sedang pause atau sudah selesai
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove())
            {
                moveInput = Vector2.zero;
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            // Normalisasi vektor agar gerak diagonal tidak lebih cepat dari gerak lurus
            moveInput = new Vector2(horizontal, vertical).normalized;

            // Putar sprite menghadap arah gerak jika pemain sedang bergerak
            if (moveInput.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(moveInput.y, moveInput.x) * Mathf.Rad2Deg - 90f;
                Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// Menggerakkan Rigidbody2D dan membatasi posisi pemain di dalam map.
        /// </summary>
        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.CanPlayerMove())
            {
                rb.velocity = Vector2.zero;
                return;
            }

            rb.velocity = moveInput * moveSpeed;

            // Batasi posisi pemain agar tidak keluar dari batas map
            Vector2 clampedPosition = rb.position;
            clampedPosition.x = Mathf.Clamp(clampedPosition.x, minX, maxX);
            clampedPosition.y = Mathf.Clamp(clampedPosition.y, minY, maxY);
            rb.position = clampedPosition;
        }
    }
}
