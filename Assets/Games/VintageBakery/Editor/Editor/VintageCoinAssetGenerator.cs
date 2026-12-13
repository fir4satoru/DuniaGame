using System.IO;
using UnityEditor;
using UnityEngine;
using VintageBakery;

[InitializeOnLoad]
public static class VintageCoinAssetGenerator
{
    private const string SpritePath = "Assets/Sprites/koin_emas.png";
    private const string PrefabPath = "Assets/Prefabs/koin_emas.prefab";

    static VintageCoinAssetGenerator()
    {
        EditorApplication.delayCall += GenerateAssetsIfNeeded;
    }

    [MenuItem("Vintage Bakery/Generate Coin Sprite & Prefab")]
    public static void GenerateAssetsIfNeeded()
    {
        bool changed = false;

        if (!File.Exists(SpritePath))
        {
            CreateCoinPng();
            changed = true;
        }

        if (changed)
        {
            AssetDatabase.Refresh();
        }

        TextureImporter importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        if (!File.Exists(PrefabPath))
        {
            CreateCoinPrefab();
            AssetDatabase.Refresh();
        }

        AssignCoinPrefabToSpawner();
    }

    static void CreateCoinPng()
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
                    tex.SetPixel(x, y, clear);
                else if (dist > radius - 7f)
                    tex.SetPixel(x, y, darkCaramel);
                else if (dist > radius - 14f)
                    tex.SetPixel(x, y, copperGold);
                else
                {
                    float angle = Mathf.Atan2(dy, dx);
                    float starRadius = 15f + 7f * Mathf.Cos(5f * angle);
                    if (dist < starRadius)
                        tex.SetPixel(x, y, copperGold);
                    else
                    {
                        float hlDist = Mathf.Sqrt((dx + 16f) * (dx + 16f) + (dy - 16f) * (dy - 16f));
                        tex.SetPixel(x, y, hlDist < 18f ? creamHighlight : vintageGold);
                    }
                }
            }
        }

        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
        File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static void CreateCoinPrefab()
    {
        Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (coinSprite == null) return;

        GameObject go = new GameObject("koin_emas");
        go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = coinSprite;
        sr.sortingOrder = 5;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        go.AddComponent<VintageCoin>();

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
    }

    static void AssignCoinPrefabToSpawner()
    {
        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (coinPrefab == null) return;

        ItemSpawner spawner = Object.FindObjectOfType<ItemSpawner>();
        if (spawner != null && spawner.coinPrefab == null)
        {
            Undo.RecordObject(spawner, "Assign Coin Prefab");
            spawner.coinPrefab = coinPrefab;
            EditorUtility.SetDirty(spawner);
        }
    }
}

