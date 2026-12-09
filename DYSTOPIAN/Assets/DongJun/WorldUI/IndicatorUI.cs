using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dystopian.UI
{
    public enum IndicatorMode { Hidden, Direction, Unknown, RemainingEnemies, BossAttacks }

    [DisallowMultipleComponent]
    public sealed class IndicatorUI : MonoBehaviour
    {
        public RectTransform arrow, information;
        public CanvasGroup arrowGroup, informationGroup;
        public TMP_Text caption, value;
        public Image patternFill;
        [Min(0f)] public float transitionSeconds = .2f;
        public IndicatorMode Mode { get; private set; } = IndicatorMode.Hidden;
        public int DisplayedCount { get; private set; }
        public float DirectionAngle { get; private set; }
        public bool NextAttackIsPattern { get; private set; }
        private bool initialized;
        private Sequence transition;
        private Tween ringTween;
        private float ringTarget = -1f;

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            arrowGroup.alpha = informationGroup.alpha = 0f;
            arrowGroup.blocksRaycasts = informationGroup.blocksRaycasts = false;
            patternFill.gameObject.SetActive(false);
        }
        public void PointTo(Transform actor, Vector3 destination, Camera view)
        {
            Initialize();
            if (actor == null || view == null) { Hide(); return; }
            Vector3 direction = destination - actor.position;
            Vector2 screenDirection = new Vector2(Vector3.Dot(direction, view.transform.right), Vector3.Dot(direction, view.transform.up));
            if (screenDirection.sqrMagnitude > .0001f)
                DirectionAngle = Mathf.Atan2(screenDirection.y, screenDirection.x) * Mathf.Rad2Deg;
            arrow.localRotation = Quaternion.Euler(0f, 0f, DirectionAngle);
            SetMode(IndicatorMode.Direction);
        }
        public void ShowUnknown() { SetMode(IndicatorMode.Unknown); value.text = "?"; caption.text = ""; }
        public void ShowRemaining(int count)
        {
            SetMode(IndicatorMode.RemainingEnemies);
            DisplayedCount = Mathf.Max(0, count); caption.text = "Remain :"; value.SetText("{0}", DisplayedCount);
        }
        public void ShowBossAttacks(int total, int patternInterval)
        {
            SetMode(IndicatorMode.BossAttacks);
            total = Mathf.Max(0, total); patternInterval = Mathf.Max(1, patternInterval);
            DisplayedCount = total;
            NextAttackIsPattern = (total + 1) % patternInterval == 0;
            float fill = patternInterval == 1 ? 1f : (float)(total % patternInterval) / (patternInterval - 1);
            caption.text = ""; value.SetText("{0}", total);
            if (!Mathf.Approximately(ringTarget, fill))
            {
                ringTarget = fill; ringTween?.Kill();
                ringTween = patternFill.DOFillAmount(fill, transitionSeconds).SetUpdate(true).SetLink(gameObject);
            }
        }
        public void Hide() => SetMode(IndicatorMode.Hidden);
        private void SetMode(IndicatorMode mode)
        {
            Initialize();
            if (Mode == mode) return;
            Mode = mode; NextAttackIsPattern = false;
            transition?.Kill(); ringTween?.Kill(); ringTween = null;
            patternFill.gameObject.SetActive(mode == IndicatorMode.BossAttacks);
            if (mode == IndicatorMode.BossAttacks) { patternFill.fillAmount = 0f; ringTarget = -1f; }
            bool direction = mode == IndicatorMode.Direction;
            bool info = mode != IndicatorMode.Hidden && !direction;
            if (direction) arrow.anchoredPosition = Vector2.up * 28f;
            if (info) information.anchoredPosition = Vector2.up * 28f;
            transition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            transition.Join(arrowGroup.DOFade(direction ? 1f : 0f, transitionSeconds));
            transition.Join(arrow.DOAnchorPos(direction ? Vector2.zero : Vector2.down * 28f, transitionSeconds));
            transition.Join(informationGroup.DOFade(info ? 1f : 0f, transitionSeconds));
            transition.Join(information.DOAnchorPos(info ? Vector2.zero : Vector2.down * 28f, transitionSeconds));
            transition.SetEase(Ease.OutSine);
        }
        private void OnDisable() { transition?.Kill(); ringTween?.Kill(); initialized = false; Mode = IndicatorMode.Hidden; }
    }
}
