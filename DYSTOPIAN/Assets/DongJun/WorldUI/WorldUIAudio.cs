using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Dystopian.UI
{
    public sealed class WorldUIAudio : MonoBehaviour
    {
        [Min(1f)] public float bpm = 120f;
        [Tooltip("Assign BGM sources only. Do not include the countdown source.")]
        public AudioSource[] bgmSources = new AudioSource[0];
        public AudioSource countdownSource;
        public AudioClip countdownClip, zeroClip;
        public UnityEvent onPauseRhythm = new UnityEvent();
        public UnityEvent onResumeRhythm = new UnityEvent();
        public float Bpm => Mathf.Max(1f, bpm);
        private readonly List<AudioSource> pausedSources = new List<AudioSource>();
        private AudioClip generatedClick;
        private bool paused;
        public void SetBpm(float value) => bpm = Mathf.Max(1f, value);
        public void PauseBgm()
        {
            if (paused) return;
            paused = true;
            pausedSources.Clear();
            foreach (var source in bgmSources)
                if (source != null && source != countdownSource && source.isPlaying && !pausedSources.Contains(source))
                {
                    pausedSources.Add(source);
                    source.Pause();
                }
            onPauseRhythm.Invoke();
        }
        public void ResumeBgm()
        {
            if (!paused) return;
            paused = false;
            foreach (var source in pausedSources) if (source != null) source.UnPause();
            pausedSources.Clear();
            onResumeRhythm.Invoke();
        }
        public void PlayCountdown(int number)
        {
            if (countdownSource == null) return;
            var clip = number == 0 && zeroClip != null ? zeroClip : countdownClip;
            if (clip == null)
            {
                if (generatedClick == null)
                {
                    var samples = new float[2205];
                    for (int i = 0; i < samples.Length; i++)
                        samples[i] = Mathf.Sin(2f * Mathf.PI * 880f * i / 44100f) * Mathf.Exp(-i / 320f) * .25f;
                    generatedClick = AudioClip.Create("WorldUI Countdown Placeholder", samples.Length, 1, 44100, false);
                    generatedClick.SetData(samples, 0);
                }
                clip = generatedClick;
            }
            countdownSource.PlayOneShot(clip);
        }
        private void OnDisable() => ResumeBgm();
        private void OnDestroy() { if (generatedClick != null) Destroy(generatedClick); }
    }
}
