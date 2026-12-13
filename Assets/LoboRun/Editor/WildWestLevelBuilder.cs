using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LoboRun
{
    /// <summary>
    /// Editor Script untuk membangun seluruh level, prefab, sprite, dan UI
    /// game Wild West 2D secara otomatis melalui menu Tools > Build UAS Game Level.
    /// </summary>
    public class WildWestLevelBuilder : EditorWindow
    {
        private const string GeneratedSpritesFolder = "Assets/LoboRun/Sprites/Generated";
        private const string PrefabsFolder = "Assets/LoboRun/Prefabs";
        private const string ScenesFolder = "Assets/LoboRun/Scenes";
        private const string MainScenePath = "Assets/LoboRun/Scenes/LoboRun_Main.unity";

        [MenuItem("Tools/Build UAS Game Level")]
        public static void BuildGameLevel()
        {
            EnsureFolder("Assets/LoboRun/Sprites");
            EnsureFolder(GeneratedSpritesFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(ScenesFolder);

            // 1. Registrasi Tag wajib
            RegisterTag("Obstacle");
            RegisterTag("Coin");
            RegisterTag("Checkpoint");
            RegisterTag("Finish");

            // 2. Buat tekstur latar prosedural permanen (.png) & refresh aset
            AssetDatabase.Refresh();
            Sprite solidSprite = CreateAndLoadSolidPng("solid_white.png", 64, 64, Color.white);
            Sprite dashSprite = CreateAndLoadDashedLinePng("road_dash.png");
            Sprite bridgeSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/bridge.png", "fallback_bridge.png", new Color(0.62f, 0.38f, 0.16f));
            Sprite finishSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/finish_gate.png", "fallback_finish.png", Color.white);

            // Muat background kustom dari Assets/Sprites/Background/
            Sprite bgSandSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/Background/BG_Sand.png", "fallback_sand.png", new Color(0.87f, 0.76f, 0.56f));
            Sprite bgGrassSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/Background/BG_Grass.png", "fallback_grass.png", new Color(0.42f, 0.72f, 0.36f));
            Sprite bgRiverSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/Background/BG_River.jpeg", "fallback_river.png", new Color(0.20f, 0.58f, 0.88f));
            Sprite bgRoadSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/Background/BG_Road.png", "fallback_road.png", new Color(0.28f, 0.22f, 0.18f));
            Sprite bgTownSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/Background/BG_Town.png", "fallback_town.png", new Color(0.94f, 0.86f, 0.68f));

            // 3. Import / Fallback sprite utama
            Sprite wolfSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/wolf.png", "fallback_wolf.png", new Color(0.45f, 0.45f, 0.5f));
            Sprite wagonSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/wagon.png", "fallback_wagon.png", new Color(0.55f, 0.27f, 0.07f));
            Sprite coinSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/coin.png", "fallback_coin.png", new Color(1f, 0.84f, 0f));

            Dictionary<string, Sprite> propsSprites = LoadOrCreatePropsSprites(solidSprite);

            // 4. Buat scene baru
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 5. Buat Prefab Gerobak & Koin
            GameObject wagonPrefab = CreateWagonPrefab(wagonSprite);
            GameObject coinPrefab = CreateCoinPrefab(coinSprite);

            // 6. Bangun 4 Zona Level
            GameObject levelRoot = new GameObject("--- LEVEL ENVIRONMENT ---");
            BuildZone1StartArea(levelRoot.transform, bgSandSprite, solidSprite, propsSprites, wagonPrefab, coinPrefab);
            GameObject checkpointObj = BuildZone2SafeZone(levelRoot.transform, bgGrassSprite, bgRiverSprite, solidSprite, bridgeSprite, propsSprites);
            BuildZone3ChallengeZone(levelRoot.transform, bgRoadSprite, dashSprite, propsSprites, wagonPrefab, coinPrefab);
            BuildZone4FinishArea(levelRoot.transform, bgTownSprite, finishSprite, propsSprites);

            // 7. Buat Player Serigala
            GameObject playerObj = CreatePlayer(wolfSprite);

            // 8. Buat Main Camera
            CreateMainCamera(playerObj.transform);

            // 9. Buat UI Canvas & EventSystem
            CreateEventSystem();
            GameManager gm = CreateGameManagerAndUI(playerObj, checkpointObj);

            // 10. Simpan Scene & daftarkan ke Build Settings
            EditorSceneManager.SaveScene(newScene, MainScenePath);
            RegisterSceneInBuildSettings(MainScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[WildWestLevelBuilder] Level UAS Wild West berhasil dibangun di " + MainScenePath);
            EditorUtility.DisplayDialog("Build Selesai", "Level UAS Wild West berhasil dibangun!\nTekan Play untuk mencoba game.", "OK");
        }

        #region 1. Tag & Folder Helpers

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path).Replace("\\", "/");
                string folderName = Path.GetFileName(path);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void RegisterTag(string tagName)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
                    return;
            }

            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
            tagManager.ApplyModifiedProperties();
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            foreach (var s in scenes)
            {
                if (s.path == scenePath)
                {
                    s.enabled = true;
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        #endregion

        #region 2. Sprite Import, Auto-Slice & Procedural PNGs

        private static Sprite LoadOrCreateSingleSprite(string primaryPath, string fallbackFileName, Color fallbackColor)
        {
            if (File.Exists(primaryPath))
            {
                TextureImporter importer = AssetImporter.GetAtPath(primaryPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                Sprite loaded = AssetDatabase.LoadAssetAtPath<Sprite>(primaryPath);
                if (loaded != null) return loaded;
            }

            return CreateAndLoadSolidPng(fallbackFileName, 64, 64, fallbackColor);
        }

        private static Dictionary<string, Sprite> LoadOrCreatePropsSprites(Sprite fallbackSprite)
        {
            Dictionary<string, Sprite> dict = new Dictionary<string, Sprite>();
            string propsPath = "Assets/LoboRun/Sprites/props.png";

            if (File.Exists(propsPath))
            {
                TextureImporter importer = AssetImporter.GetAtPath(propsPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.isReadable = true;
                    importer.SaveAndReimport();

                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(propsPath);
                    if (tex != null)
                    {
                        int halfW = tex.width / 2;
                        int halfH = tex.height / 2;

    #pragma warning disable 0618
                        SpriteMetaData[] metas = new SpriteMetaData[4];
                        metas[0] = new SpriteMetaData { name = "cactus", rect = new Rect(0, halfH, halfW, halfH), pivot = new Vector2(0.5f, 0.5f) };
                        metas[1] = new SpriteMetaData { name = "rock", rect = new Rect(halfW, halfH, halfW, halfH), pivot = new Vector2(0.5f, 0.5f) };
                        metas[2] = new SpriteMetaData { name = "barrel", rect = new Rect(0, 0, halfW, halfH), pivot = new Vector2(0.5f, 0.5f) };
                        metas[3] = new SpriteMetaData { name = "flag", rect = new Rect(halfW, 0, halfW, halfH), pivot = new Vector2(0.5f, 0.5f) };
                        importer.spritesheet = metas;
    #pragma warning restore 0618
                        EditorUtility.SetDirty(importer);
                        importer.SaveAndReimport();
                    }
                }

                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(propsPath);
                foreach (Object obj in assets)
                {
                    if (obj is Sprite s)
                    {
                        dict[s.name] = s;
                    }
                }
            }

            // Muat prop individual jika tersedia di Assets/Sprites/
            string[] propNames = { "cactus", "rock", "barrel", "flag", "fence", "tree" };
            foreach (string pName in propNames)
            {
                string pPath = $"Assets/LoboRun/Sprites/{pName}.png";
                if (File.Exists(pPath))
                {
                    dict[pName] = LoadOrCreateSingleSprite(pPath, $"fallback_{pName}.png", Color.white);
                }
            }

            // Fallback aman jika props.png atau prop individual belum ada
            if (!dict.ContainsKey("cactus")) dict["cactus"] = CreateAndLoadSolidPng("fallback_cactus.png", 64, 64, new Color(0.18f, 0.6f, 0.22f));
            if (!dict.ContainsKey("rock")) dict["rock"] = CreateAndLoadSolidPng("fallback_rock.png", 64, 64, new Color(0.5f, 0.5f, 0.5f));
            if (!dict.ContainsKey("barrel")) dict["barrel"] = CreateAndLoadSolidPng("fallback_barrel.png", 64, 64, new Color(0.6f, 0.35f, 0.15f));
            if (!dict.ContainsKey("flag")) dict["flag"] = CreateAndLoadSolidPng("fallback_flag.png", 64, 64, new Color(0.9f, 0.2f, 0.2f));

            return dict;
        }

        private static Sprite CreateAndLoadSolidPng(string fileName, int width, int height, Color color)
        {
            string path = $"{GeneratedSpritesFolder}/{fileName}";
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateAndLoadDashedLinePng(string fileName)
        {
            string path = $"{GeneratedSpritesFolder}/{fileName}";
            int w = 256, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int x = 0; x < w; x++)
            {
                bool isDash = (x % 32) < 18;
                Color c = isDash ? new Color(0.95f, 0.85f, 0.55f, 0.85f) : new Color(0, 0, 0, 0);
                for (int y = 0; y < h; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateAndLoadBridgePng(string fileName)
        {
            string path = $"{GeneratedSpritesFolder}/{fileName}";
            int w = 128, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    bool plankBorder = (y % 16 == 0) || (x < 4 || x > w - 5);
                    Color c = plankBorder ? new Color(0.35f, 0.18f, 0.06f) : new Color(0.62f, 0.38f, 0.16f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateAndLoadCheckerPng(string fileName)
        {
            string path = $"{GeneratedSpritesFolder}/{fileName}";
            int w = 256, h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    bool white = ((x / 16) + (y / 16)) % 2 == 0;
                    tex.SetPixel(x, y, white ? Color.white : Color.black);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        #endregion

        #region 3. Auto-Scaling & Prefabs

        private static void ScaleSpriteToTargetSize(GameObject obj, float targetWidth, float targetHeight)
        {
            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            Vector2 size = sr.sprite.bounds.size;
            if (size.x <= 0f || size.y <= 0f) return;

            obj.transform.localScale = new Vector3(targetWidth / size.x, targetHeight / size.y, 1f);
        }

        private static GameObject CreateWagonPrefab(Sprite wagonSprite)
        {
            GameObject wagon = new GameObject("WagonPrefab");
            wagon.tag = "Obstacle";

            SpriteRenderer sr = wagon.AddComponent<SpriteRenderer>();
            sr.sprite = wagonSprite;
            sr.sortingOrder = 10;

            ScaleSpriteToTargetSize(wagon, 2.8f, 1.6f);

            BoxCollider2D col = wagon.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = sr.sprite.bounds.size * 0.75f;

            Rigidbody2D rb = wagon.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            wagon.AddComponent<ObstacleMover>();

            string path = $"{PrefabsFolder}/WagonPrefab.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(wagon, path);
            DestroyImmediate(wagon);
            return prefab;
        }

        private static GameObject CreateCoinPrefab(Sprite coinSprite)
        {
            GameObject coin = new GameObject("CoinPrefab");
            coin.tag = "Coin";

            SpriteRenderer sr = coin.AddComponent<SpriteRenderer>();
            sr.sprite = coinSprite;
            sr.sortingOrder = 5;

            ScaleSpriteToTargetSize(coin, 0.85f, 0.85f);

            CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
            col.isTrigger = true;

            coin.AddComponent<CoinAnimation>();

            string path = $"{PrefabsFolder}/CoinPrefab.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(coin, path);
            DestroyImmediate(coin);
            return prefab;
        }

        #endregion

        #region 4. Level Zones Builder

        private static GameObject CreateBackgroundRect(string name, Transform parent, Sprite sprite, Color color, Vector3 pos, float width, float height, int sortingOrder)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            ScaleSpriteToTargetSize(obj, width, height);
            return obj;
        }

        private static void CreateStaticProp(string name, Transform parent, Sprite sprite, Vector3 pos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 0;

            ScaleSpriteToTargetSize(obj, 1.3f, 1.3f);

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = sr.sprite.bounds.size * 0.75f;
        }

        private static void CreateSpawner(string name, Transform parent, float yPos, int direction, float speed, float interval, GameObject wagonPrefab)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = new Vector3(0f, yPos, 0f);

            ObstacleSpawner spawner = obj.AddComponent<ObstacleSpawner>();
            spawner.obstaclePrefab = wagonPrefab;
            spawner.moveDirection = direction;
            spawner.obstacleSpeed = speed;
            spawner.spawnInterval = interval;
        }

        private static void SpawnCoin(Transform parent, GameObject coinPrefab, Vector3 pos)
        {
            GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab, parent);
            coin.transform.position = pos;
        }

        private static void BuildZone1StartArea(Transform parent, Sprite bgSandSprite, Sprite solidSprite, Dictionary<string, Sprite> props, GameObject wagonPrefab, GameObject coinPrefab)
        {
            GameObject z1 = new GameObject("Zone1_StartArea");
            z1.transform.SetParent(parent);

            // Latar gurun pasir (Y: 0 s/d +14)
            CreateBackgroundRect("BG_Zone1_Sand", z1.transform, bgSandSprite, Color.white, new Vector3(0f, 7f, 0f), 28f, 14f, -10);

            // 2 jalur jalan tanah di Y = +6 dan Y = +10
            CreateBackgroundRect("Road_Z1_1", z1.transform, solidSprite, new Color(0.58f, 0.45f, 0.30f), new Vector3(0f, 6f, 0f), 28f, 2.5f, -9);
            CreateBackgroundRect("Road_Z1_2", z1.transform, solidSprite, new Color(0.58f, 0.45f, 0.30f), new Vector3(0f, 10f, 0f), 28f, 2.5f, -9);

            CreateSpawner("Spawner_Z1_1", z1.transform, 6f, 1, 3.5f, 3.3f, wagonPrefab);
            CreateSpawner("Spawner_Z1_2", z1.transform, 10f, -1, 4.0f, 3.4f, wagonPrefab);

            // Elemen diam mengarahkan pemain ke tengah
            CreateStaticProp("Cactus_Z1_L1", z1.transform, props["cactus"], new Vector3(-8f, 2f, 0f));
            CreateStaticProp("Rock_Z1_L2", z1.transform, props["rock"], new Vector3(-5f, 3.5f, 0f));
            CreateStaticProp("Barrel_Z1_R1", z1.transform, props["barrel"], new Vector3(8f, 2f, 0f));
            CreateStaticProp("Cactus_Z1_R2", z1.transform, props["cactus"], new Vector3(5f, 3.5f, 0f));
            CreateStaticProp("Rock_Z1_L3", z1.transform, props["rock"], new Vector3(-7f, 12.5f, 0f));
            CreateStaticProp("Barrel_Z1_R3", z1.transform, props["barrel"], new Vector3(7f, 12.5f, 0f));

            // 4 Koin pemanasan
            SpawnCoin(z1.transform, coinPrefab, new Vector3(-2.5f, 6f, 0f));
            SpawnCoin(z1.transform, coinPrefab, new Vector3(2.5f, 6f, 0f));
            SpawnCoin(z1.transform, coinPrefab, new Vector3(-3f, 10f, 0f));
            SpawnCoin(z1.transform, coinPrefab, new Vector3(3f, 10f, 0f));
        }

        private static GameObject BuildZone2SafeZone(Transform parent, Sprite bgGrassSprite, Sprite bgRiverSprite, Sprite solidSprite, Sprite bridgeSprite, Dictionary<string, Sprite> props)
        {
            GameObject z2 = new GameObject("Zone2_SafeZone");
            z2.transform.SetParent(parent);

            // Latar rumput hijau aman (Y: +14 s/d +24)
            CreateBackgroundRect("BG_Zone2_Grass", z2.transform, bgGrassSprite, Color.white, new Vector3(0f, 19f, 0f), 28f, 10f, -10);

            // Sungai horizontal di Y = +19 (tinggi 3 unit)
            CreateBackgroundRect("River_Visual", z2.transform, bgRiverSprite, Color.white, new Vector3(0f, 19f, 0f), 28f, 3f, -8);

            // Collider sungai sisi kiri (-14 s/d -2.5 -> lebar 11.5, tengah -8.25)
            GameObject riverLeft = CreateBackgroundRect("River_Col_Left", z2.transform, solidSprite, new Color(0, 0, 0, 0), new Vector3(-8.25f, 19f, 0f), 11.5f, 3f, -8);
            riverLeft.AddComponent<BoxCollider2D>().isTrigger = false;

            // Collider sungai sisi kanan (+2.5 s/d +14 -> lebar 11.5, tengah +8.25)
            GameObject riverRight = CreateBackgroundRect("River_Col_Right", z2.transform, solidSprite, new Color(0, 0, 0, 0), new Vector3(8.25f, 19f, 0f), 11.5f, 3f, -8);
            riverRight.AddComponent<BoxCollider2D>().isTrigger = false;

            // Jembatan kayu di tengah (X = -2.5 s/d +2.5 -> lebar 5)
            CreateBackgroundRect("Bridge_Wood", z2.transform, bridgeSprite, Color.white, new Vector3(0f, 19f, 0f), 5f, 3.2f, -5);

            // Bendera Checkpoint di (0, +21.5)
            GameObject checkpoint = new GameObject("Checkpoint_Flag");
            checkpoint.tag = "Checkpoint";
            checkpoint.transform.SetParent(z2.transform);
            checkpoint.transform.position = new Vector3(0f, 21.5f, 0f);
            SpriteRenderer cpSr = checkpoint.AddComponent<SpriteRenderer>();
            cpSr.sprite = props["flag"];
            cpSr.sortingOrder = 0;
            ScaleSpriteToTargetSize(checkpoint, 1.5f, 1.5f);
            BoxCollider2D cpCol = checkpoint.AddComponent<BoxCollider2D>();
            cpCol.isTrigger = true;

            // Dekorasi pinggir taman (tidak memblokir jembatan)
            CreateStaticProp("Rock_Z2_L", z2.transform, props["rock"], new Vector3(-7f, 16f, 0f));
            CreateStaticProp("Cactus_Z2_R", z2.transform, props["cactus"], new Vector3(7f, 16f, 0f));
            CreateStaticProp("Barrel_Z2_L", z2.transform, props["barrel"], new Vector3(-8f, 22f, 0f));
            CreateStaticProp("Rock_Z2_R", z2.transform, props["rock"], new Vector3(8f, 22f, 0f));

            return checkpoint;
        }

        private static void BuildZone3ChallengeZone(Transform parent, Sprite bgRoadSprite, Sprite dashSprite, Dictionary<string, Sprite> props, GameObject wagonPrefab, GameObject coinPrefab)
        {
            GameObject z3 = new GameObject("Zone3_ChallengeZone");
            z3.transform.SetParent(parent);

            // Latar jalan raya Wild West (Y: +24 s/d +46)
            CreateBackgroundRect("BG_Zone3_Road", z3.transform, bgRoadSprite, Color.white, new Vector3(0f, 35f, 0f), 28f, 22f, -10);

            // 5 jalur kendaraan: Y = +27, +31, +35, +39, +43
            float[] laneY = { 27f, 31f, 35f, 39f, 43f };
            int[] dirs = { 1, -1, 1, -1, 1 };
            float[] speeds = { 5.0f, 5.8f, 6.5f, 6.0f, 7.2f };
            float[] intervals = { 2.6f, 2.4f, 2.3f, 2.5f, 2.2f };

            for (int i = 0; i < laneY.Length; i++)
            {
                CreateSpawner($"Spawner_Z3_{i + 1}", z3.transform, laneY[i], dirs[i], speeds[i], intervals[i], wagonPrefab);

                if (i < laneY.Length - 1)
                {
                    float dividerY = (laneY[i] + laneY[i + 1]) / 2f;
                    CreateBackgroundRect($"LaneDivider_{i + 1}", z3.transform, dashSprite, Color.white, new Vector3(0f, dividerY, 0f), 28f, 0.25f, -5);
                }
            }

            // Elemen diam tersebar di pembatas Y = +29, +37, +41
            CreateStaticProp("Rock_Z3_1", z3.transform, props["rock"], new Vector3(-6f, 29f, 0f));
            CreateStaticProp("Barrel_Z3_2", z3.transform, props["barrel"], new Vector3(4f, 29f, 0f));
            CreateStaticProp("Cactus_Z3_3", z3.transform, props["cactus"], new Vector3(-2f, 37f, 0f));
            CreateStaticProp("Rock_Z3_4", z3.transform, props["rock"], new Vector3(7f, 37f, 0f));
            CreateStaticProp("Barrel_Z3_5", z3.transform, props["barrel"], new Vector3(-7f, 41f, 0f));
            CreateStaticProp("Cactus_Z3_6", z3.transform, props["cactus"], new Vector3(3f, 41f, 0f));

            // 6 Koin Bonus di Zona 3
            SpawnCoin(z3.transform, coinPrefab, new Vector3(-4f, 27f, 0f));
            SpawnCoin(z3.transform, coinPrefab, new Vector3(4f, 31f, 0f));
            SpawnCoin(z3.transform, coinPrefab, new Vector3(0f, 35f, 0f));
            SpawnCoin(z3.transform, coinPrefab, new Vector3(-5f, 39f, 0f));
            SpawnCoin(z3.transform, coinPrefab, new Vector3(5f, 39f, 0f));
            SpawnCoin(z3.transform, coinPrefab, new Vector3(0f, 43f, 0f));
        }

        private static void BuildZone4FinishArea(Transform parent, Sprite bgTownSprite, Sprite finishSprite, Dictionary<string, Sprite> props)
        {
            GameObject z4 = new GameObject("Zone4_FinishArea");
            z4.transform.SetParent(parent);

            // Latar area kota/pasir cerah (Y: +46 s/d +54)
            CreateBackgroundRect("BG_Zone4_Town", z4.transform, bgTownSprite, Color.white, new Vector3(0f, 50f, 0f), 28f, 8f, -10);

            // Garis Finish kotak-kotak hitam-putih di Y = +51
            GameObject finishLine = CreateBackgroundRect("Finish_Line", z4.transform, finishSprite, Color.white, new Vector3(0f, 51f, 0f), 28f, 1.2f, -5);
            finishLine.tag = "Finish";
            BoxCollider2D finCol = finishLine.AddComponent<BoxCollider2D>();
            finCol.isTrigger = true;

            // Dekorasi kiri-kanan
            CreateStaticProp("Barrel_Z4_L", z4.transform, props["barrel"], new Vector3(-9f, 48.5f, 0f));
            CreateStaticProp("Rock_Z4_R", z4.transform, props["rock"], new Vector3(9f, 48.5f, 0f));
            CreateStaticProp("Barrel_Z4_L2", z4.transform, props["barrel"], new Vector3(-9f, 52.5f, 0f));
            CreateStaticProp("Rock_Z4_R2", z4.transform, props["rock"], new Vector3(9f, 52.5f, 0f));
        }

        #endregion

        #region 5. Player, Camera & UI

        private static GameObject CreatePlayer(Sprite wolfSprite)
        {
            GameObject player = new GameObject("Player_Wolf");
            player.transform.position = new Vector3(0f, 2f, 0f);

            SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = wolfSprite;
            sr.sortingOrder = 10;

            ScaleSpriteToTargetSize(player, 1.3f, 1.3f);

            BoxCollider2D col = player.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = sr.sprite.bounds.size * 0.65f;

            Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerCollision>();

            return player;
        }

        private static void CreateMainCamera(Transform playerTransform)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 6.5f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.5f;
            cam.backgroundColor = new Color(0.15f, 0.12f, 0.10f);

            camObj.AddComponent<AudioListener>();

            CameraFollow follow = camObj.AddComponent<CameraFollow>();
            follow.target = playerTransform;
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static GameManager CreateGameManagerAndUI(GameObject playerObj, GameObject checkpointObj)
        {
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gm.playerTransform = playerObj.transform;
            gm.playerRb = playerObj.GetComponent<Rigidbody2D>();
            gm.playerSprite = playerObj.GetComponent<SpriteRenderer>();

            gm.bgmSource = gmObj.AddComponent<AudioSource>();
            gm.sfxSource = gmObj.AddComponent<AudioSource>();

            // Hubungkan seluruh 7 AudioClip dari Assets/Audio/ secara otomatis
            gm.bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/bgm_wildwest.wav");
            gm.coinSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_coin.wav");
            gm.hitSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_hit.wav");
            gm.checkpointSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_checkpoint.wav");
            gm.winSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_win.wav");
            gm.gameOverSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_gameover.wav");
            gm.clickSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/LoboRun/Audio/sfx_click.wav");

            // Canvas 1920x1080
            GameObject canvasObj = new GameObject("UI_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Muat sprite UI pixel art dari Assets/Sprites/UI/
            Sprite hudBarSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/ui_hud_bar.png", "fallback_hud.png", new Color(0.24f, 0.15f, 0.08f, 0.92f));
            Sprite popupPanelSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/ui_popup_panel.png", "fallback_popup.png", new Color(0.29f, 0.17f, 0.09f, 0.96f));
            Sprite uiButtonSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/ui_button.png", "fallback_btn.png", new Color(0.61f, 0.38f, 0.17f, 1f));
            Sprite heartFull = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/heart_full.png", "fallback_hf.png", Color.red);
            Sprite heartEmpty = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/heart_empty.png", "fallback_he.png", Color.gray);
            Sprite clockSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/clock_icon.png", "fallback_clk.png", Color.white);
            Sprite pauseIconSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/UI/pause_icon.png", "fallback_pause.png", Color.white);
            Sprite coinUiSprite = LoadOrCreateSingleSprite("Assets/LoboRun/Sprites/coin.png", "fallback_coin_ui.png", Color.yellow);

            gm.heartFullSprite = heartFull;
            gm.heartEmptySprite = heartEmpty;

            // 1. HUD BAR ATAS-TENGAH (780 x 84 px)
            GameObject hudBar = new GameObject("HUD_TopBar");
            gm.hudBar = hudBar;
            hudBar.transform.SetParent(canvasObj.transform, false);
            RectTransform hudRt = hudBar.AddComponent<RectTransform>();
            hudRt.anchorMin = new Vector2(0.5f, 1f);
            hudRt.anchorMax = new Vector2(0.5f, 1f);
            hudRt.pivot = new Vector2(0.5f, 1f);
            hudRt.anchoredPosition = new Vector2(0f, -20f);
            hudRt.sizeDelta = new Vector2(780f, 84f);

            Image hudBg = hudBar.AddComponent<Image>();
            hudBg.sprite = hudBarSprite;
            hudBg.type = Image.Type.Sliced;

            HorizontalLayoutGroup hlg = hudBar.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 12, 12);
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // 1a. 3 Ikon Hati Nyawa
            GameObject heartsGroup = new GameObject("HeartsGroup");
            heartsGroup.transform.SetParent(hudBar.transform, false);
            heartsGroup.AddComponent<RectTransform>().sizeDelta = new Vector2(150f, 48f);
            HorizontalLayoutGroup heartsLayout = heartsGroup.AddComponent<HorizontalLayoutGroup>();
            heartsLayout.spacing = 6f;
            heartsLayout.childAlignment = TextAnchor.MiddleCenter;
            heartsLayout.childControlWidth = false;
            heartsLayout.childControlHeight = false;

            gm.heartIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject hObj = new GameObject($"Heart_{i + 1}");
                hObj.transform.SetParent(heartsGroup.transform, false);
                hObj.AddComponent<RectTransform>().sizeDelta = new Vector2(42f, 42f);
                Image hImg = hObj.AddComponent<Image>();
                hImg.sprite = heartFull;
                hImg.preserveAspect = true;
                gm.heartIcons[i] = hImg;
            }

            // 1b. Koin (Ikon + Angka)
            GameObject coinGroup = new GameObject("CoinGroup");
            coinGroup.transform.SetParent(hudBar.transform, false);
            coinGroup.AddComponent<RectTransform>().sizeDelta = new Vector2(140f, 48f);
            HorizontalLayoutGroup coinLayout = coinGroup.AddComponent<HorizontalLayoutGroup>();
            coinLayout.spacing = 10f;
            coinLayout.childAlignment = TextAnchor.MiddleCenter;
            coinLayout.childControlWidth = false;
            coinLayout.childControlHeight = false;

            GameObject cIconObj = new GameObject("CoinIcon");
            cIconObj.transform.SetParent(coinGroup.transform, false);
            cIconObj.AddComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            Image cIconImg = cIconObj.AddComponent<Image>();
            cIconImg.sprite = coinUiSprite;
            cIconImg.preserveAspect = true;

            gm.coinText = CreateUIText("CoinText", coinGroup.transform, defaultFont, "0", 36, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 48f), new Color(1f, 0.85f, 0.2f));

            // 1c. Timer (Ikon Jam + 00:00)
            GameObject timerGroup = new GameObject("TimerGroup");
            timerGroup.transform.SetParent(hudBar.transform, false);
            timerGroup.AddComponent<RectTransform>().sizeDelta = new Vector2(180f, 48f);
            HorizontalLayoutGroup timerLayout = timerGroup.AddComponent<HorizontalLayoutGroup>();
            timerLayout.spacing = 10f;
            timerLayout.childAlignment = TextAnchor.MiddleCenter;
            timerLayout.childControlWidth = false;
            timerLayout.childControlHeight = false;

            GameObject tIconObj = new GameObject("ClockIcon");
            tIconObj.transform.SetParent(timerGroup.transform, false);
            tIconObj.AddComponent<RectTransform>().sizeDelta = new Vector2(40f, 40f);
            Image tIconImg = tIconObj.AddComponent<Image>();
            tIconImg.sprite = clockSprite;
            tIconImg.preserveAspect = true;

            gm.timerText = CreateUIText("TimerText", timerGroup.transform, defaultFont, "00:00", 36, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 48f), new Color(0.98f, 0.94f, 0.82f));

            // 1d. Tombol Pause di kanan HUD Bar
            GameObject hudPauseObj = new GameObject("HudPauseButton");
            hudPauseObj.transform.SetParent(hudBar.transform, false);
            hudPauseObj.AddComponent<RectTransform>().sizeDelta = new Vector2(56f, 56f);
            Image hudPauseBg = hudPauseObj.AddComponent<Image>();
            hudPauseBg.sprite = uiButtonSprite;
            hudPauseBg.type = Image.Type.Sliced;
            gm.hudPauseButton = hudPauseObj.AddComponent<Button>();

            GameObject pauseIconObj = new GameObject("PauseIcon");
            pauseIconObj.transform.SetParent(hudPauseObj.transform, false);
            RectTransform piRt = pauseIconObj.AddComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0.5f, 0.5f);
            piRt.anchorMax = new Vector2(0.5f, 0.5f);
            piRt.sizeDelta = new Vector2(32f, 32f);
            Image piImg = pauseIconObj.AddComponent<Image>();
            piImg.sprite = pauseIconSprite;
            piImg.preserveAspect = true;

            gm.checkpointNotificationText = CreateUIText("CheckpointNotif", canvasObj.transform, defaultFont, "CHECKPOINT TERSIMPAN!", 48, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.8f), Vector2.zero, new Vector2(800f, 90f), new Color(0.2f, 1f, 0.2f));
            gm.checkpointNotificationText.gameObject.SetActive(false);

            // 2. POP-UP PAUSE VINTAGE RETRO
            gm.pausePanel = CreatePanel("PausePanel", canvasObj.transform, new Color(0f, 0f, 0f, 0.65f));
            GameObject pauseBox = new GameObject("PausePopupBox");
            pauseBox.transform.SetParent(gm.pausePanel.transform, false);
            RectTransform pbRt = pauseBox.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.5f, 0.5f);
            pbRt.anchorMax = new Vector2(0.5f, 0.5f);
            pbRt.sizeDelta = new Vector2(520f, 520f);
            Image pbImg = pauseBox.AddComponent<Image>();
            pbImg.sprite = popupPanelSprite;
            pbImg.type = Image.Type.Sliced;

            Text pauseTitle = CreateUIText("PauseTitle", pauseBox.transform, defaultFont, "PAUSED", 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(440f, 90f), new Color(1f, 0.84f, 0.24f));
            Shadow titleShadow = pauseTitle.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.15f, 0.08f, 0.03f, 1f);
            titleShadow.effectDistance = new Vector2(3f, -3f);

            gm.resumeButton = CreateUIButton("ResumeButton", pauseBox.transform, defaultFont, "LANJUTKAN", new Vector2(0f, 80f), Color.white, uiButtonSprite);
            gm.pauseRestartButton = CreateUIButton("PauseRestartButton", pauseBox.transform, defaultFont, "ULANGI", new Vector2(0f, -10f), Color.white, uiButtonSprite);
            gm.audioToggleButton = CreateUIButton("AudioToggleButton", pauseBox.transform, defaultFont, "AUDIO: ON", new Vector2(0f, -100f), Color.white, uiButtonSprite);
            gm.audioToggleText = gm.audioToggleButton.GetComponentInChildren<Text>();
            gm.pauseExitButton = CreateUIButton("PauseExitButton", pauseBox.transform, defaultFont, "KELUAR", new Vector2(0f, -190f), new Color(0.85f, 0.45f, 0.45f), uiButtonSprite);
            gm.pausePanel.SetActive(false);

            // Panel Win
            gm.winPanel = CreatePanel("WinPanel", canvasObj.transform, new Color(0f, 0.2f, 0f, 0.85f));
            CreateUIText("WinTitle", gm.winPanel.transform, defaultFont, "YOU WIN!", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(700f, 130f), Color.yellow);
            gm.winStatsText = CreateUIText("WinStats", gm.winPanel.transform, defaultFont, "Koin: 0 | Waktu: 00:00", 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(800f, 80f), Color.white);
            gm.winRestartButton = CreateUIButton("WinRestartButton", gm.winPanel.transform, defaultFont, "Main Lagi", new Vector2(0f, -80f), new Color(0.2f, 0.65f, 0.2f));
            gm.winExitButton = CreateUIButton("WinExitButton", gm.winPanel.transform, defaultFont, "KELUAR", new Vector2(0f, -175f), new Color(0.75f, 0.35f, 0.35f), uiButtonSprite);
            gm.winPanel.SetActive(false);

            // Panel Game Over
            gm.gameOverPanel = CreatePanel("GameOverPanel", canvasObj.transform, new Color(0.25f, 0f, 0f, 0.85f));
            CreateUIText("GameOverTitle", gm.gameOverPanel.transform, defaultFont, "GAME OVER", 84, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(700f, 130f), Color.red);
            gm.gameOverStatsText = CreateUIText("GameOverStats", gm.gameOverPanel.transform, defaultFont, "Koin: 0 | Waktu: 00:00", 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(800f, 80f), Color.white);
            gm.gameOverRestartButton = CreateUIButton("GameOverRestartButton", gm.gameOverPanel.transform, defaultFont, "Coba Lagi", new Vector2(0f, -80f), new Color(0.75f, 0.2f, 0.2f));
            gm.gameOverExitButton = CreateUIButton("GameOverExitButton", gm.gameOverPanel.transform, defaultFont, "KELUAR", new Vector2(0f, -175f), new Color(0.75f, 0.35f, 0.35f), uiButtonSprite);
            gm.gameOverPanel.SetActive(false);

            // 3. START MENU PANEL (PALING DEPAN & AKTIF SAAT MULAI)
            gm.startMenuPanel = CreatePanel("StartMenuPanel", canvasObj.transform, new Color(0.08f, 0.05f, 0.03f, 0.75f));
            GameObject startBox = new GameObject("StartMenuBox");
            startBox.transform.SetParent(gm.startMenuPanel.transform, false);
            RectTransform sbRt = startBox.AddComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.5f, 0.5f);
            sbRt.anchorMax = new Vector2(0.5f, 0.5f);
            sbRt.sizeDelta = new Vector2(600f, 460f);
            Image sbImg = startBox.AddComponent<Image>();
            sbImg.sprite = popupPanelSprite;
            sbImg.type = Image.Type.Sliced;

            Text gameTitle = CreateUIText("GameTitle", startBox.transform, defaultFont, "LOBO RUN", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(540f, 100f), new Color(1f, 0.84f, 0.24f));
            Outline titleOutline = gameTitle.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0.2f, 0.1f, 0.04f, 1f);
            titleOutline.effectDistance = new Vector2(3f, -3f);
            Shadow startShadow = gameTitle.gameObject.AddComponent<Shadow>();
            startShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            startShadow.effectDistance = new Vector2(4f, -4f);

            CreateUIText("GameSubtitle", startBox.transform, defaultFont, "Wild West Crossing", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.67f), new Vector2(0.5f, 0.67f), Vector2.zero, new Vector2(480f, 50f), new Color(0.98f, 0.94f, 0.82f));

            gm.playButton = CreateUIButton("PlayButton", startBox.transform, defaultFont, "PLAY", new Vector2(0f, -15f), Color.white, uiButtonSprite);
            gm.startExitButton = CreateUIButton("StartExitButton", startBox.transform, defaultFont, "KELUAR", new Vector2(0f, -115f), new Color(0.85f, 0.45f, 0.45f), uiButtonSprite);
            gm.startMenuStatusText = CreateUIText("StartStatusText", startBox.transform, defaultFont, "", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(540f, 40f), new Color(1f, 0.6f, 0.4f));
            gm.startMenuPanel.SetActive(true);

            return gm;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            return panel;
        }

        private static Text CreateUIText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            return txt;
        }

        private static Button CreateUIButton(string name, Transform parent, Font font, string label, Vector2 anchoredPos, Color bgColor, Sprite btnSprite = null)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(360f, 76f);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
            }

            Button btn = btnObj.AddComponent<Button>();
            CreateUIText("Text", btnObj.transform, font, label, 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 76f), new Color(0.98f, 0.94f, 0.82f));

            return btn;
        }

        #endregion
    }
}
