using UnityEngine;

namespace CozyFarm
{
    /// <summary>
    /// ระบบสังเคราะห์เสียงประกอบเกม Cozy ดุ๊กดิ๊กในตัว Unity (ไม่ต้องใช้ไฟล์เสียงภายนอก!)
    /// รองรับการปรับระดับเสียงและปิดเสียงจากเมนู Settings
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CozySoundSynth : MonoBehaviour
    {
        public static CozySoundSynth Instance { get; private set; }
        public bool soundEnabled = true;
        [Range(0f, 1f)] public float masterVolume = 0.8f;

        private AudioSource _source;
        private AudioClip _popClip;
        private AudioClip _equipClip;
        private AudioClip _waterClip;
        private AudioClip _harvestClip;
        private AudioClip _quackClip;
        private AudioClip _coinClip;

        private void Awake()
        {
            Instance = this;
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;

            CozySettings.Load();
            ApplyFromSettings();
            CozySettings.OnChanged += ApplyFromSettings;

            _popClip = BuildChirpClip("Pop", 420f, 740f, 0.11f, 0.34f, false);
            _equipClip = BuildDualClip("Equip", 490f, 540f, 660f, 780f, 0.14f, 0.28f);
            _waterClip = BuildDualClip("Water", 560f, 320f, 700f, 440f, 0.16f, 0.28f);
            _harvestClip = BuildDualClip("Harvest", 523.25f, 659.25f, 783.99f, 1046.5f, 0.24f, 0.35f);
            _quackClip = BuildDualClip("Quack", 360f, 260f, 390f, 245f, 0.22f, 0.22f, true);
            _coinClip = BuildDualClip("Coin", 987.77f, 987.77f, 1318.5f, 1318.5f, 0.28f, 0.32f);
        }

        private void OnDestroy()
        {
            CozySettings.OnChanged -= ApplyFromSettings;
        }

        public void ApplyFromSettings()
        {
            soundEnabled = !CozySettings.Muted;
            masterVolume = CozySettings.Volume;
        }

        public void PlayPop() => Play(_popClip);
        public void PlayEquip() => Play(_equipClip);
        public void PlayWater() => Play(_waterClip);
        public void PlayHarvest() => Play(_harvestClip);
        public void PlayQuack() => Play(_quackClip);
        public void PlayCoin() => Play(_coinClip);

        private void Play(AudioClip clip)
        {
            if (!soundEnabled || masterVolume <= 0.001f || _source == null || clip == null) return;
            _source.PlayOneShot(clip, masterVolume);
        }

        private static AudioClip BuildChirpClip(string name, float f0, float f1, float duration, float volume, bool richHarmonic)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(1f - t, 1.4f));
                float wave = Mathf.Sin(phase);
                if (richHarmonic) wave = (wave + 0.45f * Mathf.Sin(phase * 2f) + 0.25f * Mathf.Sin(phase * 3f)) * 0.7f;
                data[i] = wave * env * volume;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDualClip(string name, float a0, float a1, float b0, float b1, float duration, float volume, bool harmonic = false)
        {
            int sampleRate = 44100;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            int split = samples / 2;
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                bool second = i >= split;
                float localT = second ? (float)(i - split) / (samples - split) : (float)i / split;
                float freq = second ? Mathf.Lerp(b0, b1, localT) : Mathf.Lerp(a0, a1, localT);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Pow(1f - localT, 1.6f) * Mathf.Clamp01(localT * 14f);
                float wave = Mathf.Sin(phase);
                if (harmonic) wave = (wave + 0.5f * Mathf.Sin(phase * 2f) + 0.3f * Mathf.Sin(phase * 3f)) * 0.65f;
                data[i] = wave * env * volume;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
