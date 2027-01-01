using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Kasadaki su. Su, her biri kendi Rigidbody2D'sine sahip küçük "damla" parçacıklarıyla simüle edilir:
    /// yokuşta geriye, frende öne yığılır ve aracın ağırlık merkezini değiştirir; sert sarsıntıda tanktan taşar.
    /// Tank iç hacminin dışına çıkıp geri dönmeyen damlalar "kaybedilmiş" sayılır.
    /// </summary>
    public class WaterTank : MonoBehaviour
    {
        public Rigidbody2D chassis;
        public Transform dropsRoot;
        public Sprite dropSprite;
        public PhysicsMaterial2D waterMaterial;

        [Header("Su Parçacıkları")]
        public int dropCount = 60; // Tanktaki damla sayısı
        public float dropRadius = 0.075f; // Damlanın çarpışma yarıçapı
        public float dropMass = 0.02f; // Damlanın ağırlığı
        public float visualSize = 0.34f; // Damlanın ekrandaki boyu
        public Color waterColor = new Color(0.55f, 0.85f, 1f, 0.92f);

        [Header("Tank İç Hacmi (gövde yerel koordinatı)")]
        public Vector2 interiorMin = new Vector2(-1.37f, 0.12f); // Tankın içinin sol alt ve sağ üst köşesi
        public Vector2 interiorMax = new Vector2(0.43f, 1.02f);
        public float lostDelay = 0.35f; // Dışarıda bu kadar kalan damla kaybolmuş sayılır

        public int Remaining { get; private set; } // Tankta kalan damla sayısı
        public float Water01 => dropCount > 0 ? (float)Remaining / dropCount : 0f; // Kalan suyun oranı, 0 ile 1 arası
        public event System.Action<Vector2> DropLost; // Damla kaybolunca haber verir

        Rigidbody2D[] _rbs;
        SpriteRenderer[] _srs;
        float[] _outTime;
        bool[] _lost;
        float[] _fade;
        float _lastSplash, _lastSlosh;
        Vector2 _prevChassisVel;
        WaterSurface _surface;

        // TANKI DOLDURMA
        // Bu kısımdaki kodlar damlaları oluşturur ve siler
        // Damlaları tankın içine sıra sıra dizer
        public void Fill()
        {
            Clear();
            _rbs = new Rigidbody2D[dropCount];
            _srs = new SpriteRenderer[dropCount];
            _outTime = new float[dropCount];
            _lost = new bool[dropCount];
            _fade = new float[dropCount];

            float r = dropRadius;
            int k = 0;
            for (int row = 0; k < dropCount && row < 40; row++)
            {
                float y = interiorMin.y + r + 0.005f + row * r * 1.75f;
                for (float x = interiorMin.x + r + 0.01f + (row % 2) * r; x < interiorMax.x - r - 0.01f && k < dropCount;
                    x += 2f * r + 0.004f)
                {
                    Vector2 world = chassis.transform.TransformPoint(new Vector3(x, y, 0f));
                    _rbs[k] = MakeDrop(k, world);
                    k++;
                }
            }
            Remaining = dropCount;
            if (k > 0 && _srs[0] != null)
                _surface = WaterSurface.Create(chassis.transform, _srs[0].sharedMaterial, 6, interiorMin, interiorMax, _rbs,
                    _srs, _lost);
        }

        // Kendi ağırlığı ve çarpışması olan tek bir damla
        Rigidbody2D MakeDrop(int i, Vector2 pos)
        {
            var go = new GameObject("SuDamlasi_" + i);
            go.transform.SetParent(dropsRoot != null ? dropsRoot : transform, false);
            go.transform.position = pos;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = dropMass;
            rb.linearDamping = 0.1f;
            rb.angularDamping = 0.5f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.linearVelocity = chassis.linearVelocity;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = dropRadius;
            col.sharedMaterial = waterMaterial;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dropSprite;
            sr.sortingOrder = 6;
            sr.color = waterColor;
            if (dropSprite != null)
            {
                float s = visualSize / dropSprite.bounds.size.x;
                go.transform.localScale = new Vector3(s, s, 1f);
                // ölçek collider'ı da büyütür; dünya yarıçapını korumak için telafi et
                col.radius = dropRadius / s;
            }
            _srs[i] = sr;
            return rb;
        }

        // Eski damlaları ve su yüzeyini kaldırır
        public void Clear()
        {
            if (_surface != null)
                Destroy(_surface.gameObject);
            if (dropsRoot == null)
                return;
            for (int i = dropsRoot.childCount - 1; i >= 0; i--)
                Destroy(dropsRoot.GetChild(i).gameObject);
        }

        // TAŞMA
        // Bu kısımdaki kod hangi damlaların tankta kaldığını sayar
        void FixedUpdate()
        {
            if (_rbs == null || chassis == null)
                return;
            Transform ct = chassis.transform;
            int alive = 0;
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < _rbs.Length; i++)
            {
                if (_rbs[i] == null)
                    continue;
                if (_lost[i])
                    continue;
                Vector2 lp = ct.InverseTransformPoint(_rbs[i].position);
                bool inside = lp.x > interiorMin.x - 0.25f && lp.x < interiorMax.x + 0.25f &&
                    lp.y > interiorMin.y - 0.25f && lp.y < interiorMax.y + 0.55f;
                if (!inside)
                {
                    _outTime[i] += dt;
                    if (_outTime[i] > lostDelay)
                    {
                        Lose(i);
                        continue;
                    }
                }
                else
                    _outTime[i] = 0f;
                alive++;
            }
            Remaining = alive;

            // Ani hız değişiminde çalkalanma sesi
            Vector2 v = chassis.linearVelocity;
            float jerk = (v - _prevChassisVel).magnitude / dt;
            _prevChassisVel = v;
            if (jerk > 18f && Time.time - _lastSlosh > 0.45f && Remaining > 0)
            {
                _lastSlosh = Time.time;
                var am = AudioManager.Instance;
                if (am != null)
                    am.Play(am.slosh, Mathf.Clamp01(jerk / 60f) * Water01, Random.Range(0.9f, 1.1f));
            }
        }

        // Damlayı kayıp sayar, ses ve sıçrama çıkarır
        void Lose(int i)
        {
            _lost[i] = true;
            _fade[i] = 1f;
            Vector2 p = _rbs[i].position;
            DropLost?.Invoke(p);
            if (Time.time - _lastSplash > 0.12f)
            {
                _lastSplash = Time.time;
                var am = AudioManager.Instance;
                if (am != null)
                    am.Play(am.splash, 0.5f, Random.Range(0.9f, 1.2f));
                if (SimpleFX.Instance != null)
                    SimpleFX.Instance.Splash(p, 3);
            }
        }

        // Kayıp damlaları yavaşça soldurur
        void Update()
        {
            if (_rbs == null)
                return;
            for (int i = 0; i < _rbs.Length; i++)
            {
                if (!_lost[i] || _fade[i] <= 0f || _srs[i] == null)
                    continue;
                _fade[i] -= Time.deltaTime * 1.4f;
                var c = waterColor;
                c.a *= Mathf.Clamp01(_fade[i]);
                _srs[i].color = c;
                if (_fade[i] <= 0f)
                {
                    _rbs[i].gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Teslimat anında suyu "dondur" (sayım değişmesin).</summary>
        public void Freeze()
        {
            enabled = false;
        }
    }
}
