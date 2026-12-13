#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TikiBallZone.EditorTools
{
    /// <summary>
    /// Otomatis menyiapkan folder, Materials, Prefabs, dan struktur Hierarchy di Scene_TikiBallZone.
    /// </summary>
    [InitializeOnLoad]
    public static class TikiBallZoneAssetSetup
    {
        const string RootFolder = "Assets/Games/TikiBallZone";

        static TikiBallZoneAssetSetup()
        {
            EditorApplication.delayCall += SetupIfNeeded;
        }

        static void SetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureAssets();
            EnsureSceneHierarchy(false);
        }

        public static void EnsureAssets()
        {
            EnsureFolder("Assets", "Games");
            EnsureFolder("Assets/Games", "TikiBallZone");
            EnsureFolder(RootFolder, "Materials");
            EnsureFolder(RootFolder, "Prefabs");
            EnsureFolder(RootFolder, "Audio");
            EnsureFolder(RootFolder, "Sprites");

            EnsureMaterial(RootFolder + "/Materials/SpriteMat.mat", "Sprites/Default");
            EnsureMaterial(RootFolder + "/Materials/TrackMat.mat", "Sprites/Default");

            EnsureChainBallPrefab();
            EnsurePopBurstPrefab();
            AssetDatabase.SaveAssets();
        }

        public static void EnsureSceneHierarchy(bool forceRebuild)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "Scene_TikiBallZone") return;

            GameManager existingGm = Object.FindFirstObjectByType<GameManager>();
            if (!forceRebuild && existingGm != null)
            {
                if (existingGm.hud != null) existingGm.hud.EnsureBuilt();
                if (existingGm.world != null) existingGm.world.EnsureBuilt();
                if (existingGm.player != null) existingGm.player.EnsureBuilt();
                FrameSceneCamera();
                return;
            }

            // Hapus objek lama dari versi sebelumnya jika masih ada
            GameObject oldZoema = GameObject.Find("Zoema");
            if (oldZoema != null) Object.DestroyImmediate(oldZoema);

            if (forceRebuild)
            {
                string[] oldNames = { "World", "Player", "Canvas", "EventSystem", "GameMenu", "AudioManager", "GameManager" };
                foreach (string n in oldNames)
                {
                    GameObject old = GameObject.Find(n);
                    if (old != null) Object.DestroyImmediate(old);
                }
            }

            // 1. Main Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.085f, 1f);

            // 2. World
            var worldGo = GetOrCreate("World");
            var world = GetOrAdd<WorldVisuals>(worldGo);
            TrackPath path = world.EnsureBuilt();

            // 3. Player (Kodok)
            var playerGo = GetOrCreate("Player");
            Vector2 spot = GameManager.FindShooterSpot(path);
            playerGo.transform.position = new Vector3(spot.x, spot.y, 0f);
            var player = GetOrAdd<FrogShooter>(playerGo);
            player.EnsureBuilt();
            player.ApplyPreviewColors();

            // 4. Canvas & EventSystem
            var canvasGo = GetOrCreate("Canvas");
            var hud = GetOrAdd<HudController>(canvasGo);
            hud.EnsureBuilt();

            // 5. GameMenu
            var menuGo = GetOrCreate("GameMenu");
            var menu = GetOrAdd<GameMenu>(menuGo);

            // 6. AudioManager
            var audioGo = GetOrCreate("AudioManager");
            var src = GetOrAdd<AudioSource>(audioGo);
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0.55f;
            var gameAudio = GetOrAdd<GameAudio>(audioGo);

            // 7. GameManager + ChainManager
            var gmGo = GetOrCreate("GameManager");
            var gm = GetOrAdd<GameManager>(gmGo);
            var chain = GetOrAdd<ChainManager>(gmGo);

            gm.world = world;
            gm.player = player;
            gm.hud = hud;
            gm.menu = menu;
            gm.audioManager = gameAudio;
            gm.chain = chain;

            player.game = gm;
            menu.gameManager = gm;
            hud.gameManager = gm;
            hud.gameMenu = menu;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            FrameSceneCamera();
        }

        static void FrameSceneCamera()
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            sv.in2DMode = true;
            sv.LookAt(Vector3.zero, Quaternion.identity, 13f);
            sv.Repaint();
        }

        static GameObject GetOrCreate(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            return go;
        }

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        static void EnsureFolder(string parent, string name)
        {
            string full = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, name);
        }

        static void EnsureMaterial(string path, string shaderName)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("UI/Default");
            if (shader == null) return;

            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        static void EnsureChainBallPrefab()
        {
            const string path = "Assets/Games/TikiBallZone/Prefabs/ChainBall.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

            var go = new GameObject("ChainBall");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<ChainBall>();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void EnsurePopBurstPrefab()
        {
            const string path = "Assets/Games/TikiBallZone/Prefabs/PopBurst.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

            var go = new GameObject("PopBurst");
            go.AddComponent<PopBurst>();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }
    }
}
#endif
