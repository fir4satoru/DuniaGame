using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Mengatur kamera agar mengikuti posisi Y pemain secara halus,
    /// sementara posisi X dikunci di tengah (0) dan Y dibatasi agar tidak keluar map.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target & Kehalusan")]
        [Tooltip("Transform pemain yang diikuti kamera")]
        public Transform target;

        [Tooltip("Kecepatan kamera mengikuti pemain")]
        public float smoothSpeed = 6f;

        [Header("Batas Kamera (Y)")]
        public float minY = 6.5f;
        public float maxY = 47.5f;

        /// <summary>
        /// Menggerakkan kamera setelah semua pergerakan pemain selesai di Update/FixedUpdate.
        /// </summary>
        private void LateUpdate()
        {
            if (target == null) return;

            float targetY = Mathf.Clamp(target.position.y, minY, maxY);
            Vector3 desiredPosition = new Vector3(0f, targetY, transform.position.z);

            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}
