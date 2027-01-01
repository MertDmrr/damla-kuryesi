using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DamlaKuryesi
{
    /// <summary>
    /// Klavye, gamepad ve ekrandaki pedallardan gelen girdiyi tek bir değere indirger.
    /// Throttle: +1 = gaz (ileri), -1 = fren / geri.
    /// </summary>
    public static class GameInput
    {
        public static float PedalGas; // ekrandaki GAZ pedalı (0/1)
        public static float PedalBrake; // ekrandaki FREN pedalı (0/1)

        // Gaz ve fren tek bir sayıda birleşir
        public static float Throttle
        {
            get
            {
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.rightArrowKey.isPressed || kb.dKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed)
                        v += 1f;
                    if (kb.leftArrowKey.isPressed || kb.aKey.isPressed || kb.downArrowKey.isPressed || kb.sKey.isPressed)
                        v -= 1f;
                }
                var gp = Gamepad.current;
                if (gp != null)
                {
                    v += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
                    float sx = gp.leftStick.ReadValue().x;
                    if (Mathf.Abs(sx) > 0.25f)
                        v += sx;
                }
#else
                v = Input.GetAxisRaw("Horizontal");
#endif
                v += PedalGas - PedalBrake; // Ekrandaki pedallar da klavyeyle aynı işi yapar
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        // Duraklatma tuşuna bu karede basıldı mı
        public static bool PausePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                return (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) ||
                    (gp != null && gp.startButton.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
#endif
            }
        }

        // R tuşuna bu karede basıldı mı
        public static bool RestartPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.rKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.R);
#endif
            }
        }

        // Pedalları bırakılmış sayar, bölüm başlarken çağrılır
        public static void ResetPedals()
        {
            PedalGas = 0f;
            PedalBrake = 0f;
        }
    }
}
