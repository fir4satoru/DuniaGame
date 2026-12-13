using UnityEngine;

namespace VintageBakery
{
public class ItemSpawner : MonoBehaviour
{
    public GameObject[] itemsToSpawn;
    public GameObject coinPrefab;
    public float spawnInterval = 1.2f;
    public float minSpawnInterval = 0.45f;
    public float spawnRangeX = 7f;

    private float timer = 0f;

    void Start()
    {
        if (spawnInterval <= 0f) spawnInterval = 1.2f;
        if (minSpawnInterval <= 0f) minSpawnInterval = 0.45f;
        if (spawnRangeX <= 0f) spawnRangeX = 7f;
    }

    void Update()
    {
        if (Time.timeScale == 0f || itemsToSpawn == null || itemsToSpawn.Length == 0)
            return;

        timer += Time.deltaTime;

        // Semakin tinggi skor, jeda spawn sedikit lebih cepat (hingga batas minSpawnInterval)
        float currentScore = GameManager.instance != null ? GameManager.instance.score : 0f;
        float currentInterval = Mathf.Max(minSpawnInterval, spawnInterval - (currentScore * 0.002f));

        if (timer >= currentInterval)
        {
            timer = 0f;
            SpawnRandomItem();
        }
    }

    void SpawnRandomItem()
    {
        float randomX = Random.Range(-spawnRangeX, spawnRangeX);
        Vector3 spawnPos = new Vector3(randomX, transform.position.y, 0f);

        // Peluang 18% memunculkan Koin Emas Vintage
        if (Random.value < 0.18f)
        {
            if (coinPrefab != null)
                Instantiate(coinPrefab, spawnPos, Quaternion.identity);
            else
                VintageCoin.SpawnAt(spawnPos);
            return;
        }

        int randomIndex = Random.Range(0, itemsToSpawn.Length);
        Instantiate(itemsToSpawn[randomIndex], spawnPos, Quaternion.identity);
    }
}
}
