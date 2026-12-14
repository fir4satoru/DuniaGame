using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Jalur bola spiral squircle dengan garis track halus (LineRenderer bertingkat).
    /// </summary>
    public class TrackPath
    {
        public readonly Vector2[] Points;
        public readonly Vector2[] Dirs;
        public readonly float Step;

        public float Length { get { return (Points.Length - 1) * Step; } }
        public Vector2 End { get { return Points[Points.Length - 1]; } }

        TrackPath(Vector2[] points, Vector2[] dirs, float step)
        {
            Points = points;
            Dirs = dirs;
            Step = step;
        }

        public Vector2 Pos(float d)
        {
            if (Points.Length == 1) return Points[0];
            float f = Mathf.Clamp(d / Step, 0f, Points.Length - 1.001f);
            int i = (int)f;
            return Vector2.Lerp(Points[i], Points[i + 1], f - i);
        }

        public Vector2 Dir(float d)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(d / Step), 0, Points.Length - 1);
            return Dirs[i];
        }

        public static TrackPath Create(float width, float height, float leadIn)
        {
            int n = 1600;
            float a0 = 205f * Mathf.Deg2Rad;
            float span = 4.5f * Mathf.PI;
            float ax = 8.0f;
            float ay = 4.5f;
            float power = 2f / 3.2f;
            var raw = new Vector2[n + 1];

            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                float ang = a0 - span * t;
                float rr = Mathf.Lerp(1f, 0.22f, t);
                float cs = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                raw[i] = new Vector2(
                    ax * rr * Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), power),
                    ay * rr * Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), power));
            }

            Vector2 mn = raw[0];
            Vector2 mx = raw[0];
            for (int i = 1; i <= n; i++)
            {
                mn = Vector2.Min(mn, raw[i]);
                mx = Vector2.Max(mx, raw[i]);
            }
            float sx = width / Mathf.Max(0.001f, mx.x - mn.x);
            float sy = height / Mathf.Max(0.001f, mx.y - mn.y);
            Vector2 mid = (mn + mx) * 0.5f;
            for (int i = 0; i <= n; i++)
                raw[i] = new Vector2((raw[i].x - mid.x) * sx, (raw[i].y - mid.y) * sy);

            Vector2 back = (raw[0] - raw[1]).normalized;
            float leadStep = 0.06f;
            int lead = Mathf.CeilToInt(leadIn / leadStep);
            var poly = new Vector2[lead + n + 1];
            for (int i = 0; i < lead; i++)
                poly[i] = raw[0] + back * (leadStep * (lead - i));
            for (int i = 0; i <= n; i++)
                poly[lead + i] = raw[i];

            var cum = new float[poly.Length];
            for (int i = 1; i < poly.Length; i++)
                cum[i] = cum[i - 1] + Vector2.Distance(poly[i - 1], poly[i]);
            float total = cum[cum.Length - 1];

            int count = Mathf.Max(2, Mathf.FloorToInt(total / 0.06f) + 1);
            var pts = new Vector2[count];
            int j = 0;
            for (int k = 0; k < count; k++)
            {
                float d = k * 0.06f;
                while (j < cum.Length - 2 && cum[j + 1] < d) j++;
                float seg = Mathf.Max(1e-6f, cum[j + 1] - cum[j]);
                float f = Mathf.Clamp01((d - cum[j]) / seg);
                pts[k] = Vector2.Lerp(poly[j], poly[j + 1], f);
            }

            var dirs = new Vector2[count];
            for (int k = 0; k < count; k++)
            {
                Vector2 a = pts[Mathf.Max(0, k - 1)];
                Vector2 b = pts[Mathf.Min(count - 1, k + 1)];
                Vector2 v = b - a;
                dirs[k] = v.sqrMagnitude < 1e-8f ? Vector2.up : v.normalized;
            }

            return new TrackPath(pts, dirs, 0.06f);
        }

        /// <summary>Bangun atau perbarui visual jalur pada parent Track di Hierarchy.</summary>
        public void BuildVisual(Transform trackRoot, Material trackMat = null)
        {
            Material mat = trackMat != null ? trackMat : ZumaArt.TrackMaterial;
            ApplyLine(trackRoot, "TrackShadow", 0.98f, new Color(0.03f, 0.04f, 0.035f, 0.48f), 0, mat);
            ApplyLine(trackRoot, "TrackBorder", 0.84f, new Color(0.085f, 0.095f, 0.085f, 1f), 1, mat);
            ApplyLine(trackRoot, "TrackFill", 0.66f, new Color(0.205f, 0.240f, 0.210f, 1f), 2, mat);
            ApplyLine(trackRoot, "TrackInner", 0.28f, new Color(0.320f, 0.365f, 0.315f, 0.90f), 3, mat);
        }

        void ApplyLine(Transform parent, string name, float width, Color color, int order, Material mat)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);

            var lr = go.GetComponent<LineRenderer>();
            if (lr == null) lr = go.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.positionCount = Points.Length;
            var arr = new Vector3[Points.Length];
            for (int i = 0; i < Points.Length; i++)
                arr[i] = new Vector3(Points[i].x, Points[i].y, 0f);
            lr.SetPositions(arr);
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 12;
            lr.numCornerVertices = 8;
            lr.sharedMaterial = mat;
            lr.startColor = color;
            lr.endColor = color;
            lr.sortingOrder = order;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
        }
    }
}
