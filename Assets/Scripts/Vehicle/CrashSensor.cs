using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>Kabin tavanındaki tetikleyici: zemine değerse kamyonet devrilmiş sayılır.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class CrashSensor : MonoBehaviour
    {
        public VehicleController vehicle; // Haber verilecek kamyonet

        // Kabin bir şeye değince çalışır
        void OnTriggerEnter2D(Collider2D other)
        {
            if (vehicle == null || !vehicle.ControlsEnabled)
                return;
            // Zemin: rijit cismi olmayan, tetikleyici olmayan çarpıştırıcı (arazi)
            if (other.attachedRigidbody == null && !other.isTrigger)
                vehicle.Crash();
        }
    }
}
