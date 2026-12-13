using System.Collections;
using UnityEngine;
using TMPro;

namespace VintageBakery
{
public class VintageCoin : MonoBehaviour
{
    public float fallSpeed = 4.6f; // 1.15x kecepatan normal (4f)
    public float maxBonusSpeed = 3.5f;

    private static Sprite cachedCoinSprite;
    private Vector3 baseScale = new Vector3(0.65f, 0.65f, 1f);

    public static void SpawnAt(Vector3 position)
    {
        if (cachedCoinSprite == null)
            cachedCoinSprite = CreateCoinSprite();

        GameObject coinObj = new GameObject("VintageCoin");
        coinObj.transform.position = position;
        coinObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

        SpriteRenderer sr = coinObj.AddComponent<SpriteRenderer>();
        sr.sprite = cachedCoinSprite;
        sr.sortingOrder = 5;

        CircleCollider2D col = coinObj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        coinObj.AddComponent<VintageCoin>();
    }

    void Update()
    {
        float currentScore = GameManager.instance != null ? GameManager.instance.score : 0f;
        float bonusSpeed = Mathf.Min(maxBonusSpeed, currentScore * 0.01f);
        float currentFallSpeed = (fallSpeed + bonusSpeed) * 1.2f;

        transform.Translate(Vector3.down * currentFallSpeed * Time.deltaTime, Space.World);

        // Animasi berputar horizontal (efek koin berputar & berkilau)
        float spin = Mathf.Cos(Time.time * 6f);
        transform.localScale = new Vector3(baseScale.x * (0.35f + 0.65f * Mathf.Abs(spin)), baseScale.y, baseScale.z);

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
                GameManager.instance.CatchCoin(transform.position);

            Destroy(gameObject);
        }
    }

    public static void ShowFloatingText(Vector3 worldPos, string message)
    {
        GameObject popupObj = new GameObject("CoinPopupText");
        popupObj.transform.position = worldPos + Vector3.up * 0.6f;

        TextMeshPro tmp = popupObj.AddComponent<TextMeshPro>();
        tmp.text = message;
        tmp.fontSize = 5.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = 20;

        Color gold;
        Color brown;
        ColorUtility.TryParseHtmlString("#F4C44E", out gold);
        ColorUtility.TryParseHtmlString("#5D4037", out brown);

        tmp.color = gold;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = brown;

        popupObj.AddComponent<FloatingPopupBehaviour>();
    }

    static Sprite CreateCoinSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color darkCaramel, copperGold, vintageGold, creamHighlight;
        ColorUtility.TryParseHtmlString("#5D4037", out darkCaramel);
        ColorUtility.TryParseHtmlString("#C88A2E", out copperGold);
        ColorUtility.TryParseHtmlString("#F4C44E", out vintageGold);
        ColorUtility.TryParseHtmlString("#FFF3C4", out creamHighlight);
        Color clear = new Color(0, 0, 0, 0);

        float center = (size - 1) * 0.5f;
        float radius = size * 0.46f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > radius)
                {
                    tex.SetPixel(x, y, clear);
                }
                else if (dist > radius - 7f)
                {
                    tex.SetPixel(x, y, darkCaramel);
                }
                else if (dist > radius - 14f)
                {
                    tex.SetPixel(x, y, copperGold);
                }
                else
                {
                    // Simbol bintang/mahkota kecil di tengah koin
                    float angle = Mathf.Atan2(dy, dx);
                    float starRadius = 15f + 7f * Mathf.Cos(5f * angle);
                    if (dist < starRadius)
                    {
                        tex.SetPixel(x, y, copperGold);
                    }
                    else
                    {
                        // Kilau krem terang di sisi kiri atas
                        float hlDist = Mathf.Sqrt((dx + 16f) * (dx + 16f) + (dy - 16f) * (dy - 16f));
                        if (hlDist < 18f)
                            tex.SetPixel(x, y, creamHighlight);
                        else
                            tex.SetPixel(x, y, vintageGold);
                    }
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}

public class FloatingPopupBehaviour : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(FloatAndFade());
    }

    IEnumerator FloatAndFade()
    {
        TextMeshPro tmp = GetComponent<TextMeshPro>();
        Color startColor = tmp != null ? tmp.color : Color.yellow;
        float duration = 0.7f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.Translate(Vector3.up * 1.4f * Time.deltaTime);

            if (tmp != null)
            {
                float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
                tmp.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            }
            yield return null;
        }

        Destroy(gameObject);
    }
}
}

