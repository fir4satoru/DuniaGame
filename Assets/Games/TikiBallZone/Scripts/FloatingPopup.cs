using UnityEngine;

namespace TikiBallZone
{
    /// <summary>Popup teks skor/combo melayang di dunia game saat bola pecah.</summary>
    public class FloatingPopup : MonoBehaviour
    {
        TextMesh _tm;
        Color _baseColor;
        float _t;
        float _duration;
        float _riseSpeed;

        public static void Spawn(Vector3 worldPos, string text, Color color, float size = 0.06f, float duration = 0.85f)
        {
            var go = new GameObject("ScorePopup");
            go.transform.position = worldPos + new Vector3(0f, 0.15f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = size;
            tm.fontSize = 48;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 55;

            var pop = go.AddComponent<FloatingPopup>();
            pop._tm = tm;
            pop._baseColor = color;
            pop._duration = duration;
            pop._riseSpeed = 1.05f;
        }

        void Update()
        {
            _t += Time.deltaTime / Mathf.Max(0.1f, _duration);
            transform.position += Vector3.up * (_riseSpeed * Time.deltaTime);
            _riseSpeed = Mathf.Lerp(_riseSpeed, 0.25f, Time.deltaTime * 4f);

            float popScale = _t < 0.2f
                ? Mathf.Lerp(0.6f, 1.12f, _t / 0.2f)
                : Mathf.Lerp(1.12f, 0.95f, (_t - 0.2f) / 0.8f);
            transform.localScale = Vector3.one * popScale;

            if (_tm != null)
            {
                Color c = _baseColor;
                c.a = _t < 0.55f ? 1f : Mathf.Clamp01(1f - (_t - 0.55f) / 0.45f);
                _tm.color = c;
            }

            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
