using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>Aracı yumuşakça takip eden, hıza göre ileriyi gösteren ve uzaklaşan 2B kamera.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Rigidbody2D target; // İzlenen araç
        public Vector2 offset = new Vector2(3.2f, 1.6f); // Araca göre kameranın yeri
        public float lookAhead = 0.35f; // Hıza göre ne kadar ileriyi göstereceği
        public float smoothTime = 0.22f;
        public float baseSize = 5.8f; // Dururken görülen alan
        public float maxSize = 7.8f; // Hızlıyken görülen alan
        public float minX = -6f; // Kamera bundan sola gitmez
        public SpriteRenderer sky;

        Camera _cam;
        Vector3 _vel;
        float _ahead;
        float _shake;

        void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        // Kamerayı beklemeden aracın üstüne koyar
        public void SnapToTarget()
        {
            if (target == null)
                return;
            Vector3 p = target.position + offset;
            transform.position = new Vector3(Mathf.Max(minX, p.x), p.y, -10f);
        }

        // Kamerayı sarsar
        public void Shake(float amount)
        {
            _shake = Mathf.Max(_shake, amount);
        }

        // Araç hareket ettikten sonra kamera yavaşça yetişir
        void LateUpdate()
        {
            if (target != null)
            {
                Vector2 v = target.linearVelocity;
                _ahead = Mathf.Lerp(_ahead, Mathf.Clamp(v.x * lookAhead, -2f, 4f), Time.deltaTime * 2f);
                Vector3 desired = (Vector3)(target.position + offset + new Vector2(_ahead, Mathf.Clamp(v.y * 0.08f, -1f, 1f)));
                desired.x = Mathf.Max(minX, desired.x);
                desired.z = -10f;
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref _vel, smoothTime);

                float speed = v.magnitude;
                float size = Mathf.Lerp(baseSize, maxSize, Mathf.InverseLerp(3f, 11f, speed));
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, size, Time.deltaTime * 1.5f);
            }

            if (_shake > 0.001f)
            {
                transform.position += (Vector3)(Random.insideUnitCircle * _shake);
                _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 1.5f);
            }

            if (sky != null)
            {
                float h = _cam.orthographicSize * 2f + 2f;
                float w = h * _cam.aspect + 2f;
                var s = sky.sprite;
                if (s != null)
                {
                    Vector2 size = s.bounds.size;
                    sky.transform.localScale = new Vector3(w / size.x, h / size.y, 1f);
                }
            }
        }
    }
}
