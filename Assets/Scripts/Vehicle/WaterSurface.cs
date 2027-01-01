using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Tanktaki su damlalarını tek parça sıvı gibi çizer. Fizik aynı kalır, yalnızca görünüm değişir:
    /// 1) Her damla, tankın içindeki ızgaraya "su yoğunluğu" yazar (metaball).
    /// 2) Yoğunluğun eşiği geçtiği yerler marching squares yöntemiyle yüzeye dönüştürülür.
    /// 3) Yukarı bakan kenarlara açık renkli bir parıltı çizgisi eklenir.
    /// Tanktan sıçrayan damlalar kendi görseliyle görünmeye devam eder.
    /// </summary>
    public class WaterSurface : MonoBehaviour
    {
        const float Cell = 0.06f; // ızgara aralığı
        const float Radius = 0.21f; // bir damlanın etki alanı
        const float Threshold = 0.32f; // bu yoğunluğun üstü su sayılır
        const float RimWidth = 0.07f;
        const float OverTank = 0.35f; // tank ağzının üstünde çizilen pay

        // Dipteki ve yüzeydeki su rengi, yüzeydeki parıltı
        static readonly Color Deep = new Color(0.03f, 0.36f, 0.80f, 0.97f);
        static readonly Color Light = new Color(0.16f, 0.62f, 0.96f, 0.96f);
        static readonly Color RimOuter = new Color(0.93f, 0.99f, 1f, 0.95f);
        static readonly Color RimInner = new Color(0.80f, 0.95f, 1f, 0f);

        // SUYUN BİLGİLERİ
        // Bu kısımdaki değişkenler damlaları ve ızgarayı tutar
        Rigidbody2D[] _drops;
        SpriteRenderer[] _sprites;
        bool[] _lost;
        Vector2 _min, _size; // Tankın köşesi ve boyu
        float _fullHeight;
        int _nx, _ny; // Izgaradaki kare sayısı
        float[] _target, _field; // Her noktanın su yoğunluğu
        Mesh _mesh;

        // ÇİZİM LİSTELERİ
        // Her karede yeniden doldurulur, yeni liste açılmaz
        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _tris = new List<int>();
        readonly List<Vector2> _rim = new List<Vector2>();
        readonly Vector2[] _corner = new Vector2[4];
        readonly float[] _value = new float[4];
        readonly Vector2[] _poly = new Vector2[8];
        readonly Vector2[] _cross = new Vector2[4];
        readonly bool[] _isExit = new bool[4];

        // Su yüzeyini oluşturur ve tanka bağlar
        public static WaterSurface Create(Transform chassis, Material material, int order, Vector2 min, Vector2 max,
            Rigidbody2D[] drops, SpriteRenderer[] sprites, bool[] lost)
        {
            var go = new GameObject("SuYuzeyi", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(chassis, false);
            var w = go.AddComponent<WaterSurface>();
            w._drops = drops;
            w._sprites = sprites;
            w._lost = lost;
            w._min = min;
            w._size = new Vector2(max.x - min.x, max.y - min.y + OverTank);
            w._fullHeight = max.y - min.y;
            w._nx = Mathf.CeilToInt(w._size.x / Cell);
            w._ny = Mathf.CeilToInt(w._size.y / Cell);
            w._target = new float[(w._nx + 1) * (w._ny + 1)];
            w._field = new float[w._target.Length];
            w._mesh = new Mesh { name = "Su" };
            w._mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = w._mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            return w;
        }

        // Oluşturulan şekli bellekten siler
        void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }

        // Izgara noktasının tank içindeki yeri
        Vector2 Node(int x, int y) => new Vector2(_min.x + _size.x * x / _nx, _min.y + _size.y * y / _ny);

        // Damlalar hareket ettikten sonra suyu yeniden çizer
        void LateUpdate()
        {
            if (_drops == null)
                return;
            WriteDensity();
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 35f); // titremeyi yumuşatır
            for (int i = 0; i < _field.Length; i++)
                _field[i] = Mathf.Lerp(_field[i], _target[i], blend);
            BuildMesh();
        }

        // Her damla çevresindeki noktalara yoğunluk ekler
        void WriteDensity()
        {
            System.Array.Clear(_target, 0, _target.Length);
            float cw = _size.x / _nx, ch = _size.y / _ny;
            for (int i = 0; i < _drops.Length; i++)
            {
                if (_drops[i] == null)
                    continue;
                Vector2 p = (Vector2)transform.InverseTransformPoint(_drops[i].transform.position) - _min;
                // Damla tankın içinde mi
                bool inTank = !_lost[i] && p.x > -0.04f && p.x < _size.x + 0.04f && p.y > -0.1f && p.y < _size.y - 0.05f;
                if (_sprites[i] != null)
                    _sprites[i].enabled = !inTank;
                if (!inTank)
                    continue;

                int x0 = Mathf.Max(0, Mathf.CeilToInt((p.x - Radius) / cw)),
                    x1 = Mathf.Min(_nx, Mathf.FloorToInt((p.x + Radius) / cw));
                int y0 = Mathf.Max(0, Mathf.CeilToInt((p.y - Radius) / ch)),
                    y1 = Mathf.Min(_ny, Mathf.FloorToInt((p.y + Radius) / ch));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x * cw - p.x, dy = y * ch - p.y;
                        float k = 1f - (dx * dx + dy * dy) / (Radius * Radius);
                        if (k > 0f)
                            _target[y * (_nx + 1) + x] += k * k;
                    }
            }
        }

        // Yoğunluğu yüksek kareleri su olarak çizer
        void BuildMesh()
        {
            _verts.Clear();
            _colors.Clear();
            _tris.Clear();
            _rim.Clear();
            int row = _nx + 1;
            for (int y = 0; y < _ny; y++)
                for (int x = 0; x < _nx; x++)
                {
                    _value[0] = _field[y * row + x];
                    _value[1] = _field[y * row + x + 1];
                    _value[2] = _field[(y + 1) * row + x + 1];
                    _value[3] = _field[(y + 1) * row + x];
                    if (_value[0] <= Threshold && _value[1] <= Threshold && _value[2] <= Threshold && _value[3] <= Threshold)
                        continue;
                    _corner[0] = Node(x, y);
                    _corner[1] = Node(x + 1, y);
                    _corner[2] = Node(x + 1, y + 1);
                    _corner[3] = Node(x, y + 1);
                    AddCell();
                }

            // Yüzey parıltısı en üste çizilir
            Vector2 up = transform.InverseTransformDirection(Vector3.up);
            for (int i = 0; i < _rim.Count; i += 2)
            {
                Vector2 a = _rim[i], b = _rim[i + 1], d = b - a;
                if (d.sqrMagnitude < 1e-7f)
                    continue;
                Vector2 n = new Vector2(d.y, -d.x).normalized; // suyun dışına bakar
                float facing = Vector2.Dot(n, up);
                if (facing < 0.15f)
                    continue;
                Color outer = RimOuter;
                outer.a *= Mathf.Clamp01(facing * 1.4f);
                int s = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(b - n * RimWidth);
                _verts.Add(a - n * RimWidth);
                _colors.Add(outer);
                _colors.Add(outer);
                _colors.Add(RimInner);
                _colors.Add(RimInner);
                Tri(s, s + 1, s + 2);
                Tri(s, s + 2, s + 3);
            }

            _mesh.Clear();
            _mesh.SetVertices(_verts);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_tris, 0, false);
            _mesh.bounds = new Bounds(_min + _size * 0.5f, new Vector3(_size.x + 1f, _size.y + 1f, 1f));
        }

        /// <summary>Izgaranın bir karesinde su olan bölgeyi çokgen olarak ekler.</summary>
        void AddCell()
        {
            int n = 0, crossings = 0;
            for (int k = 0; k < 4; k++)
            {
                int j = (k + 1) & 3;
                bool a = _value[k] > Threshold, b = _value[j] > Threshold;
                if (a)
                    _poly[n++] = _corner[k];
                if (a == b)
                    continue;
                Vector2 p = Vector2.Lerp(_corner[k], _corner[j], (Threshold - _value[k]) / (_value[j] - _value[k]));
                _poly[n++] = p;
                _cross[crossings] = p;
                _isExit[crossings++] = a;
            }
            int s = _verts.Count;
            for (int i = 0; i < n; i++)
            {
                _verts.Add(_poly[i]);
                _colors.Add(Color.Lerp(Deep, Light, (_poly[i].y - _min.y) / _fullHeight));
            }
            for (int i = 2; i < n; i++)
                Tri(s, s + i - 1, s + i);

            // Sudan çıkılan noktadan suya girilen noktaya giden kenar, suyun yüzeyidir
            for (int i = 0; i < crossings; i++)
                if (_isExit[i])
                {
                    _rim.Add(_cross[i]);
                    _rim.Add(_cross[(i + 1) % crossings]);
                }
        }

        // Çizime bir üçgen ekler
        void Tri(int a, int b, int c)
        {
            _tris.Add(a);
            _tris.Add(b);
            _tris.Add(c);
        }
    }
}
