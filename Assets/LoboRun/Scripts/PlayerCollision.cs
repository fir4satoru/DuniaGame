using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Mendeteksi tabrakan trigger pemain dengan rintangan, koin, checkpoint, dan garis finish.
    /// </summary>
    public class PlayerCollision : MonoBehaviour
    {
        /// <summary>
        /// Dipanggil otomatis oleh Unity saat collider pemain menyentuh collider trigger lain.
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (GameManager.Instance == null) return;

            if (other.CompareTag("Obstacle"))
            {
                GameManager.Instance.OnPlayerHit();
            }
            else if (other.CompareTag("Coin"))
            {
                GameManager.Instance.AddCoin(1);
                Destroy(other.gameObject);
            }
            else if (other.CompareTag("Checkpoint"))
            {
                GameManager.Instance.ActivateCheckpoint(other.transform.position);

                // Ubah warna bendera menjadi hijau terang sebagai tanda aktif
                SpriteRenderer sr = other.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = new Color(0.2f, 1f, 0.2f, 1f);
                }

                // Matikan collider agar checkpoint tidak terpicu berulang kali
                other.enabled = false;
            }
            else if (other.CompareTag("Finish"))
            {
                GameManager.Instance.WinGame();
            }
        }
    }
}
