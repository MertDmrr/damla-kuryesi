using UnityEngine;

namespace DamlaKuryesi
{
    // Jeton mu, yakıt mı
    public enum PickupType { Coin, Fuel }

    /// <summary>Damla Jetonu veya yakıt bidonu. Araca değince toplanır.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        public PickupType type = PickupType.Coin;
        public float fuelAmount = 40f; // Bidonun verdiği yakıt
        public Transform visual;

        bool _taken; // Toplandı mı
        float _phase;
        Vector3 _basePos;

        void Start()
        {
            _phase = transform.position.x * 0.7f;
            if (visual == null && transform.childCount > 0)
                visual = transform.GetChild(0);
            if (visual != null)
                _basePos = visual.localPosition;
        }

        // Yerinde sallanır, toplanınca yükselip kaybolur
        void Update()
        {
            if (visual == null)
                return;
            float t = Time.time + _phase;
            if (_taken)
            {
                visual.localPosition += Vector3.up * Time.deltaTime * 4f;
                visual.localScale = Vector3.MoveTowards(visual.localScale, Vector3.zero, Time.deltaTime * 4f);
                return;
            }
            visual.localPosition = _basePos + Vector3.up * Mathf.Sin(t * 3f) * 0.12f;
            if (type == PickupType.Coin)
                visual.localScale = new Vector3(Mathf.Lerp(0.35f, 1f, Mathf.Abs(Mathf.Cos(t * 2.2f))), 1f, 1f);
        }

        // Kamyonet değince toplanır
        void OnTriggerEnter2D(Collider2D other)
        {
            if (_taken)
                return;
            var lm = LevelManager.Instance;
            if (lm == null || lm.vehicle == null || !lm.vehicle.IsVehicleBody(other.attachedRigidbody))
                return;
            _taken = true;
            GetComponent<Collider2D>().enabled = false;
            if (type == PickupType.Coin)
                lm.OnCoinCollected(this);
            else
                lm.OnFuelCollected(this);
            Destroy(gameObject, 0.6f);
        }
    }
}
