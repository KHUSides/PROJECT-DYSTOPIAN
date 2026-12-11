using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Dystopian.UI
{
    public sealed class ScreenUI : MonoBehaviour
    {
        public RectTransform miniMap, currentMap, indicator, mapNotice;
        public TMP_Text currentMapText, mapNoticeText;
        public CanvasGroup mapNoticeGroup;
        public RectTransform[] additionalHud = new RectTransform[0];
        public GameObject lobbyHud, gameplayHud;
        public UnityEvent onMiniMapTick = new UnityEvent();
        public UnityEvent onIndicatorTick = new UnityEvent();
        [Min(0f)] public float noticeFadeSeconds = .25f;
        public Vector2 hiddenOffset = new Vector2(0f, 350f);
        private RectTransform[] elements;
        private Vector2[] home;
        private Vector2[] exits;
        private Sequence motionTween, noticeTween;
        public bool IsShown { get; private set; } = true;
        public void Initialize()
        {
            if (elements != null) return;
            var items = new System.Collections.Generic.List<RectTransform> { miniMap, currentMap, indicator, mapNotice };
            items.AddRange(additionalHud);
            elements = items.ToArray();
            home = new Vector2[elements.Length];
            exits = new Vector2[elements.Length];
            for (int i = 0; i < elements.Length; i++)
            {
                home[i] = elements[i].anchoredPosition;
                exits[i] = elements[i].anchorMax.y < .5f ? Vector2.down * hiddenOffset.magnitude : hiddenOffset;
            }
            mapNoticeGroup.alpha = 0f;
            mapNotice.gameObject.SetActive(false);
        }
        public void SetLobby(bool lobby)
        {
            miniMap.gameObject.SetActive(!lobby);
            currentMap.gameObject.SetActive(!lobby);
            if (lobbyHud != null) lobbyHud.SetActive(lobby);
            if (gameplayHud != null) gameplayHud.SetActive(!lobby);
        }
        public void Tick()
        {
            if (!IsShown) return;
            onMiniMapTick.Invoke();
            onIndicatorTick.Invoke();
        }
        public void ShowCurrentMap() => currentMap.gameObject.SetActive(true);
        public void RefreshCurrentMap(string mapName) => currentMapText.text = mapName ?? string.Empty;
        public void HideCurrentMap() => currentMap.gameObject.SetActive(false);
        public void NoticeMap(string mapName, float holdSeconds)
        {
            noticeTween?.Kill();
            mapNoticeText.text = mapName ?? string.Empty;
            mapNoticeGroup.alpha = 0f;
            mapNotice.gameObject.SetActive(true);
            noticeTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            noticeTween.Append(mapNoticeGroup.DOFade(1f, noticeFadeSeconds));
            noticeTween.AppendInterval(Mathf.Max(0f, holdSeconds));
            noticeTween.Append(mapNoticeGroup.DOFade(0f, noticeFadeSeconds));
            noticeTween.OnComplete(() => { noticeTween = null; mapNotice.gameObject.SetActive(false); });
        }
        public void Out(float duration = .3f) => Move(false, duration);
        public void In(float duration = .3f) => Move(true, duration);
        private void Move(bool show, float duration)
        {
            Initialize();
            IsShown = show;
            motionTween?.Kill();
            motionTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            for (int i = 0; i < elements.Length; i++)
                motionTween.Join(elements[i].DOAnchorPos(home[i] + (show ? Vector2.zero : exits[i]), Mathf.Max(0f, duration)));
            motionTween.SetEase(Ease.InOutSine);
        }
        private void OnDisable()
        {
            motionTween?.Kill(); noticeTween?.Kill();
            if (elements == null) return;
            for (int i = 0; i < elements.Length; i++) elements[i].anchoredPosition = home[i];
            mapNotice.gameObject.SetActive(false);
            mapNoticeGroup.alpha = 0f;
            IsShown = true;
        }
    }
}
