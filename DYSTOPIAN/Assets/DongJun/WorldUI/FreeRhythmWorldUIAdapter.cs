using Dystopian.FreeRhythm;
using UnityEngine;

namespace Dystopian.UI
{
    // Optional bridge. The UI itself has no dependency on a rhythm implementation.
    public sealed class FreeRhythmWorldUIAdapter : MonoBehaviour
    {
        public WorldUIAudio audioController;
        public FreeRhythmSystem rhythm;
        private bool pausedByUI;
        private void OnEnable()
        {
            if (audioController == null || rhythm == null) return;
            audioController.onPauseRhythm.AddListener(PauseRhythm);
            audioController.onResumeRhythm.AddListener(ResumeRhythm);
        }
        private void Update()
        {
            if (audioController != null && rhythm != null) audioController.SetBpm(rhythm.Bpm);
        }
        private void PauseRhythm()
        {
            pausedByUI = !rhythm.IsPaused;
            rhythm.SetPaused(true);
        }
        private void ResumeRhythm()
        {
            if (pausedByUI && rhythm != null) rhythm.SetPaused(false);
            pausedByUI = false;
        }
        private void OnDisable()
        {
            if (audioController != null)
            {
                audioController.onPauseRhythm.RemoveListener(PauseRhythm);
                audioController.onResumeRhythm.RemoveListener(ResumeRhythm);
            }
            ResumeRhythm();
        }
    }
}
