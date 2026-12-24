using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Procedural PCM audio synthesizer and mixer-gain manager.
    /// Produces crisp arcade clicks, cannon blasts, explosions, upgrades, engine rumbles, and an ambient synth bed.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioSource _engineSource;

        private AudioClip _clickClip;
        private AudioClip _upgradeClip;
        private AudioClip _fireClip;
        private AudioClip _explosionClip;
        private AudioClip _hitClip;
        private AudioClip _victoryClip;
        private AudioClip _defeatClip;
        private AudioClip _ambientClip;
        private AudioClip _engineClip;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;

            _engineSource = gameObject.AddComponent<AudioSource>();
            _engineSource.playOnAwake = false;
            _engineSource.loop = true;
            _engineSource.spatialBlend = 0f;

            BuildAllClips();
            RefreshVolumes();

            _musicSource.clip = _ambientClip;
            _musicSource.Play();
        }

        public void RefreshVolumes()
        {
            if (_musicSource != null) _musicSource.volume = GameData.MusicVolume * 0.28f;
            if (_sfxSource != null) _sfxSource.volume = GameData.SfxVolume;
            if (_engineSource != null) _engineSource.volume = GameData.SfxVolume * 0.22f;
        }

        public void SetPausedDuck(bool paused)
        {
            if (_musicSource != null)
            {
                float mult = paused ? 0.45f : 1f;
                _musicSource.volume = GameData.MusicVolume * 0.28f * mult;
            }
            if (paused) SetEngineRunning(false);
        }

        public void PlayClick()
        {
            if (_sfxSource == null || _clickClip == null) return;
            _sfxSource.pitch = Random.Range(0.95f, 1.06f);
            _sfxSource.PlayOneShot(_clickClip, 0.7f);
        }

        public void PlayUpgrade()
        {
            if (_sfxSource == null || _upgradeClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_upgradeClip, 0.85f);
        }

        public void PlayFire(float pitchScale = 1f)
        {
            if (_sfxSource == null || _fireClip == null) return;
            _sfxSource.pitch = pitchScale * Random.Range(0.94f, 1.06f);
            _sfxSource.PlayOneShot(_fireClip, 0.95f);
        }

        public void PlayExplosion(float radiusScale = 1f)
        {
            if (_sfxSource == null || _explosionClip == null) return;
            _sfxSource.pitch = Mathf.Clamp(1.15f - radiusScale * 0.15f, 0.68f, 1.15f);
            _sfxSource.PlayOneShot(_explosionClip, 1f);
        }

        public void PlayHit()
        {
            if (_sfxSource == null || _hitClip == null) return;
            _sfxSource.pitch = Random.Range(0.92f, 1.08f);
            _sfxSource.PlayOneShot(_hitClip, 0.85f);
        }

        public void PlayVictory()
        {
            if (_sfxSource == null || _victoryClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_victoryClip, 0.9f);
        }

        public void PlayDefeat()
        {
            if (_sfxSource == null || _defeatClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_defeatClip, 0.85f);
        }

        public void SetEngineRunning(bool active)
        {
            if (_engineSource == null || _engineClip == null) return;
            if (active && !_engineSource.isPlaying)
            {
                _engineSource.clip = _engineClip;
                _engineSource.Play();
            }
            else if (!active && _engineSource.isPlaying)
            {
                _engineSource.Stop();
            }
        }

        private void BuildAllClips()
        {
            _clickClip = CreateUiClick();
            _upgradeClip = CreateTriad(new[] { 523.25f, 659.25f, 783.99f }, 0.10f);
            _victoryClip = CreateTriad(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.14f);
            _defeatClip = CreateTriad(new[] { 392.00f, 349.23f, 311.13f, 261.63f }, 0.18f);
            _fireClip = CreateCannonFire();
            _explosionClip = CreateExplosion();
            _hitClip = CreateMetallicHit();
            _ambientClip = CreateAmbientBed();
            _engineClip = CreateEngineLoop();
        }

        private static AudioClip CreateUiClick()
        {
            int count = (int)(SampleRate * 0.032f);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Exp(-t * 14f);
                float tone = Mathf.Sin(2f * Mathf.PI * (900f - 450f * t) * (i / (float)SampleRate));
                float noise = (Random.value * 2f - 1f) * 0.25f;
                data[i] = ApplyFade((tone * 0.7f + noise) * env * 0.45f, i, count);
            }
            return MakeClip("UI_Click", data);
        }

        private static AudioClip CreateTriad(float[] freqs, float noteDur)
        {
            int noteSamples = (int)(SampleRate * noteDur);
            int total = noteSamples * freqs.Length;
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                float freq = freqs[n];
                int start = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)noteSamples;
                    float env = Mathf.Sin(Mathf.PI * t);
                    float s = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate));
                    float over = Mathf.Sin(2f * Mathf.PI * freq * 2f * (i / (float)SampleRate)) * 0.25f;
                    data[start + i] = ApplyFade((s + over) * env * 0.35f, i, noteSamples);
                }
            }
            return MakeClip("Triad", data);
        }

        private static AudioClip CreateCannonFire()
        {
            int count = (int)(SampleRate * 0.32f);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(175f, 38f, Mathf.Sqrt(t));
                float thump = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate)) * Mathf.Exp(-t * 8f);
                float white = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.22f);
                float blast = lp * Mathf.Exp(-t * 11f);
                data[i] = ApplyFade(Mathf.Clamp(thump * 0.7f + blast * 0.65f, -0.95f, 0.95f), i, count);
            }
            return MakeClip("CannonFire", data);
        }

        private static AudioClip CreateExplosion()
        {
            int count = (int)(SampleRate * 0.65f);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float white = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.09f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 26f, t) * (i / (float)SampleRate)) * 0.55f;
                float env = Mathf.Exp(-t * 4.5f);
                data[i] = ApplyFade(Mathf.Clamp((lp * 0.95f + sub) * env, -0.95f, 0.95f), i, count);
            }
            return MakeClip("Explosion", data);
        }

        private static AudioClip CreateMetallicHit()
        {
            int count = (int)(SampleRate * 0.16f);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float s = Mathf.Sin(2f * Mathf.PI * 340f * (i / (float)SampleRate))
                        + 0.6f * Mathf.Sin(2f * Mathf.PI * 590f * (i / (float)SampleRate));
                data[i] = ApplyFade(s * Mathf.Exp(-t * 16f) * 0.35f, i, count);
            }
            return MakeClip("Hit", data);
        }

        private static AudioClip CreateAmbientBed()
        {
            int count = SampleRate * 4;
            float[] data = new float[count];
            float brown = 0f;
            for (int i = 0; i < count; i++)
            {
                float sec = i / (float)SampleRate;
                float white = Random.value * 2f - 1f;
                brown = Mathf.Clamp(brown * 0.985f + white * 0.025f, -0.4f, 0.4f);
                float pad = Mathf.Sin(2f * Mathf.PI * 55f * sec) * 0.12f
                          + Mathf.Sin(2f * Mathf.PI * 82.41f * sec) * 0.08f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * sec);
                data[i] = (brown * 0.5f + pad) * pulse;
            }
            return MakeClip("AmbientBed", data);
        }

        private static AudioClip CreateEngineLoop()
        {
            int count = SampleRate / 2;
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float sec = i / (float)SampleRate;
                float rumble = Mathf.Sin(2f * Mathf.PI * 48f * sec) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 96f * sec) * 0.20f
                             + (Random.value * 2f - 1f) * 0.08f;
                data[i] = rumble;
            }
            return MakeClip("EngineLoop", data);
        }

        private static float ApplyFade(float sample, int index, int total)
        {
            int fadeSamples = Mathf.Min(220, total / 4); // ~5 ms fade-in/out
            if (index < fadeSamples) sample *= index / (float)fadeSamples;
            else if (index > total - fadeSamples) sample *= (total - index) / (float)fadeSamples;
            return sample;
        }

        private static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
