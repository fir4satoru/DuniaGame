using UnityEngine;

namespace LoboRun
{
    /// <summary>
    /// Memunculkan gerobak kayu secara berkala pada jalur tertentu.
    /// </summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        [Header("Pengaturan Spawner")]
        [Tooltip("Prefab gerobak yang akan di-spawn")]
        public GameObject obstaclePrefab;

        [Tooltip("Jeda waktu antar spawn dalam detik")]
        public float spawnInterval = 3f;

        [Tooltip("Kecepatan gerobak yang di-spawn")]
        public float obstacleSpeed = 4f;

        [Tooltip("Arah gerak gerobak: +1 ke kanan, -1 ke kiri")]
        public int moveDirection = 1;

        private float timer;

        /// <summary>
        /// Langsung memunculkan 2 gerobak awal di dalam jalur agar jalan langsung aktif.
        /// </summary>
        private void Start()
        {
            if (obstaclePrefab == null) return;

            // Spawn 2 gerobak awal di posisi tersebar dalam jalur
            SpawnAtX(-5f);
            SpawnAtX(5f);
            timer = 0f;
        }

        /// <summary>
        /// Menghitung timer untuk memunculkan gerobak baru dari luar layar.
        /// </summary>
        private void Update()
        {
            if (obstaclePrefab == null) return;

            timer += Time.deltaTime;
            if (timer >= spawnInterval)
            {
                timer = 0f;
                float spawnX = moveDirection > 0 ? -14.5f : 14.5f;
                SpawnAtX(spawnX);
            }
        }

        /// <summary>
        /// Membuat instance gerobak pada koordinat X tertentu dengan kecepatan dan arah sesuai spawner.
        /// </summary>
        private void SpawnAtX(float posX)
        {
            Vector3 spawnPos = new Vector3(posX, transform.position.y, 0f);
            GameObject obj = Instantiate(obstaclePrefab, spawnPos, Quaternion.identity);

            ObstacleMover mover = obj.GetComponent<ObstacleMover>();
            if (mover != null)
            {
                mover.speed = obstacleSpeed;
                mover.direction = moveDirection;
            }
        }
    }
}
