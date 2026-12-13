using UnityEngine;

namespace VintageBakery
{
public class FallingItem : MonoBehaviour
{
    public enum ItemType { Good, Bad }
    public ItemType type;
    public int pointValue = 10;
    public float fallSpeed = 4f;
    public float maxBonusSpeed = 3.5f;

    void Start()
    {
        if (fallSpeed <= 0f) fallSpeed = 4f;
    }

    void Update()
    {
        // Tambah kecepatan jatuh secara bertahap seiring naiknya skor
        float currentScore = GameManager.instance != null ? GameManager.instance.score : 0f;
        float bonusSpeed = Mathf.Min(maxBonusSpeed, currentScore * 0.01f);
        float currentFallSpeed = fallSpeed + bonusSpeed;

        // Gerak jatuh ke bawah & sedikit berputar
        transform.Translate(Vector3.down * currentFallSpeed * Time.deltaTime, Space.World);
        transform.Rotate(0, 0, 45f * Time.deltaTime);

        // Hapus item jika terlewat ke bawah layar
        if (transform.position.y < -6f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (GameManager.instance != null)
            {
                if (type == ItemType.Good)
                    GameManager.instance.CatchGoodItem(pointValue);
                else
                    GameManager.instance.CatchBadItem();
            }

            Destroy(gameObject);
        }
    }
}
}
