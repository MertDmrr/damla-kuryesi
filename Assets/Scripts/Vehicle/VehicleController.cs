using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>
    /// Su kamyonetinin sürüş fiziği. Tekerlekler gövdeye iki adet WheelJoint2D ile bağlıdır:
    ///  • Süspansiyon: JointSuspension2D (frekans + sönümleme, 90° eksen)
    ///  • Çekiş: JointMotor2D (motor hızı + maksimum tork) — dört çeker
    ///  • Havada: gaz/fren ile gövdeye tork uygulanarak denge (Hill Climb tarzı)
    /// Ağırlık merkezi aşağıya alınmıştır; kasadaki su damlaları ayrı rijit cisimler olduğu için
    /// çalkalandıkça aracın toplam ağırlık merkezini gerçekten kaydırır.
    /// </summary>
    public class VehicleController : MonoBehaviour
    {
        [Header("Parçalar")]
        public Rigidbody2D chassis;
        public Rigidbody2D rearWheel;
        public Rigidbody2D frontWheel;
        public WheelJoint2D rearJoint;
        public WheelJoint2D frontJoint;
        public Transform lidLeft;
        public Transform lidRight;
        public PhysicsMaterial2D tireMaterial;

        [Header("Sürüş")]
        public float maxSpeedDeg = 1300f; // tekerlek motor hızı (derece/sn) ≈ 34 km/s
        public float motorTorque = 32f;
        public float idleBrakeTorque = 0.6f;
        public float airTorque = 14f;
        public Vector2 centerOfMass = new Vector2(0.15f, -0.3f);
        [Tooltip("WheelJoint2D motor yönü: -1 → negatif motor hızı aracı sağa (ileri) sürer")]
        public float motorDirection = -1f;

        [Header("Yakıt")]
        public float fuelCapacity = 100f;
        public float idleFuelPerSec = 0.4f;
        public float throttleFuelPerSec = 1.0f;

        [Header("Ses")]
        public AudioSource engineSource;

        // ARACIN DURUMU
        // Bu kısımdaki bilgileri gösterge ve bölüm yöneticisi okur
        public bool ControlsEnabled { get; set; } // Oyuncu aracı sürebiliyor mu
        public float Fuel { get; private set; } // Kalan yakıt
        public float Fuel01 => Fuel / fuelCapacity;
        public bool Grounded { get; private set; } // Tekerlek yere değiyor mu
        public bool Crashed { get; private set; } // Araç devrildi mi
        public float SpeedKmh => chassis != null ? chassis.linearVelocity.magnitude * 3.6f : 0f; // Hız, km/sa olarak
        public float Throttle { get; private set; }
        public float AirTime { get; private set; } // Havada geçen süre
        public float StuckOutOfFuelTime { get; private set; } // Yakıtsız durduğu süre

        const float InteriorWidth = 1.8f; // Kasanın iç genişliği
        float _upsideDownTime, _sideTime; // Ters ve yan durduğu süre
        bool _wasGrounded = true;
        float _lastLandSfx;
        ContactPoint2D[] _contacts = new ContactPoint2D[8];

        // HAZIRLIK
        // Bu kısımdaki kodlar yakıtı, ağırlık merkezini ve motor sesini hazırlar
        void Awake()
        {
            Fuel = fuelCapacity;
        }

        void Start()
        {
            if (chassis != null)
                chassis.centerOfMass = centerOfMass;
            if (engineSource != null && AudioManager.Instance != null)
            {
                engineSource.clip = AudioManager.Instance.engineLoop;
                engineSource.loop = true;
                engineSource.volume = 0f;
                if (engineSource.clip != null)
                    engineSource.Play();
            }
        }

        // Deponun boyunu belirler ve doldurur
        public void SetFuel(float amount)
        {
            fuelCapacity = Mathf.Max(1f, amount);
            Fuel = fuelCapacity;
        }

        // Yakıt ekler, depo taşmaz
        public void AddFuel(float amount)
        {
            Fuel = Mathf.Min(fuelCapacity, Fuel + amount);
        }

        /// <summary>Garaj yükseltmelerini fizik bileşenlerine uygular.</summary>
        public void ApplyUpgrades()
        {
            motorTorque = UpgradeSystem.EngineTorque[UpgradeSystem.GetLevel(UpgradeType.Engine)];
            int s = UpgradeSystem.GetLevel(UpgradeType.Suspension);
            // Süspansiyon: sarsıntıyı ne kadar çabuk söndürdüğü
            foreach (var j in new[] { rearJoint, frontJoint })
            {
                if (j == null)
                    continue;
                var susp = j.suspension;
                susp.dampingRatio = UpgradeSystem.SuspensionDamping[s];
                susp.frequency = UpgradeSystem.SuspensionFrequency[s];
                susp.angle = 90f;
                j.suspension = susp;
            }
            if (tireMaterial != null)
            {
                // Çalışma anında malzemenin kopyası (asset değişmesin)
                var m = Instantiate(tireMaterial);
                m.friction = UpgradeSystem.TireFriction[UpgradeSystem.GetLevel(UpgradeType.Tire)];
                foreach (var w in new[] { rearWheel, frontWheel })
                {
                    if (w == null)
                        continue;
                    var c = w.GetComponent<Collider2D>();
                    if (c != null)
                        c.sharedMaterial = m;
                }
            }
            // Tank kapakları suyun taşmasını azaltır
            float cover = UpgradeSystem.LidCoverage[UpgradeSystem.GetLevel(UpgradeType.Lid)];
            SetupLid(lidLeft, cover, -1);
            SetupLid(lidRight, cover, +1);
        }

        // Kapağı kasanın bir kenarına, seviyesine göre genişlikte koyar
        void SetupLid(Transform lid, float cover, int side)
        {
            if (lid == null)
                return;
            bool on = cover > 0.001f;
            lid.gameObject.SetActive(on);
            if (!on)
                return;
            float w = InteriorWidth * cover;
            // iç bölme: x = -1.37 .. 0.43
            float x = side < 0 ? -1.37f + w * 0.5f : 0.43f - w * 0.5f;
            lid.localPosition = new Vector3(x, 1.06f, 0f);
            lid.localScale = new Vector3(w / 0.9f, 1f, 1f);
        }

        // Bu parça kamyonete mi ait
        public bool IsVehicleBody(Rigidbody2D rb)
        {
            return rb != null && (rb == chassis || rb == rearWheel || rb == frontWheel);
        }

        // Tekerleğin değdiği şey zemin mi
        bool WheelTouchingGround(Rigidbody2D wheel)
        {
            if (wheel == null)
                return false;
            int n = wheel.GetContacts(_contacts);
            for (int i = 0; i < n; i++)
            {
                var a = _contacts[i].collider;
                var b = _contacts[i].otherCollider;
                var other = (a != null && a.attachedRigidbody == wheel) ? b : a;
                if (other != null && other.attachedRigidbody == null && !other.isTrigger)
                    return true;
            }
            return false;
        }

        // SÜRÜŞ
        // Bu kısımdaki kod fizik adımında çalışır: motor, havada denge, yakıt ve devrilme
        void FixedUpdate()
        {
            if (chassis == null)
                return;
            float input = ControlsEnabled && !Crashed ? GameInput.Throttle : 0f;
            // Yakıt bitince gaz çalışmaz, fren çalışır
            if (Fuel <= 0f)
                input = Mathf.Min(input, 0f);
            Throttle = input;

            Grounded = WheelTouchingGround(rearWheel) || WheelTouchingGround(frontWheel);

            // Motor (dört çeker)
            float speed = motorDirection * input * maxSpeedDeg;
            float torque = Mathf.Abs(input) > 0.01f ? motorTorque : idleBrakeTorque;
            SetMotor(rearJoint, speed, torque);
            SetMotor(frontJoint, speed, torque);

            // Hava kontrolü: gaz → burun yukarı (saat yönü tersi), fren → burun aşağı
            if (!Grounded)
            {
                chassis.AddTorque(input * airTorque);
                AirTime += Time.fixedDeltaTime;
            }
            else
            {
                if (!_wasGrounded && AirTime > 0.35f)
                    OnLanded();
                AirTime = 0f;
            }
            _wasGrounded = Grounded;

            // Yakıt
            if (ControlsEnabled)
            {
                Fuel = Mathf.Max(0f,
                    Fuel - (idleFuelPerSec + throttleFuelPerSec * Mathf.Abs(Mathf.Max(0f, input))) * Time.fixedDeltaTime);
                if (Fuel <= 0f && chassis.linearVelocity.magnitude < 0.4f)
                    StuckOutOfFuelTime += Time.fixedDeltaTime;
                else
                    StuckOutOfFuelTime = 0f;
            }

            // Devrilme kontrolü
            float upY = chassis.transform.up.y;
            if (upY < -0.25f)
                _upsideDownTime += Time.fixedDeltaTime;
            else
                _upsideDownTime = 0f;
            if (upY < 0.2f && chassis.linearVelocity.magnitude < 0.6f)
                _sideTime += Time.fixedDeltaTime;
            else
                _sideTime = 0f;
            if (ControlsEnabled && !Crashed && (_upsideDownTime > 1.0f || _sideTime > 2.0f))
                Crash();
        }

        // Tekerleğin motoruna hız ve güç verir
        void SetMotor(WheelJoint2D j, float speed, float torque)
        {
            if (j == null)
                return;
            j.useMotor = true;
            var m = j.motor;
            m.motorSpeed = speed;
            m.maxMotorTorque = torque;
            j.motor = m;
        }

        // İNİŞ VE KAZA
        // Bu kısımdaki kodlar yere inince ve devrilince çalışır
        // İniş sesi, toz ve kamera sarsıntısı
        void OnLanded()
        {
            if (Time.time - _lastLandSfx < 0.3f)
                return;
            _lastLandSfx = Time.time;
            var am = AudioManager.Instance;
            if (am != null)
                am.Play(am.land, Mathf.Clamp01(AirTime) * 0.9f + 0.1f);
            if (SimpleFX.Instance != null)
            {
                var lm = LevelManager.Instance;
                Color dust = lm != null && lm.data != null ? Color.Lerp(lm.data.edgeColor, Color.white, 0.5f) : Color.white;
                SimpleFX.Instance.Dust(rearWheel.position + Vector2.down * 0.35f, 4, dust);
                SimpleFX.Instance.Dust(frontWheel.position + Vector2.down * 0.35f, 4, dust);
            }
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null)
                cam.Shake(Mathf.Clamp(AirTime * 0.12f, 0.03f, 0.18f));
        }

        // Aracı durdurur ve bölüm yöneticisine haber verir
        public void Crash()
        {
            if (Crashed)
                return;
            Crashed = true;
            ControlsEnabled = false;
            var am = AudioManager.Instance;
            if (am != null)
                am.Play(am.crash, 1f);
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null)
                cam.Shake(0.35f);
            if (LevelManager.Instance != null)
                LevelManager.Instance.OnVehicleCrashed();
        }

        // Teslimattan sonra aracı frenler
        public void StopEngine()
        {
            ControlsEnabled = false;
            SetMotor(rearJoint, 0f, motorTorque * 2f);
            SetMotor(frontJoint, 0f, motorTorque * 2f);
        }

        // Motor sesinin tizliğini ve yüksekliğini hıza göre ayarlar
        void Update()
        {
            if (engineSource == null)
                return;
            float wheelSpeed = rearWheel != null ? Mathf.Abs(rearWheel.angularVelocity) / maxSpeedDeg : 0f;
            float targetPitch = 0.65f + wheelSpeed * 0.9f + Mathf.Abs(Throttle) * 0.15f;
            engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 6f);
            float vol = (Crashed ? 0f : 0.25f + Mathf.Abs(Throttle) * 0.25f) * AudioManager.SfxVolume;
            engineSource.volume = Mathf.Lerp(engineSource.volume, vol, Time.deltaTime * 5f);
        }
    }
}
