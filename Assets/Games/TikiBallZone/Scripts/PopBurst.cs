using UnityEngine;

namespace TikiBallZone
{
    /// <summary>Efek percikan partikel lembut saat bola pecah.</summary>
    public class PopBurst : MonoBehaviour
    {
        [Header("Assets")]
        public Sprite glowSprite;

        struct Spark
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 vel;
            public float size;
        }

        Spark[] _sparks;
        Color _color;
        float _t;

        public static void Spawn(Vector3 worldPos, Color color, Sprite glow = null, GameObject prefab = null)
        {
            GameObject go = prefab != null ? Instantiate(prefab, worldPos, Quaternion.identity) : new GameObject("PopBurst");
            if (prefab == null) go.transform.position = worldPos;
            var burst = go.GetComponent<PopBurst>();
            if (burst == null) burst = go.AddComponent<PopBurst>();
            if (glow != null) burst.glowSprite = glow;
            burst.Init(color);
        }

        void Init(Color color)
        {
            _color = color;
            Sprite spr = glowSprite != null ? glowSprite : ZumaArt.Glow;
            int count = 7;
            _sparks = new Spark[count];
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
                float spd = Random.Range(1.4f, 2.8f);
                var sr = ZumaArt.NewSprite(transform, "Spark" + i, spr, color, 20);
                float s = Random.Range(0.16f, 0.26f);
                sr.transform.localScale = Vector3.one * s;
                _sparks[i] = new Spark
                {
                    tr = sr.transform,
                    sr = sr,
                    vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd,
                    size = s
                };
            }
        }

        void Update()
        {
            _t += Time.deltaTime / 0.28f;
            float k = Mathf.Clamp01(_t);
            float drag = Mathf.Exp(-6f * Time.deltaTime);

            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].tr.localPosition += (Vector3)(_sparks[i].vel * Time.deltaTime);
                _sparks[i].vel *= drag;
                _sparks[i].tr.localScale = Vector3.one * (_sparks[i].size * (1f - k * 0.75f));
                Color c = _color;
                c.a = (1f - k) * 0.9f;
                _sparks[i].sr.color = c;
            }

            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
