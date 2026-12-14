using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Mengelola objek World di Hierarchy (Backdrop, Decor, Track, SunHole) baik di Edit mode maupun Play mode.
    /// </summary>
    [ExecuteAlways]
    public class WorldVisuals : MonoBehaviour
    {
        [Header("Assets (Sprites & Material)")]
        public Sprite backdropSprite;
        public Sprite tikiSprite;
        public Sprite glyphSprite;
        public Sprite sunSprite;
        public Sprite glowSprite;
        public Sprite discSprite;
        public Material trackMaterial;

        public TrackPath Path { get; private set; }
        bool _built;

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null) EnsureBuilt();
                };
                return;
            }
#endif
            EnsureBuilt();
        }

        public TrackPath EnsureBuilt()
        {
            if (Path == null)
                Path = TrackPath.Create(17.6f, 6.9f, 4.6f);

            if (_built && transform.Find("Track") != null && transform.Find("SunHole") != null)
            {
                RefreshSprites();
                return Path;
            }

            Sprite bdSpr = backdropSprite != null ? backdropSprite : ZumaArt.Backdrop;
            Sprite tikiSpr = tikiSprite != null ? tikiSprite : ZumaArt.Tiki;
            Sprite glyphSpr = glyphSprite != null ? glyphSprite : ZumaArt.Glyph;
            Sprite sunSpr = sunSprite != null ? sunSprite : ZumaArt.Sun;
            Sprite glowSpr = glowSprite != null ? glowSprite : ZumaArt.Glow;
            Sprite discSpr = discSprite != null ? discSprite : ZumaArt.Disc;
            Material trkMat = trackMaterial != null ? trackMaterial : ZumaArt.TrackMaterial;

            // 1. Backdrop (pas 16:9 mengikuti kamera)
            Transform bd = EnsureChild("Backdrop");
            EnsureSprite(bd, bdSpr, Color.white, -100, Vector3.zero, Vector3.one);

            // 2. Decor
            Transform decor = EnsureChild("Decor");
            PlaceDecor(decor, "tikiKiri", tikiSpr, new Vector2(-8.40f, -3.50f), 1.55f, new Color(0.86f, 0.88f, 0.80f, 0.95f), -90);
            PlaceDecor(decor, "tikiKanan", tikiSpr, new Vector2(8.48f, 3.35f), 1.35f, new Color(0.82f, 0.84f, 0.76f, 0.92f), -90);
            PlaceDecor(decor, "glyph1", glyphSpr, new Vector2(-7.05f, 2.85f), 1.25f, new Color(0.82f, 0.85f, 0.75f, 0.90f), -91);
            PlaceDecor(decor, "glyph2", glyphSpr, new Vector2(6.95f, -3.05f), 1.40f, new Color(0.78f, 0.81f, 0.71f, 0.88f), -91);
            PlaceDecor(decor, "glyph3", glyphSpr, new Vector2(-5.45f, -4.25f), 0.95f, new Color(0.72f, 0.75f, 0.66f, 0.75f), -91);
            PlaceDecor(decor, "glyph4", glyphSpr, new Vector2(5.70f, 4.10f), 0.90f, new Color(0.72f, 0.75f, 0.66f, 0.75f), -91);
            PlaceDecor(decor, "glyph5", glyphSpr, new Vector2(-3.35f, 3.95f), 0.70f, new Color(0.66f, 0.69f, 0.60f, 0.58f), -91);
            PlaceDecor(decor, "glyph6", glyphSpr, new Vector2(3.25f, -4.30f), 0.66f, new Color(0.66f, 0.69f, 0.60f, 0.55f), -91);

            // 3. Track
            Transform track = EnsureChild("Track");
            Path.BuildVisual(track, trkMat);

            // 4. SunHole
            Transform sunHole = EnsureChild("SunHole");
            sunHole.position = new Vector3(Path.End.x, Path.End.y, 0f);
            EnsureSprite(EnsureChild(sunHole, "sunGlow"), glowSpr, new Color(0.99f, 0.78f, 0.30f, 0.28f), 4, Vector3.zero, Vector3.one * 2.25f);
            EnsureSprite(EnsureChild(sunHole, "Sun"), sunSpr, Color.white, 5, Vector3.zero, Vector3.one * 1.38f);
            EnsureSprite(EnsureChild(sunHole, "hole"), discSpr, new Color(0.08f, 0.06f, 0.035f), 6, Vector3.zero, Vector3.one * 0.54f);

            _built = true;
            return Path;
        }

        void RefreshSprites()
        {
            Transform bd = transform.Find("Backdrop");
            if (bd != null)
            {
                bd.localScale = Vector3.one;
                var sr = bd.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite == null) sr.sprite = backdropSprite != null ? backdropSprite : ZumaArt.Backdrop;
            }

            Transform decor = transform.Find("Decor");
            if (decor != null)
            {
                SetSpriteIfNull(decor.Find("tikiKiri"), tikiSprite != null ? tikiSprite : ZumaArt.Tiki);
                SetSpriteIfNull(decor.Find("tikiKanan"), tikiSprite != null ? tikiSprite : ZumaArt.Tiki);
                Sprite gSpr = glyphSprite != null ? glyphSprite : ZumaArt.Glyph;
                for (int i = 1; i <= 6; i++)
                    SetSpriteIfNull(decor.Find("glyph" + i), gSpr);
            }

            Transform sunHole = transform.Find("SunHole");
            if (sunHole != null)
            {
                SetSpriteIfNull(sunHole.Find("sunGlow"), glowSprite != null ? glowSprite : ZumaArt.Glow);
                SetSpriteIfNull(sunHole.Find("Sun"), sunSprite != null ? sunSprite : ZumaArt.Sun);
                SetSpriteIfNull(sunHole.Find("hole"), discSprite != null ? discSprite : ZumaArt.Disc);
            }

            Transform track = transform.Find("Track");
            if (track != null && Path != null)
                Path.BuildVisual(track, trackMaterial != null ? trackMaterial : ZumaArt.TrackMaterial);
        }

        static void SetSpriteIfNull(Transform t, Sprite sprite)
        {
            if (t == null) return;
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null) sr.sprite = sprite;
        }

        Transform EnsureChild(string name)
        {
            return EnsureChild(transform, name);
        }

        static Transform EnsureChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
            }
            return t;
        }

        static SpriteRenderer EnsureSprite(Transform target, Sprite sprite, Color color, int order, Vector3 localPos, Vector3 localScale)
        {
            var sr = target.GetComponent<SpriteRenderer>();
            if (sr == null) sr = target.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            target.localPosition = localPos;
            target.localScale = localScale;
            return sr;
        }

        static void PlaceDecor(Transform parent, string name, Sprite sprite, Vector2 pos, float scale, Color color, int order)
        {
            Transform t = EnsureChild(parent, name);
            EnsureSprite(t, sprite, color, order, new Vector3(pos.x, pos.y, 0f), Vector3.one * scale);
        }
    }
}
