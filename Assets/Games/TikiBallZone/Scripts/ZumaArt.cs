using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Referensi palet warna & cache aset Sprite/Material nyata (dari Assets/Sprites & Assets/Materials).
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

        static Sprite _frog;
        static Sprite _frogBase;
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
                if (_mat == null) _mat = LoadEditorAsset<Material>("Assets/Games/TikiBallZone/Materials/SpriteMat.mat");
                return _mat;
            }
            set { if (value != null) _mat = value; }
        }

        public static Material TrackMaterial
        {
            get
            {
                if (_trackMat == null) _trackMat = LoadEditorAsset<Material>("Assets/Games/TikiBallZone/Materials/TrackMat.mat");
                return _trackMat != null ? _trackMat : SpriteMaterial;
            }
            set { if (value != null) _trackMat = value; }
        }

        public static Sprite Frog { get { if (_frog == null) _frog = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Frog.png"); return _frog; } set { if (value != null) _frog = value; } }
        public static Sprite FrogBase { get { if (_frogBase == null) _frogBase = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/FrogBase.png"); return _frogBase; } set { if (value != null) _frogBase = value; } }
        public static Sprite Ball { get { if (_ball == null) _ball = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Ball.png"); return _ball; } set { if (value != null) _ball = value; } }
        public static Sprite Disc { get { if (_disc == null) _disc = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Disc.png"); return _disc; } set { if (value != null) _disc = value; } }
        public static Sprite Glow { get { if (_glow == null) _glow = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Glow.png"); return _glow; } set { if (value != null) _glow = value; } }
        public static Sprite Ring { get { if (_ring == null) _ring = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Ring.png"); return _ring; } set { if (value != null) _ring = value; } }
        public static Sprite Panel { get { if (_panel == null) _panel = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Panel.png"); return _panel; } set { if (value != null) _panel = value; } }
        public static Sprite PanelSmall { get { if (_panelSmall == null) _panelSmall = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/PanelSmall.png"); return _panelSmall; } set { if (value != null) _panelSmall = value; } }
        public static Sprite Backdrop { get { if (_backdrop == null) _backdrop = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Backdrop.png"); return _backdrop; } set { if (value != null) _backdrop = value; } }
        public static Sprite Frame { get { if (_frame == null) _frame = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Frame.png"); return _frame; } set { if (value != null) _frame = value; } }
        public static Sprite Tiki { get { if (_tiki == null) _tiki = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Tiki.png"); return _tiki; } set { if (value != null) _tiki = value; } }
        public static Sprite Sun { get { if (_sun == null) _sun = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Sun.png"); return _sun; } set { if (value != null) _sun = value; } }
        public static Sprite Gem { get { if (_gem == null) _gem = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Gem.png"); return _gem; } set { if (value != null) _gem = value; } }
        public static Sprite Glyph { get { if (_glyph == null) _glyph = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/Glyph.png"); return _glyph; } set { if (value != null) _glyph = value; } }
        public static Sprite IconPlay { get { if (_iconPlay == null) _iconPlay = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/IconPlay.png"); return _iconPlay; } set { if (value != null) _iconPlay = value; } }
        public static Sprite IconRestart { get { if (_iconRestart == null) _iconRestart = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/IconRestart.png"); return _iconRestart; } set { if (value != null) _iconRestart = value; } }
        public static Sprite IconQuit { get { if (_iconQuit == null) _iconQuit = LoadEditorAsset<Sprite>("Assets/Games/TikiBallZone/Sprites/IconQuit.png"); return _iconQuit; } set { if (value != null) _iconQuit = value; } }

        static T LoadEditorAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }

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

        public static SpriteRenderer NewBall(Transform parent, string name, int color, int order, Sprite ball = null, Sprite ring = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rim = NewSprite(go.transform, "rim", ring != null ? ring : Ring, new Color(1f, 0.82f, 0.34f, 1f), order - 1);
            rim.transform.localScale = Vector3.one * 1.09f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ball != null ? ball : Ball;
            sr.color = BallColors[Mathf.Clamp(color, 0, BallColors.Length - 1)];
            sr.sortingOrder = order;
            return sr;
        }
    }
}
