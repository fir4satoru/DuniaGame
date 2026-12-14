using UnityEngine;

namespace TikiBallZone
{
    /// <summary>
    /// Komponen AudioManager di Hierarchy. Memutar file audio .wav dari Assets/Audio.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        [Range(0f, 1f)]
        public float masterVolume = 0.55f;

        [Header("Audio Clips (Assets/Audio)")]
        public AudioClip shootClip;
        public AudioClip popLowClip;
        public AudioClip popHighClip;
        public AudioClip swapClip;
        public AudioClip loseClip;
        public AudioClip clearClip;

        AudioSource _src;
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
        }

        public void Shoot() { Play(shootClip, 0.7f); }
        public void Pop(int combo) { Play(combo > 1 ? popHighClip : popLowClip, 0.9f); }
        public void Swap() { Play(swapClip, 0.7f); }
        public void Lose() { Play(loseClip, 1f); }
        public void Clear() { Play(clearClip, 1f); }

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
    }
}
