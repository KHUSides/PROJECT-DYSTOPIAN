using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Dystopian.UI
{
    public sealed class MovieUI : MonoBehaviour
    {
        public RectTransform movieCover_Upper, movieCover_Below;
        public TMP_Text movieLyrics;
        private Vector2 upperHome, belowHome;
        private Sequence coverTween;
        private bool initialized;
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            upperHome = movieCover_Upper.anchoredPosition;
            belowHome = movieCover_Below.anchoredPosition;
            ResetImmediate();
        }
        public Tween MovieStart(float duration, float distance)
        {
            Initialize();
            coverTween?.Kill();
            float amount = Mathf.Max(0f, distance);
            coverTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            coverTween.Join(movieCover_Upper.DOAnchorPos(upperHome + Vector2.down * amount, Mathf.Max(.001f, duration)));
            coverTween.Join(movieCover_Below.DOAnchorPos(belowHome + Vector2.up * amount, Mathf.Max(.001f, duration)));
            return coverTween.SetEase(Ease.InOutSine);
        }
        public Tween MovieEnd(float duration, float distance)
        {
            Initialize();
            coverTween?.Kill();
            // Clamp the requested travel so repeated calls never accumulate drift.
            float amount = Mathf.Max(0f, distance);
            Vector2 upperEnd = movieCover_Upper.anchoredPosition + Vector2.up * amount;
            Vector2 lowerEnd = movieCover_Below.anchoredPosition + Vector2.down * amount;
            upperEnd.y = Mathf.Min(upperHome.y, upperEnd.y);
            lowerEnd.y = Mathf.Max(belowHome.y, lowerEnd.y);
            coverTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            coverTween.Join(movieCover_Upper.DOAnchorPos(upperEnd, Mathf.Max(.001f, duration)));
            coverTween.Join(movieCover_Below.DOAnchorPos(lowerEnd, Mathf.Max(.001f, duration)));
            LyricsDisable();
            return coverTween.SetEase(Ease.InOutSine);
        }
        public void LyricsEnable() => movieLyrics.gameObject.SetActive(true);
        public void SetLyrics(string lyrics) => movieLyrics.text = lyrics ?? string.Empty;
        public void LyricsDisable() { if (movieLyrics != null) movieLyrics.gameObject.SetActive(false); }
        public void ResetImmediate()
        {
            coverTween?.Kill();
            if (initialized)
            {
                movieCover_Upper.anchoredPosition = upperHome;
                movieCover_Below.anchoredPosition = belowHome;
            }
            LyricsDisable();
        }
        private void OnDisable() => ResetImmediate();
    }
}
