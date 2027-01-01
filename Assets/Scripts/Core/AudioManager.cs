using System.Collections;
using UnityEngine;

namespace DamlaKuryesi
{
    /// <summary>Müzik ve efekt seslerini yöneten kalıcı (DontDestroyOnLoad) ses yöneticisi.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; } // Her yerden ulaşılan tek ses yöneticisi

        [Header("Müzik")]
        public AudioClip menuMusic;
        public AudioClip gameMusic;

        [Header("Efektler")]
        public AudioClip click;
        public AudioClip coin;
        public AudioClip fuel;
        public AudioClip billboard;
        public AudioClip splash;
        public AudioClip slosh;
        public AudioClip crash;
        public AudioClip land;
        public AudioClip success;
        public AudioClip fail;
        public AudioClip star;
        public AudioClip badge;
        public AudioClip beep;
        public AudioClip go;
        public AudioClip warning;
        public AudioClip engineLoop;

        /// <summary>Müzik kanalının genel kazancı (efektlerle denge için).</summary>
        public const float MusicGain = 0.75f;

        AudioSource _music, _sfx, _ui; // Müzik, efekt ve arayüz sesinin kaynakları
        Coroutine _fade; // Müzik değişirken çalışan geçiş
        float _musicDuck = 1f; // Duraklatınca müziğin kısılma oranı
        bool _wantMusic;

        // HAZIRLIK
        // Bu kısımdaki kod üç ses kaynağını oluşturur
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null)
                DontDestroyOnLoad(gameObject);

            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.ignoreListenerPause = true;

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;

            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false;
            _ui.ignoreListenerPause = true;
            ApplyVolumes();
        }

        // Ayarlardaki efekt sesi
        public static float SfxVolume => SaveSystem.Data.sfxVolume;

        // Ayarlardaki ses düzeylerini kaynaklara uygular
        public void ApplyVolumes()
        {
            if (_music == null)
                return;
            _music.volume = SaveSystem.Data.musicVolume * MusicGain * _musicDuck;
            _sfx.volume = SaveSystem.Data.sfxVolume;
            _ui.volume = SaveSystem.Data.sfxVolume;
        }

        // Müziği kısar ya da normale döndürür
        public void SetMusicDuck(float duck)
        {
            _musicDuck = duck;
            ApplyVolumes();
        }

        // MÜZİK
        // Bu kısımdaki kodlar müziği başlatır ve yumuşakça değiştirir
        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || _music == null)
                return;
            if (_music.clip == clip && _music.isPlaying)
                return;
            if (_fade != null)
                StopCoroutine(_fade);
            _wantMusic = true;
            _fade = StartCoroutine(SwapMusic(clip));
        }

        void Update()
        {
            // Güvence: tarayıcı ses kilidi (WebGL) ya da cihaz değişimi müziği durdurduysa yeniden başlat
            if (_wantMusic && _fade == null && _music != null && _music.clip != null && !_music.isPlaying)
            {
                _music.Play();
                ApplyVolumes();
            }
        }

        // Eski müzik kısılır, yenisi yavaşça açılır
        IEnumerator SwapMusic(AudioClip clip)
        {
            float start = _music.volume;
            for (float t = 0; t < 0.35f && _music.isPlaying; t += Time.unscaledDeltaTime)
            {
                _music.volume = Mathf.Lerp(start, 0f, t / 0.35f);
                yield return null;
            }
            _music.clip = clip;
            _music.Play();
            float target = SaveSystem.Data.musicVolume * MusicGain * _musicDuck;
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                _music.volume = Mathf.Lerp(0f, target, t / 0.6f);
                yield return null;
            }
            ApplyVolumes();
            _fade = null;
        }

        // EFEKTLER
        // Bu kısımdaki kodlar tek seferlik sesler için
        // Efekti verilen ses ve tizlikte çalar
        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || _sfx == null)
                return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(clip, volume);
        }

        /// <summary>Duraklatma sırasında da çalan arayüz sesi.</summary>
        public void PlayUI(AudioClip clip, float volume = 1f)
        {
            if (clip == null || _ui == null)
                return;
            _ui.PlayOneShot(clip, volume);
        }

        // Her yerden kısaca efekt çalmak için
        public static void Sfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null)
                Instance.Play(clip, volume, pitch);
        }

        // Düğmelerin tık sesi
        public static void Click()
        {
            if (Instance != null)
                Instance.PlayUI(Instance.click, 0.8f);
        }
    }
}
