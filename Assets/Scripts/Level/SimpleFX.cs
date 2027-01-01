using System.Collections.Generic;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Hafif, havuzlanmış sprite efektleri (toz bulutu, su sıçraması, parıltı).
    /// ParticleSystem kullanmadan WebGL'de düşük maliyetli geri bildirim sağlar.
    /// </summary>
    public class SimpleFX : MonoBehaviour
    {
        public static SimpleFX Instance { get; private set; }

        public Sprite dustSprite;
        public Sprite splashSprite;
        public Sprite sparkleSprite;

        // Tek bir efekt parçası
        class P
        {
            public Transform t;
            public SpriteRenderer sr;
            public Vector2 vel;
            public float life, maxLife, startScale, endScale, gravity, spin;
            public Color color;
        }

        readonly List<P> _active = new List<P>(); // Ekrandaki parçalar
        readonly Stack<P> _pool = new Stack<P>(); // Yeniden kullanılmayı bekleyenler

        void Awake()
        {
            Instance = this;
        }

        // Bekleyen parça varsa onu, yoksa yenisini verir
        P Get()
        {
            P p;
            if (_pool.Count > 0)
                p = _pool.Pop();
            else
            {
                var go = new GameObject("fx");
                go.transform.SetParent(transform, false);
                p = new P { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
                p.sr.sortingOrder = 12;
            }
            p.t.gameObject.SetActive(true);
            _active.Add(p);
            return p;
        }

        // Verilen yerden bir parça fırlatır
        void Emit(Sprite s, Vector2 pos, Vector2 vel, Color c, float life, float s0, float s1, float gravity, float spin = 0f)
        {
            if (s == null)
                return;
            var p = Get();
            p.sr.sprite = s;
            p.t.position = new Vector3(pos.x, pos.y, 0f);
            p.t.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            p.vel = vel;
            p.life = 0;
            p.maxLife = life;
            p.startScale = s0;
            p.endScale = s1;
            p.gravity = gravity;
            p.color = c;
            p.spin = spin;
            p.sr.color = c;
            p.t.localScale = Vector3.one * s0;
        }

        // Tekerlek tozu
        public void Dust(Vector2 pos, int count, Color color)
        {
            for (int i = 0; i < count; i++)
                Emit(dustSprite, pos + Random.insideUnitCircle * 0.2f,
                    new Vector2(Random.Range(-1.5f, 0.5f), Random.Range(0.3f, 1.4f)),
                    color, Random.Range(0.5f, 0.9f), Random.Range(0.35f, 0.6f), Random.Range(1.1f, 1.6f), -0.5f);
        }

        // Su sıçraması
        public void Splash(Vector2 pos, int count)
        {
            for (int i = 0; i < count; i++)
                Emit(splashSprite, pos, new Vector2(Random.Range(-2f, 2f), Random.Range(1.5f, 4f)),
                    new Color(0.6f, 0.88f, 1f, 1f), Random.Range(0.4f, 0.7f), Random.Range(0.18f, 0.26f), 0.05f, 9f,
                    Random.Range(-200f, 200f));
        }

        // Toplama parıltısı
        public void Sparkle(Vector2 pos, Color color, int count = 8)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                Emit(sparkleSprite != null ? sparkleSprite : dustSprite, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3f,
                    color, 0.45f, 0.3f, 0.05f, 0f);
            }
        }

        // Parçaları hareket ettirir, ömrü dolanı kenara alır
        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.life += dt;
                float k = p.life / p.maxLife;
                if (k >= 1f)
                {
                    p.t.gameObject.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Push(p);
                    continue;
                }
                p.vel.y -= p.gravity * dt;
                p.t.position += (Vector3)(p.vel * dt);
                p.t.Rotate(0, 0, p.spin * dt);
                p.t.localScale = Vector3.one * Mathf.Lerp(p.startScale, p.endScale, k);
                var c = p.color;
                c.a *= 1f - k * k;
                p.sr.color = c;
            }
        }
    }
}
