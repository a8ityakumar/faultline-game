using UnityEngine;

namespace Faultline.Core
{
    /// <summary>
    /// Zero-dependency procedural sound synthesizer for crisp combat, parkour, footsteps,
    /// UI clicks, enemy defeats, hurt feedback, and subtle ambient Bureau resonance hum.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            // Subtle ambient Bureau hum loop
            GameObject ambGo = new GameObject("AmbientHum");
            ambGo.transform.SetParent(transform, false);
            _ambientSource = ambGo.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.08f;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.clip = GenerateAmbientHum(2.0f);
            _ambientSource.Play();
        }

        public void PlayDash() => PlayClip(GenerateSweep(360f, 110f, 0.14f, 0.30f));
        public void PlayJump() => PlayClip(GenerateSweep(160f, 340f, 0.11f, 0.20f));
        public void PlayVault() => PlayClip(GenerateSweep(220f, 480f, 0.12f, 0.24f));
        public void PlayKineticLaunch() => PlayClip(GenerateSweep(90f, 520f, 0.22f, 0.36f));
        public void PlayResonancePulse() => PlayClip(GeneratePulse(140f, 0.38f, 0.38f));
        public void PlayHit() => PlayClip(GenerateNoiseBurst(0.08f, 0.32f));
        public void PlaySwing() => PlayClip(GenerateSweep(280f, 130f, 0.09f, 0.18f));
        public void PlayFootstep() => PlayClip(GenerateNoiseBurst(0.035f, 0.09f));
        public void PlayHurt() => PlayClip(GenerateSweep(180f, 65f, 0.16f, 0.28f));
        public void PlayEnemyDefeat() => PlayClip(GenerateSweep(320f, 75f, 0.24f, 0.34f));
        public void PlayButtonClick() => PlayClip(GenerateSweep(520f, 680f, 0.05f, 0.14f));
        public void PlayAnchorComplete() => PlayClip(GenerateChord(new[] { 220f, 330f, 440f }, 0.45f, 0.28f));

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _sfxSource != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }

        private static AudioClip GenerateSweep(float startHz, float endHz, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            AudioClip clip = AudioClip.Create("Sweep", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateNoiseBurst(float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                data[i] = (Random.value * 2f - 1f) * (1f - t) * gain;
            }
            AudioClip clip = AudioClip.Create("Noise", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GeneratePulse(float baseHz, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.6f);
                float sig = Mathf.Sin(2f * Mathf.PI * baseHz * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (baseHz * 0.5f) * t);
                data[i] = sig * env * gain * 0.65f;
            }
            AudioClip clip = AudioClip.Create("Pulse", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateChord(float[] freqs, float duration, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Min(1f, t * 12f) * (1f - t);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                }
                data[i] = (sum / freqs.Length) * env * gain;
            }
            AudioClip clip = AudioClip.Create("Chord", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip GenerateAmbientHum(float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float mod = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float sig = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.4f;
                data[i] = sig * mod * 0.4f;
            }
            AudioClip clip = AudioClip.Create("AmbientHum", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
