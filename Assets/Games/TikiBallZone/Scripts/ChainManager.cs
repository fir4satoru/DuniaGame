using System.Collections.Generic;
using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Mengelola rantai bola, spawn tanpa henti (tanpa level), sisip tembakan, dan kombo cocok-3+.
    /// </summary>
    public class ChainManager : MonoBehaviour
    {
        [Header("Assets (Prefabs & Sprites)")]
        public GameObject chainBallPrefab;
        public GameObject popBurstPrefab;
        public Sprite ballSprite;
        public Sprite ringSprite;
        public Sprite glowSprite;

        [Header("Kecepatan & Spawn")]
        public float baseSpeed = 0.54f;
        public float maxSpeed = 0.94f;
        public float closeSpeed = 3.6f;
        public float shotSpeed = 27f;
        public int initialBalls = 16;

        class Shot
        {
            public GameObject go;
            public Vector2 pos;
            public Vector2 vel;
            public int color;
        }

        GameManager _game;
        Transform _world;
        TrackPath _path;
        readonly List<ChainBall> _chain = new List<ChainBall>();
        readonly List<Shot> _shots = new List<Shot>();
        float _spawnTimer;

        public void Init(GameManager gm, Transform world, TrackPath path)
        {
            _game = gm;
            _world = world;
            _path = path;
        }

        int ActiveColors
        {
            get { return _game != null && _game.Score >= 600 ? 5 : 4; }
        }

        float CurrentSpeed
        {
            get
            {
                float t = _game != null ? Mathf.Clamp01(_game.Score / 5000f) : 0f;
                return Mathf.Lerp(baseSpeed, maxSpeed, t);
            }
        }

        float CurrentSpawnInterval
        {
            get
            {
                float t = _game != null ? Mathf.Clamp01(_game.Score / 5000f) : 0f;
                return Mathf.Lerp(0.48f, 0.30f, t);
            }
        }

        public void ResetChain(int count, float headDistance)
        {
            ClearAll();
            int colors = ActiveColors;
            for (int i = 0; i < count; i++)
                AddBall(headDistance - i * GameManager.BallD, RandomColor(colors));
            _spawnTimer = 0.45f;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _chain.Count; i++)
                if (_chain[i] != null) Destroy(_chain[i].gameObject);
            _chain.Clear();

            for (int i = 0; i < _shots.Count; i++)
                if (_shots[i].go != null) Destroy(_shots[i].go);
            _shots.Clear();
        }

        public void Tick(float dt, bool activePlay)
        {
            if (activePlay)
                UpdateChain(dt);
            UpdateShots(dt, activePlay);
        }

        void UpdateChain(float dt)
        {
            float v = CurrentSpeed * dt;
            for (int i = 0; i < _chain.Count; i++)
                _chain[i].distance += v;

            if (_chain.Count > 0)
            {
                if (_chain[0].distance < 0f) _chain[0].distance = 0f;

                for (int i = 0; i < _chain.Count - 1; i++)
                {
                    float minD = _chain[i].distance + GameManager.BallD;
                    if (_chain[i + 1].distance < minD) _chain[i + 1].distance = minD;
                }

                // Tutup celah setelah bola pecah
                for (int i = 0; i < _chain.Count - 1; i++)
                {
                    float gap = _chain[i + 1].distance - _chain[i].distance;
                    if (gap > GameManager.BallD)
                        _chain[i].distance += Mathf.Min(gap - GameManager.BallD, closeSpeed * dt);
                }
            }

            SpawnEndless(dt);

            if (_chain.Count > 0 && _chain[_chain.Count - 1].distance >= _path.Length - 0.02f)
            {
                _game.OnChainReachedHole();
                return;
            }

            for (int i = 0; i < _chain.Count; i++)
                if (_chain[i] != null) _chain[i].SyncVisual(_path, dt);

            if (_chain.Count == 0)
                _game.OnWaveCleared();
        }

        void SpawnEndless(float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;

            float d = _chain.Count > 0 ? _chain[0].distance - GameManager.BallD : 0f;
            if (d < 0.01f)
            {
                _spawnTimer = 0.06f;
                return;
            }

            AddBall(d, RandomColor(ActiveColors));
            _spawnTimer = CurrentSpawnInterval;
        }

        ChainBall AddBall(float d, int color, Vector2 impactOffset = default)
        {
            GameObject go;
            SpriteRenderer sr;
            ChainBall ball;
            if (chainBallPrefab != null)
            {
                go = Instantiate(chainBallPrefab, _world);
                go.name = "ball";
                sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ballSprite != null ? ballSprite : ZumaArt.Ball;
                sr.color = ZumaArt.BallColors[Mathf.Clamp(color, 0, ZumaArt.BallColors.Length - 1)];
                sr.sortingOrder = 12;

                Transform rimT = go.transform.Find("rim");
                SpriteRenderer rim = rimT != null ? rimT.GetComponent<SpriteRenderer>() : null;
                if (rim == null)
                    rim = ZumaArt.NewSprite(go.transform, "rim", ringSprite != null ? ringSprite : ZumaArt.Ring, new Color(1f, 0.82f, 0.34f, 1f), 11);
                else if (ringSprite != null)
                    rim.sprite = ringSprite;
                rim.sortingOrder = 11;
                rim.color = new Color(1f, 0.82f, 0.34f, 1f);
                rim.transform.localScale = Vector3.one * 1.09f;

                ball = go.GetComponent<ChainBall>();
                if (ball == null) ball = go.AddComponent<ChainBall>();
            }
            else
            {
                sr = ZumaArt.NewBall(_world, "ball", color, 12, ballSprite, ringSprite);
                go = sr.gameObject;
                ball = go.AddComponent<ChainBall>();
            }

            ball.glowSprite = glowSprite != null ? glowSprite : ZumaArt.Glow;
            ball.popBurstPrefab = popBurstPrefab;
            ball.Setup(sr, color, d, GameManager.BallD, impactOffset);

            int i = 0;
            while (i < _chain.Count && _chain[i].distance <= d) i++;
            _chain.Insert(i, ball);

            Vector2 p = _path.Pos(d) + impactOffset;
            go.transform.position = new Vector3(p.x, p.y, 0f);
            return ball;
        }

        void InsertBallAt(float d, int color, Vector2 shotPos)
        {
            d = Mathf.Clamp(d, 0.01f, _path.Length - 0.01f);
            Vector2 offset = shotPos - _path.Pos(d);
            if (offset.magnitude > GameManager.BallD)
                offset = offset.normalized * GameManager.BallD;

            ChainBall ball = AddBall(d, color, offset);
            int idx = _chain.IndexOf(ball);

            for (int i = idx; i < _chain.Count - 1; i++)
                if (_chain[i + 1].distance < _chain[i].distance + GameManager.BallD)
                    _chain[i + 1].distance = _chain[i].distance + GameManager.BallD;

            for (int i = idx; i > 0; i--)
                if (_chain[i - 1].distance > _chain[i].distance - GameManager.BallD)
                    _chain[i - 1].distance = _chain[i].distance - GameManager.BallD;

            if (_chain[0].distance < 0f)
            {
                float shift = -_chain[0].distance;
                for (int i = 0; i < _chain.Count; i++) _chain[i].distance += shift;
            }

            ResolveMatches(idx);
        }

        void ResolveMatches(int start)
        {
            int combo = 1;
            int idx = start;

            while (true)
            {
                if (_chain.Count < 3) return;
                idx = Mathf.Clamp(idx, 0, _chain.Count - 1);

                int c = _chain[idx].color;
                int lo = idx;
                int hi = idx;
                while (lo > 0 && _chain[lo - 1].color == c) lo--;
                while (hi < _chain.Count - 1 && _chain[hi + 1].color == c) hi++;

                int run = hi - lo + 1;
                if (run < 3) return;

                Vector3 midPos = _chain[(lo + hi) / 2].transform.position;

                for (int i = lo; i <= hi; i++)
                    if (_chain[i] != null) _chain[i].Poof();

                int gained = run * 10 * combo;
                _game.AddScore(gained);
                if (_game.audioManager != null) _game.audioManager.Pop(combo);

                string label = combo > 1 ? ("+" + gained + "  x" + combo + "!") : ("+" + gained);
                Color popCol = combo > 1 ? new Color(1f, 0.88f, 0.30f) : Color.white;
                FloatingPopup.Spawn(midPos, label, popCol, combo > 1 ? 0.068f : 0.054f, 0.80f);

                _chain.RemoveRange(lo, hi - lo + 1);
                combo = Mathf.Min(combo * 2, 8);
                idx = lo - 1;
            }
        }

        public void SpawnShot(Vector2 origin, Vector2 dir, int color)
        {
            var sr = ZumaArt.NewBall(_world, "shot", color, 14, ballSprite, ringSprite);
            var go = sr.gameObject;
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            go.transform.localScale = Vector3.one * GameManager.BallD;

            _shots.Add(new Shot
            {
                go = go,
                pos = origin,
                vel = dir.normalized * shotSpeed,
                color = color
            });
        }

        void UpdateShots(float dt, bool activePlay)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot s = _shots[i];
                s.pos += s.vel * dt;
                if (s.go != null)
                    s.go.transform.position = new Vector3(s.pos.x, s.pos.y, 0f);

                bool dead = s.pos.x < -12f || s.pos.x > 12f || s.pos.y < -7f || s.pos.y > 7f;
                int hitIndex = -1;

                if (!dead && activePlay)
                {
                    float rr = GameManager.BallD * GameManager.BallD * 0.85f;
                    for (int k = 0; k < _chain.Count; k++)
                    {
                        ChainBall b = _chain[k];
                        if (b == null) continue;
                        float dx = b.transform.position.x - s.pos.x;
                        float dy = b.transform.position.y - s.pos.y;
                        if (dx * dx + dy * dy <= rr)
                        {
                            hitIndex = k;
                            break;
                        }
                    }
                }

                if (hitIndex >= 0)
                {
                    ChainBall b = _chain[hitIndex];
                    Vector2 dir = _path.Dir(b.distance);
                    float off = Vector2.Dot(s.pos - _path.Pos(b.distance), dir);
                    off = Mathf.Clamp(off, -GameManager.BallD * 0.48f, GameManager.BallD * 0.48f);
                    float target = b.distance + off;
                    int color = s.color;
                    Vector2 hitPos = s.pos;
                    dead = true;
                    InsertBallAt(target, color, hitPos);
                }

                if (dead)
                {
                    if (s.go != null) Destroy(s.go);
                    _shots.RemoveAt(i);
                }
            }
        }

        public int PickShooterColor(int excludeColor = -1)
        {
            var found = new List<int>(5);
            for (int i = 0; i < _chain.Count; i++)
            {
                if (_chain[i] == null) continue;
                int c = _chain[i].color;
                if (!found.Contains(c)) found.Add(c);
            }
            if (found.Count == 0)
            {
                int fallback = RandomColor(ActiveColors);
                if (fallback == excludeColor) fallback = (fallback + 1) % ActiveColors;
                return fallback;
            }
            if (excludeColor >= 0 && found.Count > 1)
                found.Remove(excludeColor);
            return found[Random.Range(0, found.Count)];
        }

        static int RandomColor(int colors)
        {
            return Random.Range(0, Mathf.Clamp(colors, 2, ZumaArt.BallColors.Length));
        }
    }
}
