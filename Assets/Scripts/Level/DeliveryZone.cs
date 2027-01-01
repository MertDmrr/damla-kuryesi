using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>Teslimat noktası: kamyonetin kasası buradan geçince bölüm tamamlanır.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DeliveryZone : MonoBehaviour
    {
        // Kamyonet girince bölüm yöneticisine haber verir
        void OnTriggerEnter2D(Collider2D other)
        {
            var lm = LevelManager.Instance;
            if (lm == null || lm.vehicle == null || other.attachedRigidbody != lm.vehicle.chassis)
                return;
            lm.OnReachedDelivery();
        }
    }
}
