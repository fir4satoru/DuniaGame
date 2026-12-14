using UnityEngine;

namespace TikiBallZone
{
    /// <summary>Satu bola pada rantai dengan interpolasi posisi & animasi pecah yang halus.</summary>
    public class ChainBall : MonoBehaviour
    {
        public int color;
        public float distance;
        public float visualDistance;
        public SpriteRenderer sr;
        public Sprite glowSprite;
        public GameObject popBurstPrefab;

        Vector3 _baseScale;
        Vector2 _impactOffset;
        float _spawnT;
        bool _popping;
        float _popT;

        public void Setup(SpriteRenderer renderer, int colorIndex, float d, float diameter, Vector2 impactOffset = default)
        {
            sr = renderer;
            color = colorIndex;
            distance = d;
            visualDistance = d;
            _baseScale = Vector3.one * diameter;
            _impactOffset = impactOffset;
            _spawnT = impactOffset.sqrMagnitude > 0.0001f ? 0.6f : 0f;
            transform.localScale = _baseScale * (_spawnT > 0f ? 0.85f : 0.25f);
        }

        public void SyncVisual(TrackPath path, float dt)
        {
            if (_popping || path == null) return;

            float blend = 1f - Mathf.Exp(-24f * dt);
            visualDistance = Mathf.Lerp(visualDistance, distance, blend);
            _impactOffset = Vector2.Lerp(_impactOffset, Vector2.zero, 1f - Mathf.Exp(-22f * dt));

            Vector2 p = path.Pos(visualDistance) + _impactOffset;
            transform.position = new Vector3(p.x, p.y, 0f);

            if (_spawnT < 1f)
            {
                _spawnT = Mathf.Min(1f, _spawnT + dt / 0.14f);
                float ease = 1f - Mathf.Pow(1f - _spawnT, 3f);
                transform.localScale = _baseScale * Mathf.Lerp(0.25f, 1f, ease);
            }
        }

        /// <summary>Animasi pecah halus + efek partikel percikan warna.</summary>
        public void Poof()
        {
            if (_popping) return;
            _popping = true;
            _popT = 0f;
            PopBurst.Spawn(transform.position, ZumaArt.BallColors[Mathf.Clamp(color, 0, ZumaArt.BallColors.Length - 1)], glowSprite, popBurstPrefab);
        }

        void Update()
        {
            if (!_popping) return;
            _popT += Time.deltaTime / 0.22f;
            float k = Mathf.Clamp01(_popT);
            float bounce = 1f + 0.55f * Mathf.Sin(k * Mathf.PI);
            transform.localScale = _baseScale * Mathf.Max(0f, (1f - k * 0.90f) * bounce);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f - k;
                sr.color = c;
            }
            if (_popT >= 1f) Destroy(gameObject);
        }
    }
}
