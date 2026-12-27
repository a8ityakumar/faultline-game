using UnityEngine;

namespace Faultline.Core
{
    /// <summary>
    /// Zero-dependency procedural sound synthesizer for crisp combat, parkour,
    /// and supernatural ability audio feedback on mobile without large audio packs.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource _source;
        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        public void PlayDash() => PlayClip(GenerateSweep(360f, 110f, 0.14f, 0.28f));
        public void PlayJump() => PlayClip(GenerateSweep(160f, 340f, 0.11f, 0.18f));
        public void PlayVault() => PlayClip(GenerateSweep(220f, 480f, 0.12f, 0.22f));
        public void PlayKineticLaunch() => PlayClip(GenerateSweep(90f, 520f, 0.22f, 0.35f));
        public void PlayResonancePulse() => PlayClip(GeneratePulse(140f, 0.38f, 0.36f));
        public void PlayHit() => PlayClip(GenerateNoiseBurst(0.08f, 0.3f));
        public void PlayAnchorComplete() => PlayClip(GenerateChord(new[] { 220f, 330f, 440f }, 0.45f, 0.25f));

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && _source != null)
            {
                _source.PlayOneShot(clip);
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
    }
}
