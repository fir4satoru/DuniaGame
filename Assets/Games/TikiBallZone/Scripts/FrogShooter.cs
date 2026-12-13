using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Kodok penembak (Player) di tengah jalur.
    /// Badan kodok berputar halus 360 derajat mengikuti arah kursor saat membidik.
    /// </summary>
    [ExecuteAlways]
    public class FrogShooter : MonoBehaviour
    {
        const float OrbitR = 0.78f;
        const float Cooldown = 0.22f;
        const int DotCount = 6;

        [Header("Referensi")]
        public GameManager game;
        public float rotateSmooth = 26f;

        Transform _frogBody;
        Transform _aimGuide;
        SpriteRenderer _loaded;
        SpriteRenderer _loadedRim;
        SpriteRenderer _next;
        SpriteRenderer[] _dots;

        int _current;
        int _nextColor = 2;
        float _aimRad = -Mathf.PI * 0.5f;
        float _bodyAngleDeg = 180f;
        float _cool;
        float _recoil;
        float _reloadScale = 1f;
        bool _built;

        void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null)
                    {
                        EnsureBuilt();
                        ApplyPreviewColors();
                    }
                };
                return;
            }
#endif
            EnsureBuilt();
        }

        public void Init(GameManager gm)
        {
            game = gm;
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_built && _frogBody != null && _loaded != null && _next != null)
            {
                RefreshSprites();
                return;
            }

            // Landasan batu statis di bawah kodok (tidak ikut berputar)
            EnsureSprite(transform, "BaseRing", ZumaArt.Ring, new Color(1f, 0.80f, 0.32f, 0.95f), 27, Vector3.zero, Vector3.one * 1.88f);
            EnsureSprite(transform, "BaseStone", ZumaArt.Disc, new Color(0.41f, 0.44f, 0.39f, 1f), 28, Vector3.zero, new Vector3(1.72f, 1.64f, 1f));
            EnsureSprite(transform, "NextSocket", ZumaArt.Disc, new Color(0.18f, 0.20f, 0.17f, 0.95f), 32, new Vector3(0.88f, -0.78f, 0f), Vector3.one * 0.44f);
            _next = EnsureBall(transform, "NextBall", _nextColor, 34, new Vector3(0.88f, -0.78f, 0f), Vector3.one * (GameManager.BallD * 0.66f));

            // Badan kodok (bagian ini berputar penuh mengikuti arah kursor; arah depan = +Y lokal)
            Transform bodyRoot = transform.Find("FrogBody");
            if (bodyRoot == null)
            {
                bodyRoot = new GameObject("FrogBody").transform;
                bodyRoot.SetParent(transform, false);
            }
            _frogBody = bodyRoot;

            EnsureSprite(_frogBody, "outline", ZumaArt.Disc, new Color(0.13f, 0.29f, 0.12f), 29, Vector3.zero, new Vector3(1.26f, 1.32f, 1f));
            EnsureSprite(_frogBody, "body", ZumaArt.Disc, new Color(0.35f, 0.72f, 0.32f), 30, Vector3.zero, new Vector3(1.12f, 1.18f, 1f));
            EnsureSprite(_frogBody, "belly", ZumaArt.Disc, new Color(0.54f, 0.84f, 0.43f), 31, new Vector3(0f, -0.10f, 0f), new Vector3(0.76f, 0.76f, 1f));
            EnsureSprite(_frogBody, "crest", ZumaArt.Disc, new Color(0.23f, 0.54f, 0.21f), 32, new Vector3(0f, -0.28f, 0f), new Vector3(0.46f, 0.30f, 1f));

            EnsureSprite(_frogBody, "browL", ZumaArt.Disc, new Color(0.20f, 0.48f, 0.19f), 33, new Vector3(-0.26f, 0.10f, 0f), new Vector3(0.32f, 0.14f, 1f));
            EnsureSprite(_frogBody, "browR", ZumaArt.Disc, new Color(0.20f, 0.48f, 0.19f), 33, new Vector3(0.26f, 0.10f, 0f), new Vector3(0.32f, 0.14f, 1f));

            EnsureSprite(_frogBody, "eyeL", ZumaArt.Disc, Color.white, 32, new Vector3(-0.25f, 0.23f, 0f), Vector3.one * 0.36f);
            EnsureSprite(_frogBody, "pupilL", ZumaArt.Disc, new Color(0.08f, 0.10f, 0.08f), 33, new Vector3(-0.25f, 0.28f, 0f), Vector3.one * 0.16f);
            EnsureSprite(_frogBody, "eyeR", ZumaArt.Disc, Color.white, 32, new Vector3(0.25f, 0.23f, 0f), Vector3.one * 0.36f);
            EnsureSprite(_frogBody, "pupilR", ZumaArt.Disc, new Color(0.08f, 0.10f, 0.08f), 33, new Vector3(0.25f, 0.28f, 0f), Vector3.one * 0.16f);

            EnsureSprite(_frogBody, "nostrilL", ZumaArt.Disc, new Color(0.12f, 0.24f, 0.11f), 33, new Vector3(-0.09f, 0.38f, 0f), Vector3.one * 0.065f);
            EnsureSprite(_frogBody, "nostrilR", ZumaArt.Disc, new Color(0.12f, 0.24f, 0.11f), 33, new Vector3(0.09f, 0.38f, 0f), Vector3.one * 0.065f);

            EnsureSprite(_frogBody, "mouth", ZumaArt.Disc, new Color(0.10f, 0.19f, 0.09f), 33, new Vector3(0f, 0.46f, 0f), new Vector3(0.56f, 0.14f, 1f));
            EnsureSprite(_frogBody, "tongue", ZumaArt.Disc, new Color(0.88f, 0.27f, 0.24f), 33, new Vector3(0f, 0.54f, 0f), new Vector3(0.28f, 0.16f, 1f));

            // Aim guide + bola siap tembak berada di depan mulut (+Y lokal)
            Transform aimRoot = _frogBody.Find("AimGuide");
            if (aimRoot == null)
            {
                aimRoot = new GameObject("AimGuide").transform;
                aimRoot.SetParent(_frogBody, false);
            }
            _aimGuide = aimRoot;

            _loaded = EnsureBall(_aimGuide, "LoadedBall", _current, 36, new Vector3(0f, OrbitR, 0f), Vector3.one * (GameManager.BallD * 1.04f));
            Transform rimT = _loaded.transform.Find("rim");
            if (rimT != null) _loadedRim = rimT.GetComponent<SpriteRenderer>();

            _dots = new SpriteRenderer[DotCount];
            for (int i = 0; i < DotCount; i++)
            {
                float alpha = 0.62f - i * 0.085f;
                float size = 0.105f - i * 0.011f;
                _dots[i] = EnsureSprite(_aimGuide, "dot" + i, ZumaArt.Disc, new Color(1f, 1f, 1f, alpha), 35,
                    new Vector3(0f, 1.14f + i * 0.27f, 0f), Vector3.one * size);
            }

            _built = true;
            RefreshBallColors();
        }

        void RefreshSprites()
        {
            SetSprite(transform, "BaseRing", ZumaArt.Ring);
            SetSprite(transform, "BaseStone", ZumaArt.Disc);
            SetSprite(transform, "NextSocket", ZumaArt.Disc);
            if (_next != null) { _next.sprite = ZumaArt.Ball; SetSprite(_next.transform, "rim", ZumaArt.Ring); }
            if (_loaded != null) { _loaded.sprite = ZumaArt.Ball; SetSprite(_loaded.transform, "rim", ZumaArt.Ring); }

            if (_frogBody != null)
            {
                string[] discs = { "outline", "body", "belly", "crest", "browL", "browR", "eyeL", "pupilL", "eyeR", "pupilR", "nostrilL", "nostrilR", "mouth", "tongue" };
                for (int i = 0; i < discs.Length; i++) SetSprite(_frogBody, discs[i], ZumaArt.Disc);
            }
            if (_dots != null)
            {
                for (int i = 0; i < _dots.Length; i++)
                    if (_dots[i] != null) _dots[i].sprite = ZumaArt.Disc;
            }
        }

        static void SetSprite(Transform parent, string name, Sprite sprite)
        {
            if (parent == null) return;
            Transform t = parent.Find(name);
            if (t == null) return;
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null) sr.sprite = sprite;
        }

        static SpriteRenderer EnsureSprite(Transform parent, string name, Sprite sprite, Color color, int order, Vector3 localPos, Vector3 localScale)
        {
            Transform t = parent.Find(name);
            SpriteRenderer sr;
            if (t == null)
            {
                sr = ZumaArt.NewSprite(parent, name, sprite, color, order);
            }
            else
            {
                sr = t.GetComponent<SpriteRenderer>();
                if (sr == null) sr = t.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = order;
            }
            sr.transform.localPosition = localPos;
            sr.transform.localScale = localScale;
            return sr;
        }

        static SpriteRenderer EnsureBall(Transform parent, string name, int colorIdx, int order, Vector3 localPos, Vector3 localScale)
        {
            Transform t = parent.Find(name);
            SpriteRenderer sr;
            if (t == null)
            {
                sr = ZumaArt.NewBall(parent, name, colorIdx, order);
            }
            else
            {
                sr = t.GetComponent<SpriteRenderer>();
                if (sr == null) sr = t.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = ZumaArt.Ball;
                sr.color = ZumaArt.BallColors[Mathf.Clamp(colorIdx, 0, ZumaArt.BallColors.Length - 1)];
                sr.sortingOrder = order;
                EnsureSprite(sr.transform, "rim", ZumaArt.Ring, new Color(1f, 0.82f, 0.34f, 1f), order - 1, Vector3.zero, Vector3.one * 1.09f);
            }
            sr.transform.localPosition = localPos;
            sr.transform.localScale = localScale;
            return sr;
        }

        public void ApplyPreviewColors()
        {
            _current = ZumaArt.Red;
            _nextColor = ZumaArt.Green;
            _aimRad = 0.45f;
            _bodyAngleDeg = _aimRad * Mathf.Rad2Deg - 90f;
            if (_frogBody != null)
            {
                _frogBody.localRotation = Quaternion.Euler(0f, 0f, _bodyAngleDeg);
                _frogBody.localPosition = Vector3.zero;
            }
            RefreshBallColors();
        }

        public void OnRunStart()
        {
            EnsureBuilt();
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (game == null) return;

            _current = game.PickShooterColor();
            _nextColor = game.PickShooterColor();
            _reloadScale = 1f;
            RefreshBallColors();
        }

        void RefreshBallColors()
        {
            Color curCol = ZumaArt.BallColors[Mathf.Clamp(_current, 0, ZumaArt.BallColors.Length - 1)];
            Color nxtCol = ZumaArt.BallColors[Mathf.Clamp(_nextColor, 0, ZumaArt.BallColors.Length - 1)];

            if (_loaded != null) _loaded.color = curCol;
            if (_next != null) _next.color = nxtCol;

            if (_dots != null)
            {
                Color dotTint = Color.Lerp(Color.white, curCol, 0.45f);
                for (int i = 0; i < _dots.Length; i++)
                {
                    if (_dots[i] == null) continue;
                    dotTint.a = Mathf.Max(0.12f, 0.62f - i * 0.085f);
                    _dots[i].color = dotTint;
                }
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (game == null || game.Cam == null) return;

            EnsureBuilt();

            float dt = Time.deltaTime;

            // Putar kodok mengikuti kursor saat sedang bermain
            if (game.IsPlaying)
            {
                Vector3 mouseWorld = game.Cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 aimVec = (Vector2)mouseWorld - (Vector2)transform.position;
                if (aimVec.sqrMagnitude > 0.0004f)
                    _aimRad = Mathf.Atan2(aimVec.y, aimVec.x);

                float targetDeg = _aimRad * Mathf.Rad2Deg - 90f;
                _bodyAngleDeg = Mathf.LerpAngle(_bodyAngleDeg, targetDeg, 1f - Mathf.Exp(-rotateSmooth * dt));
                _frogBody.localRotation = Quaternion.Euler(0f, 0f, _bodyAngleDeg);
            }

            // Animasi recoil tembakan & reload bola
            _recoil = Mathf.Lerp(_recoil, 0f, 1f - Mathf.Exp(-18f * dt));
            _frogBody.localPosition = new Vector3(0f, -_recoil, 0f);

            if (_reloadScale < 1f)
            {
                _reloadScale = Mathf.Min(1f, _reloadScale + dt / 0.11f);
                float s = Mathf.Lerp(0.45f, 1.04f, 1f - Mathf.Pow(1f - _reloadScale, 3f));
                if (_loaded != null) _loaded.transform.localScale = Vector3.one * (GameManager.BallD * s);
            }

            // Pulsa lembut pada titik bidik
            if (_dots != null && _aimGuide != null)
            {
                _aimGuide.gameObject.SetActive(game.IsPlaying);
                if (game.IsPlaying)
                {
                    float wave = Time.time * 4f;
                    for (int i = 0; i < _dots.Length; i++)
                    {
                        if (_dots[i] == null) continue;
                        float pulse = 1f + 0.14f * Mathf.Sin(wave - i * 0.6f);
                        float baseSize = 0.105f - i * 0.011f;
                        _dots[i].transform.localScale = Vector3.one * (baseSize * pulse);
                    }
                }
            }

            _cool -= dt;

            if (game.IsPlaying && !HudController.PointerOverUI())
            {
                if ((Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)) && _cool <= 0f)
                    Fire();
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.LeftShift))
                    Swap();
            }
        }

        void Fire()
        {
            // Gunakan arah aktual sudut kodok saat ini agar tembakan persis keluar dari mulut kodok
            float actualRad = (_bodyAngleDeg + 90f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(actualRad), Mathf.Sin(actualRad));
            Vector2 origin = (Vector2)transform.position + dir * OrbitR;
            game.Fire(origin, dir, _current);

            _current = _nextColor;
            _nextColor = game.PickShooterColor();
            _recoil = 0.11f;
            _reloadScale = 0f;
            RefreshBallColors();
            _cool = Cooldown;
        }

        void Swap()
        {
            int t = _current;
            _current = _nextColor;
            _nextColor = t;
            _reloadScale = 0.35f;
            RefreshBallColors();
            game.PlaySwap();
            _cool = Mathf.Max(_cool, 0.06f);
        }
    }
}
