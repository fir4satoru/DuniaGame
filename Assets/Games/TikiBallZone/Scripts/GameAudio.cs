using System.Collections.Generic;
using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Komponen AudioManager di Hierarchy. Menghasilkan SFX procedural tanpa file audio eksternal.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [Range(0f, 1f)]
        public float masterVolume = 0.55f;

        AudioSource _src;
        readonly List<AudioClip> _clips = new List<AudioClip>();
        AudioClip _shoot;
        AudioClip _popLow;
        AudioClip _popHigh;
        AudioClip _swap;
        AudioClip _lose;
        AudioClip _clear;
        bool _initialized;

        void Awake()
        {
            InitIfNeeded();
        }

        public void InitIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            _src = GetComponent<AudioSource>();
            if (_src == null) _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _src.volume = masterVolume;

            _shoot = Track(Tone("shoot", 0.07f, 920f, 520f, 0.30f));
            _popLow = Track(Tone("pop1", 0.13f, 480f, 960f, 0.30f));
            _popHigh = Track(Tone("pop2", 0.14f, 700f, 1380f, 0.28f));
            _swap = Track(Tone("swap", 0.05f, 520f, 720f, 0.20f));
            _lose = Track(Tone("lose", 0.45f, 260f, 90f, 0.40f));
            _clear = Track(Arpeggio("clear", new float[] { 523f, 659f, 784f, 1046f }, 0.09f, 0.28f));
        }

        AudioClip Track(AudioClip clip)
        {
            if (clip != null) _clips.Add(clip);
            return clip;
        }

        static AudioClip Tone(string name, float dur, float f0, float f1, float vol)
        {
            const int rate = 44100;
            int n = Mathf.Max(1, Mathf.CeilToInt(dur * rate));
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                float f = Mathf.Lerp(f0, f1, k);
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Min(1f, k * 24f) * Mathf.Pow(1f - k, 1.8f);
                data[i] = Mathf.Sin(phase) * env * vol;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Arpeggio(string name, float[] notes, float noteDur, float vol)
        {
            const int rate = 44100;
            int per = Mathf.Max(1, Mathf.CeilToInt(noteDur * rate));
            int n = per * notes.Length;
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                int idx = Mathf.Min(notes.Length - 1, i / per);
                float k = (float)(i % per) / per;
                phase += 2f * Mathf.PI * notes[idx] / rate;
                float env = Mathf.Min(1f, k * 30f) * Mathf.Pow(1f - k, 1.6f);
                data[i] = Mathf.Sin(phase) * env * vol;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Shoot() { Play(_shoot, 0.7f); }
        public void Pop(int combo) { Play(combo > 1 ? _popHigh : _popLow, 0.9f); }
        public void Swap() { Play(_swap, 0.7f); }
        public void Lose() { Play(_lose, 1f); }
        public void Clear() { Play(_clear, 1f); }

        void Play(AudioClip clip, float scale)
        {
            if (!_initialized) InitIfNeeded();
            if (_src != null && clip != null)
            {
                _src.volume = masterVolume;
                _src.PlayOneShot(clip, scale);
            }
        }

        public void StopAll()
        {
            if (_src != null) _src.Stop();
        }

        void OnDestroy()
        {
            for (int i = 0; i < _clips.Count; i++)
                if (_clips[i] != null) Destroy(_clips[i]);
            _clips.Clear();
        }
    }
}
