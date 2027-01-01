using System.Collections;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Damla reklam panosu. Kamyonet önünden tankı en az %70 doluyken geçerse pano yanar
    /// ve marka bilinirliği kazanılır (dolu tank = iyi reklam).
    /// Pano, altındaki arazinin en yüksek noktasının üstüne yerleşir; iki direk ayrı ayrı kendi
    /// zemin yüksekliğine kadar uzatılır ve toprağa gömülür. Böylece eğimli arazide de havada kalmaz.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Billboard : MonoBehaviour
    {
        public SpriteRenderer face; // Panonun yüzü ve iki hâli: sönük, yanık
        public Sprite offSprite;
        public Sprite onSprite;

        [Header("Direkler")]
        public Transform postLeft;
        public Transform postRight;
        public float postOffset = 1.1f; // direklerin pano merkezine yatay uzaklığı
        public float boardHalfWidth = 1.6f;
        public float clearance = 1.6f; // pano alt kenarı ile en yüksek zemin arası
        public float burialDepth = 0.9f; // direğin toprağa gömülen kısmı (zemin dolgusu örter)

        public bool Passed { get; private set; } // Önünden geçildi mi
        public bool Lit { get; private set; } // Yandı mı

        /// <summary>Panonun görsel merkezi (efektler için).</summary>
        public Vector3 Center => face != null ? face.bounds.center : transform.position + Vector3.up * 0.85f;

        /// <summary>Panoyu verilen x konumunda araziye oturtur.</summary>
        public void Plant(TerrainGenerator terrain, float x)
        {
            onSprite = Loc.S(onSprite);
            if (face != null)
                face.sprite = Loc.S(face.sprite);
            if (terrain == null)
                return;
            float top = float.MinValue;
            for (float s = -boardHalfWidth; s <= boardHalfWidth + 0.001f; s += 0.2f)
                top = Mathf.Max(top, terrain.HeightAt(x + s));
            float boardBottom = top + clearance;
            transform.position = new Vector3(x, boardBottom, 0f);
            PlacePost(postLeft, terrain, x - postOffset, boardBottom);
            PlacePost(postRight, terrain, x + postOffset, boardBottom);
        }

        // Direği panodan toprağın içine kadar uzatır
        void PlacePost(Transform post, TerrainGenerator terrain, float px, float boardBottom)
        {
            if (post == null)
                return;
            float upper = boardBottom + 0.3f; // pano arkasında kalan uç
            float lower = terrain.HeightAt(px) - burialDepth; // zemine gömülü uç
            float len = Mathf.Max(0.5f, upper - lower);
            post.position = new Vector3(px, (upper + lower) * 0.5f, 0f);
            post.localScale = new Vector3(1f, len, 1f); // direk sprite'ı 1 birim boyunda
        }

        // Kamyonet ilk kez önünden geçince panoyu yakmayı dener
        void OnTriggerEnter2D(Collider2D other)
        {
            if (Passed)
                return;
            var lm = LevelManager.Instance;
            if (lm == null || lm.vehicle == null || other.attachedRigidbody != lm.vehicle.chassis)
                return;
            Passed = true;
            Lit = lm.OnBillboardPassed(this);
            if (Lit && face != null && onSprite != null)
            {
                face.sprite = onSprite;
                StartCoroutine(Punch());
            }
        }

        // Pano yanınca küçük bir zıplama yapar
        IEnumerator Punch()
        {
            var t = face.transform;
            Vector3 baseScale = t.localScale;
            for (float k = 0f; k < 0.35f; k += Time.deltaTime)
            {
                float s = 1f + Mathf.Sin(k / 0.35f * Mathf.PI) * 0.12f;
                t.localScale = baseScale * s;
                yield return null;
            }
            t.localScale = baseScale;
        }
    }
}
