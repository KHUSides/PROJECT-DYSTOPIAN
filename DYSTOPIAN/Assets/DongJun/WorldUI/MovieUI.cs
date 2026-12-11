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
        private Tween lyricsTween;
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
            float amount = Mathf.Max(0f, distance);
            return MoveCovers(upperHome + Vector2.down * amount, belowHome + Vector2.up * amount, duration);
        }
        public Tween MovieEnd(float duration, float distance)
        {
            Initialize();
            // Clamp the requested travel so repeated calls never accumulate drift.
            float amount = Mathf.Max(0f, distance);
            Vector2 upperEnd = movieCover_Upper.anchoredPosition + Vector2.up * amount;
            Vector2 lowerEnd = movieCover_Below.anchoredPosition + Vector2.down * amount;
            upperEnd.y = Mathf.Min(upperHome.y, upperEnd.y);
            lowerEnd.y = Mathf.Max(belowHome.y, lowerEnd.y);
            LyricsDisable();
            return MoveCovers(upperEnd, lowerEnd, duration);
        }
        private Tween MoveCovers(Vector2 upper, Vector2 lower, float duration)
        {
            coverTween?.Kill();
            duration = Mathf.Max(.001f, duration);
            coverTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            coverTween.Join(movieCover_Upper.DOAnchorPos(upper, duration));
            coverTween.Join(movieCover_Below.DOAnchorPos(lower, duration));
            return coverTween.SetEase(Ease.InOutSine);
        }
        public void LyricsEnable()
        {
            StopLyricsFade();
            if (movieLyrics == null) return;
            movieLyrics.alpha = 1f;
            movieLyrics.gameObject.SetActive(true);
        }
        public void SetLyrics(string lyrics) => movieLyrics.text = lyrics ?? string.Empty;
        public void LyricsDisable()
        {
            StopLyricsFade();
            if (movieLyrics == null) return;
            movieLyrics.gameObject.SetActive(false);
            movieLyrics.alpha = 1f;
        }
        public void LyricsFadeIn(float duration = .3f) => FadeLyrics(true, duration);
        public void LyricsFadeOut(float duration = .3f) => FadeLyrics(false, duration);
        private void FadeLyrics(bool show, float duration)
        {
            StopLyricsFade();
            if (movieLyrics == null) return;
            if (duration <= 0f)
            {
                if (show) LyricsEnable(); else LyricsDisable();
                return;
            }
            if (show)
            {
                if (!movieLyrics.gameObject.activeSelf) movieLyrics.alpha = 0f;
                movieLyrics.gameObject.SetActive(true);
            }
            else if (!movieLyrics.gameObject.activeSelf) return;
            lyricsTween = DOTween.To(() => movieLyrics.alpha, value => movieLyrics.alpha = value,
                show ? 1f : 0f, duration).SetEase(Ease.Linear).SetUpdate(true)
                .SetTarget(movieLyrics).SetLink(gameObject);
            lyricsTween.OnComplete(() =>
            {
                lyricsTween = null;
                if (!show) LyricsDisable();
            });
        }
        private void StopLyricsFade()
        {
            lyricsTween?.Kill();
            lyricsTween = null;
        }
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
