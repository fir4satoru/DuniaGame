using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Kodok penembak (Player) di tengah jalur.
    /// Memakai aset gambar Frog.png & FrogBase.png dan memutar FrogBody 360 derajat mengikuti kursor.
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

        [Header("Assets (Sprites dari Assets/Sprites)")]
        public Sprite frogBodySprite;
        public Sprite frogBaseSprite;
        public Sprite ballSprite;
        public Sprite discSprite;
        public Sprite ringSprite;

        [Header("Komponen Anak (Diisi Otomatis / Inspector)")]
        [SerializeField] SpriteRenderer basePedestal;
        [SerializeField] Transform frogBody;
        [SerializeField] Transform aimGuide;
        [SerializeField] SpriteRenderer loadedBall;
        [SerializeField] SpriteRenderer nextBall;
        [SerializeField] SpriteRenderer[] dots;

        int _current;
        int _nextColor = 2;
        float _aimRad = -Mathf.PI * 0.5f;
        float _bodyAngleDeg = 180f;
        float _cool;
        float _recoil;
        float _reloadScale = 1f;
        float _nextScale = 1f;

        void OnEnable()
        {
            BindOrRefresh();
            if (!Application.isPlaying)
                ApplyPreviewColors();
        }

        public void Init(GameManager gm)
        {
            game = gm;
            BindOrRefresh();
        }

        public void BindOrRefresh()
        {
            Sprite frogSpr = frogBodySprite != null ? frogBodySprite : ZumaArt.Frog;
            Sprite baseSpr = frogBaseSprite != null ? frogBaseSprite : ZumaArt.FrogBase;
            Sprite ballSpr = ballSprite != null ? ballSprite : ZumaArt.Ball;
            Sprite discSpr = discSprite != null ? discSprite : ZumaArt.Disc;
            Sprite ringSpr = ringSprite != null ? ringSprite : ZumaArt.Ring;

            basePedestal = EnsureSprite(transform, "BasePedestal", baseSpr, Color.white, 27, Vector3.zero, Vector3.one);
            nextBall = EnsureBall(transform, "NextBall", _nextColor, 34, new Vector3(0.44f, -0.40f, 0f), Vector3.one * (GameManager.BallD * 0.64f), ballSpr, ringSpr);

            Transform bodyT = transform.Find("FrogBody");
            if (bodyT == null)
            {
                var bodySr = ZumaArt.NewSprite(transform, "FrogBody", frogSpr, Color.white, 30);
                frogBody = bodySr.transform;
            }
            else
            {
                frogBody = bodyT;
                var bodySr = frogBody.GetComponent<SpriteRenderer>();
                if (bodySr == null) bodySr = frogBody.gameObject.AddComponent<SpriteRenderer>();
                if (frogSpr != null) bodySr.sprite = frogSpr;
                bodySr.color = Color.white;
                bodySr.sortingOrder = 30;
            }

            Transform aimT = frogBody.Find("AimGuide");
            if (aimT == null)
            {
                aimT = new GameObject("AimGuide").transform;
                aimT.SetParent(frogBody, false);
            }
            aimGuide = aimT;

            loadedBall = EnsureBall(aimGuide, "LoadedBall", _current, 36, new Vector3(0f, OrbitR, 0f), Vector3.one * (GameManager.BallD * 1.04f), ballSpr, ringSpr);

            dots = new SpriteRenderer[DotCount];
            for (int i = 0; i < DotCount; i++)
            {
                float alpha = 0.62f - i * 0.085f;
                float size = 0.105f - i * 0.011f;
                dots[i] = EnsureSprite(aimGuide, "dot" + i, discSpr, new Color(1f, 1f, 1f, alpha), 35,
                    new Vector3(0f, 1.14f + i * 0.27f, 0f), Vector3.one * size);
            }

            RefreshBallColors();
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
                if (sprite != null) sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = order;
            }
            sr.transform.localPosition = localPos;
            sr.transform.localScale = localScale;
            return sr;
        }

        static SpriteRenderer EnsureBall(Transform parent, string name, int colorIdx, int order, Vector3 localPos, Vector3 localScale, Sprite ballSpr, Sprite ringSpr)
        {
            Transform t = parent.Find(name);
            SpriteRenderer sr;
            if (t == null)
            {
                sr = ZumaArt.NewBall(parent, name, colorIdx, order, ballSpr, ringSpr);
            }
            else
            {
                sr = t.GetComponent<SpriteRenderer>();
                if (sr == null) sr = t.gameObject.AddComponent<SpriteRenderer>();
                if (ballSpr != null) sr.sprite = ballSpr;
                sr.color = ZumaArt.BallColors[Mathf.Clamp(colorIdx, 0, ZumaArt.BallColors.Length - 1)];
                sr.sortingOrder = order;
                EnsureSprite(sr.transform, "rim", ringSpr, new Color(1f, 0.82f, 0.34f, 1f), order - 1, Vector3.zero, Vector3.one * 1.09f);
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
            if (frogBody != null)
            {
                frogBody.localRotation = Quaternion.Euler(0f, 0f, _bodyAngleDeg);
                frogBody.localPosition = Vector3.zero;
            }
            RefreshBallColors();
        }

        public void OnRunStart()
        {
            BindOrRefresh();
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (game == null) return;

            _current = game.PickShooterColor();
            _nextColor = game.PickShooterColor(_current);
            _reloadScale = 1f;
            _nextScale = 1f;
            RefreshBallColors();
        }

        void RefreshBallColors()
        {
            Color curCol = ZumaArt.BallColors[Mathf.Clamp(_current, 0, ZumaArt.BallColors.Length - 1)];
            Color nxtCol = ZumaArt.BallColors[Mathf.Clamp(_nextColor, 0, ZumaArt.BallColors.Length - 1)];

            if (loadedBall != null) loadedBall.color = curCol;
            if (nextBall != null) nextBall.color = nxtCol;

            if (dots != null)
            {
                Color dotTint = Color.Lerp(Color.white, curCol, 0.45f);
                for (int i = 0; i < dots.Length; i++)
                {
                    if (dots[i] == null) continue;
                    dotTint.a = Mathf.Max(0.12f, 0.62f - i * 0.085f);
                    dots[i].color = dotTint;
                }
            }
        }

        void Update()
        {
            if (!Application.isPlaying) return;
            if (game == null) game = FindFirstObjectByType<GameManager>();
            if (game == null || game.Cam == null) return;

            float dt = Time.deltaTime;

            if (game.IsPlaying && frogBody != null)
            {
                Vector3 mouseWorld = game.Cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 aimVec = (Vector2)mouseWorld - (Vector2)transform.position;
                if (aimVec.sqrMagnitude > 0.0004f)
                    _aimRad = Mathf.Atan2(aimVec.y, aimVec.x);

                float targetDeg = _aimRad * Mathf.Rad2Deg - 90f;
                _bodyAngleDeg = Mathf.LerpAngle(_bodyAngleDeg, targetDeg, 1f - Mathf.Exp(-rotateSmooth * dt));
                frogBody.localRotation = Quaternion.Euler(0f, 0f, _bodyAngleDeg);
            }

            _recoil = Mathf.Lerp(_recoil, 0f, 1f - Mathf.Exp(-18f * dt));
            if (frogBody != null) frogBody.localPosition = new Vector3(0f, -_recoil, 0f);

            if (_reloadScale < 1f)
            {
                _reloadScale = Mathf.Min(1f, _reloadScale + dt / 0.11f);
                float s = Mathf.Lerp(0.45f, 1.04f, 1f - Mathf.Pow(1f - _reloadScale, 3f));
                if (loadedBall != null) loadedBall.transform.localScale = Vector3.one * (GameManager.BallD * s);
            }

            if (_nextScale < 1f)
            {
                _nextScale = Mathf.Min(1f, _nextScale + dt / 0.11f);
                float s = Mathf.Lerp(0.45f, 0.64f, 1f - Mathf.Pow(1f - _nextScale, 3f));
                if (nextBall != null) nextBall.transform.localScale = Vector3.one * (GameManager.BallD * s);
            }

            if (dots != null && aimGuide != null)
            {
                aimGuide.gameObject.SetActive(game.IsPlaying);
                if (game.IsPlaying)
                {
                    float wave = Time.time * 4f;
                    for (int i = 0; i < dots.Length; i++)
                    {
                        if (dots[i] == null) continue;
                        float pulse = 1f + 0.14f * Mathf.Sin(wave - i * 0.6f);
                        float baseSize = 0.105f - i * 0.011f;
                        dots[i].transform.localScale = Vector3.one * (baseSize * pulse);
                    }
                }
            }

            _cool -= dt;

            if (game.IsPlaying)
            {
                bool overUI = HudController.PointerOverUI();
                bool shootKey = Input.GetKey(KeyCode.Space);
                bool shootMouse = !overUI && Input.GetMouseButton(0);
                if ((shootMouse || shootKey) && _cool <= 0f)
                    Fire();

                bool swapKey = Input.GetKeyDown(KeyCode.Tab)
                    || Input.GetKeyDown(KeyCode.LeftShift)
                    || Input.GetKeyDown(KeyCode.RightShift)
                    || Input.GetKeyDown(KeyCode.E)
                    || Input.GetKeyDown(KeyCode.Q);
                bool swapMouse = !overUI && Input.GetMouseButtonDown(1);
                if (swapMouse || swapKey)
                    Swap();
            }
        }

        void Fire()
        {
            float actualRad = (_bodyAngleDeg + 90f) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(actualRad), Mathf.Sin(actualRad));
            Vector2 origin = (Vector2)transform.position + dir * OrbitR;
            game.Fire(origin, dir, _current);

            _current = _nextColor;
            _nextColor = game.PickShooterColor(_current);
            _recoil = 0.11f;
            _reloadScale = 0f;
            _nextScale = 0.25f;
            RefreshBallColors();
            _cool = Cooldown;
        }

        void Swap()
        {
            int t = _current;
            _current = _nextColor;
            _nextColor = t;
            _reloadScale = 0.25f;
            _nextScale = 0.25f;
            RefreshBallColors();
            game.PlaySwap();
            _cool = Mathf.Max(_cool, 0.06f);
        }
    }
}
