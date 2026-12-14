using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Cache sprite & material game. Semua aset visual dibuat resolusi tinggi & halus.
    /// </summary>
    public static class ZumaArt
    {
        public const int Red = 0;
        public const int Blue = 1;
        public const int Green = 2;
        public const int Yellow = 3;
        public const int Purple = 4;

        public static readonly Color[] BallColors =
        {
            new Color(0.91f, 0.22f, 0.20f), // merah
            new Color(0.18f, 0.48f, 0.94f), // biru
            new Color(0.22f, 0.78f, 0.30f), // hijau
            new Color(0.98f, 0.80f, 0.16f), // kuning
            new Color(0.68f, 0.30f, 0.88f), // ungu
        };

        static Sprite _ball;
        static Sprite _disc;
        static Sprite _glow;
        static Sprite _ring;
        static Sprite _panel;
        static Sprite _panelSmall;
        static Sprite _backdrop;
        static Sprite _frame;
        static Sprite _tiki;
        static Sprite _sun;
        static Sprite _gem;
        static Sprite _glyph;
        static Sprite _iconPlay;
        static Sprite _iconRestart;
        static Sprite _iconQuit;
        static Material _mat;
        static Material _trackMat;

        public static Material SpriteMaterial
        {
            get
            {
                if (_mat == null)
                {
#if UNITY_EDITOR
                    _mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Games/TikiBallZone/Materials/SpriteMat.mat");
                    if (_mat != null) return _mat;
#endif
                    Shader shader = Shader.Find("Sprites/Default");
                    if (shader == null) shader = Shader.Find("Unlit/Transparent");
                    if (shader == null) shader = Shader.Find("UI/Default");
                    _mat = new Material(shader);
                    _mat.hideFlags = HideFlags.DontSave;
                }
                return _mat;
            }
        }

        public static Material TrackMaterial
        {
            get
            {
                if (_trackMat == null)
                {
#if UNITY_EDITOR
                    _trackMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Games/TikiBallZone/Materials/TrackMat.mat");
                    if (_trackMat != null) return _trackMat;
#endif
                    _trackMat = SpriteMaterial;
                }
                return _trackMat;
            }
        }

        public static Sprite Ball { get { if (_ball == null) _ball = ZumaTex.Ball(256); return _ball; } }
        public static Sprite Disc { get { if (_disc == null) _disc = ZumaTex.Disc(256); return _disc; } }
        public static Sprite Glow { get { if (_glow == null) _glow = ZumaTex.Glow(128); return _glow; } }
        public static Sprite Ring { get { if (_ring == null) _ring = ZumaTex.Ring(256); return _ring; } }
        public static Sprite Panel { get { if (_panel == null) _panel = ZumaTikiTex.Panel(256, 0.30f); return _panel; } }
        public static Sprite PanelSmall { get { if (_panelSmall == null) _panelSmall = ZumaTikiTex.Panel(160, 0.28f); return _panelSmall; } }
        public static Sprite Backdrop { get { if (_backdrop == null) _backdrop = ZumaTex.Backdrop(896, 504); return _backdrop; } }
        public static Sprite Frame { get { if (_frame == null) _frame = ZumaTikiTex.Frame(384, 88); return _frame; } }
        public static Sprite Tiki { get { if (_tiki == null) _tiki = ZumaTikiTex.Tiki(160); return _tiki; } }
        public static Sprite Sun { get { if (_sun == null) _sun = ZumaTikiTex.Sun(192); return _sun; } }
        public static Sprite Gem { get { if (_gem == null) _gem = ZumaTikiTex.Gem(128); return _gem; } }
        public static Sprite Glyph { get { if (_glyph == null) _glyph = ZumaTikiTex.Glyph(128); return _glyph; } }
        public static Sprite IconPlay { get { if (_iconPlay == null) _iconPlay = ZumaTikiTex.Icon(0, 160); return _iconPlay; } }
        public static Sprite IconRestart { get { if (_iconRestart == null) _iconRestart = ZumaTikiTex.Icon(1, 160); return _iconRestart; } }
        public static Sprite IconQuit { get { if (_iconQuit == null) _iconQuit = ZumaTikiTex.Icon(2, 160); return _iconQuit; } }

        public static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static SpriteRenderer NewBall(Transform parent, string name, int color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rim = NewSprite(go.transform, "rim", Ring, new Color(1f, 0.82f, 0.34f, 1f), order - 1);
            rim.transform.localScale = Vector3.one * 1.09f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Ball;
            sr.color = BallColors[Mathf.Clamp(color, 0, BallColors.Length - 1)];
            sr.sortingOrder = order;
            return sr;
        }
    }
}
