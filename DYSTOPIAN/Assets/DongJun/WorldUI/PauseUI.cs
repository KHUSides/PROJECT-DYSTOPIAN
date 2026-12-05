using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Dystopian.UI
{
    public sealed class PauseUI : MonoBehaviour
    {
        public Button pauseButton, hubButton, settingsButton, resumeButton, offButton, outButton;
        public RectTransform pauseHub;
        public TMP_Text hubIcon;
        public CanvasGroup pauseButtonGroup, hubGroup, menuGroup, bgFader;
        public Button backdropButton;
        public Button confirmationBackdrop;
        public CanvasGroup settingsButtonChild, offOrOutButtonChild, syncAdjustChild;
        public CanvasGroup confirmationPanel, gameSettingsChild, keySettingsChild;
        public Button settingsBack, confirmationAgree, confirmationCancel, syncButton, syncBack;
        public Button exitYes, exitNo, gameSettingsButton, keySettingsButton, gameSettingsBack, keySettingsBack;
        public TMP_Text confirmationText, exitHintText, countDownUI, syncOffsetLabel;
        public Slider syncOffset;
        public UnityEvent onEnterSyncAdjust = new UnityEvent();
        public UnityEvent onEnterGameSettings = new UnityEvent();
        public UnityEvent onEnterKeySettings = new UnityEvent();
        public UnityEvent<float> onSyncOffsetChanged = new UnityEvent<float>();
        [Min(.01f)] public float animationDuration = .18f;
        public Vector2 settingsPosition = new Vector2(-202f, -205.5f);
        public Vector2 resumePosition = new Vector2(0f, -287.5f);
        public Vector2 exitPosition = new Vector2(202f, -205.5f);
        public Vector2 hubPosition = Vector2.zero;
        public Vector2 foldedPosition = new Vector2(0f, -80f);
        public bool HasOpenChild => activeChild != null || activePage != null;
        private Sequence menuTween, childTween, pageTween;
        private Tween fadeTween, countdownTween, hubTween;
        private CanvasGroup activeChild, activePage;
        private readonly Dictionary<CanvasGroup, Vector2> childHomes = new Dictionary<CanvasGroup, Vector2>();
        private WorldUIManager manager;
        private bool lobby;
        private CanvasGroup[] Children => new[] { settingsButtonChild, offOrOutButtonChild };
        private CanvasGroup[] Pages => new[] { syncAdjustChild, confirmationPanel, gameSettingsChild, keySettingsChild };
        private Vector2 HubHidden => hubPosition + Vector2.up * pauseHub.rect.height * .5f;

        public void Initialize(WorldUIManager owner)
        {
            manager = owner;
            foreach (var child in Children) childHomes[child] = ((RectTransform)child.transform).anchoredPosition;
            pauseButton.onClick.AddListener(HandlePauseButton);
            hubButton.onClick.AddListener(HandlePauseButton);
            backdropButton.onClick.AddListener(Back);
            settingsButton.onClick.AddListener(ShowSettingsButtonChild);
            resumeButton.onClick.AddListener(() => { HideChildrenImmediate(); manager.Resume(); });
            offButton.onClick.AddListener(manager.RequestOff);
            outButton.onClick.AddListener(manager.RequestOut);
            settingsBack.onClick.AddListener(HideChildren);
            confirmationAgree.onClick.AddListener(manager.ConfirmExit);
            confirmationCancel.onClick.AddListener(ClosePage);
            confirmationBackdrop.onClick.AddListener(ClosePage);
            exitYes.onClick.AddListener(ShowExitConfirmation);
            exitNo.onClick.AddListener(HideChildren);
            syncButton.onClick.AddListener(EnterSyncAdjust);
            syncBack.onClick.AddListener(ClosePage);
            gameSettingsButton.onClick.AddListener(EnterGameSettings);
            keySettingsButton.onClick.AddListener(EnterKeySettings);
            gameSettingsBack.onClick.AddListener(ClosePage);
            keySettingsBack.onClick.AddListener(ClosePage);
            syncOffset.onValueChanged.AddListener(SetSyncOffset);
            SetSyncOffset(syncOffset.value);
            HideImmediate();
        }
        private void HandlePauseButton()
        {
            if (!manager.CanPause) return;
            if (manager.State == WorldUIState.CountingDown) manager.Repause();
            else if (manager.State == WorldUIState.Paused)
            {
                if (HasOpenChild) Back(); else manager.Resume();
            }
            else manager.Pause();
        }
        public void SetLobby(bool value)
        {
            bool changed = lobby != value;
            lobby = value;
            offButton.gameObject.SetActive(lobby);
            outButton.gameObject.SetActive(!lobby);
            if (changed && menuGroup.gameObject.activeSelf)
            {
                menuTween?.Kill();
                settingsButton.GetComponent<RectTransform>().anchoredPosition = settingsPosition;
                resumeButton.GetComponent<RectTransform>().anchoredPosition = resumePosition;
                (lobby ? offButton : outButton).GetComponent<RectTransform>().anchoredPosition = exitPosition;
                menuGroup.alpha = 1f;
                SetMenuInteractable(true);
                HideChildrenImmediate();
            }
        }
        public void Pause()
        {
            countdownTween?.Kill();
            countDownUI.gameObject.SetActive(false);
            hubIcon.gameObject.SetActive(true);
            HideChildrenImmediate();
            bgFader.gameObject.SetActive(true);
            bgFader.DOKill();
            bgFader.DOFade(1f, animationDuration).SetUpdate(true);
            ShowInitialButton();
        }
        public TMP_Text Resume()
        {
            HideChildrenImmediate();
            HideInitialButton();
            hubIcon.gameObject.SetActive(false);
            countDownUI.text = "3";
            countDownUI.gameObject.SetActive(true);
            return countDownUI;
        }
        public void ResumeWithoutCountdown()
        {
            HideChildrenImmediate();
            countDownUI.gameObject.SetActive(false);
            HideInitialButton(HideHub);
            FadeBackgroundOut();
        }
        public void ResumeComplete()
        {
            countDownUI.gameObject.SetActive(false);
            countdownTween?.Kill();
            HideHub();
            FadeBackgroundOut();
        }
        private void FadeBackgroundOut()
        {
            bgFader.DOKill();
            bgFader.DOFade(0f, animationDuration).SetUpdate(true)
                .OnComplete(() => bgFader.gameObject.SetActive(false));
        }
        private void HideHub()
        {
            hubTween?.Kill();
            hubTween = pauseHub.DOAnchorPos(HubHidden, animationDuration).SetUpdate(true)
                .OnComplete(() => hubGroup.gameObject.SetActive(false));
        }
        public void ShowInitialButton()
        {
            menuTween?.Kill(); hubTween?.Kill();
            hubGroup.gameObject.SetActive(true);
            hubGroup.alpha = 1f;
            menuGroup.gameObject.SetActive(true);
            SetLobby(lobby);
            SetMenuInteractable(false);
            menuTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            menuTween.Append(pauseHub.DOAnchorPos(hubPosition, animationDuration).SetEase(Ease.OutCubic));
            menuTween.Append(menuGroup.DOFade(1f, animationDuration));
            menuTween.Join(settingsButton.GetComponent<RectTransform>().DOAnchorPos(settingsPosition, animationDuration).SetEase(Ease.OutCubic));
            menuTween.Join(resumeButton.GetComponent<RectTransform>().DOAnchorPos(resumePosition, animationDuration).SetEase(Ease.OutCubic));
            menuTween.Join((lobby ? offButton : outButton).GetComponent<RectTransform>().DOAnchorPos(exitPosition, animationDuration).SetEase(Ease.OutCubic));
            menuTween.OnComplete(() => SetMenuInteractable(true));
        }
        public void HideInitialButton() => HideInitialButton(null);
        private void HideInitialButton(Action completed)
        {
            menuTween?.Kill();
            SetMenuInteractable(false);
            menuTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            foreach (var button in new[] { settingsButton, resumeButton, offButton, outButton })
                menuTween.Join(button.GetComponent<RectTransform>().DOAnchorPos(foldedPosition, animationDuration).SetEase(Ease.InCubic));
            menuTween.Join(menuGroup.DOFade(0f, animationDuration));
            menuTween.OnComplete(() => { menuGroup.gameObject.SetActive(false); completed?.Invoke(); });
        }
        private void SetMenuInteractable(bool value)
        {
            menuGroup.interactable = value;
            menuGroup.blocksRaycasts = value;
        }
        public void PulseCountdown()
        {
            countdownTween?.Kill();
            countDownUI.rectTransform.localScale = Vector3.one * 1.15f;
            countdownTween = countDownUI.rectTransform.DOScale(1f, .16f).SetUpdate(true);
        }
        private void ShowChild(CanvasGroup child, Vector2 origin)
        {
            HideChildrenImmediate();
            activeChild = child;
            child.gameObject.SetActive(true);
            child.alpha = 0f;
            child.blocksRaycasts = true;
            var rect = (RectTransform)child.transform;
            rect.anchoredPosition = origin;
            rect.localScale = Vector3.one * .5f;
            childTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            childTween.Join(rect.DOAnchorPos(childHomes[child], animationDuration).SetEase(Ease.OutCubic));
            childTween.Join(rect.DOScale(1f, animationDuration));
            childTween.Join(child.DOFade(1f, animationDuration));
        }
        public void ShowSettingsButtonChild()
        {
            if (activeChild == settingsButtonChild) { HideChildren(); return; }
            ShowChild(settingsButtonChild, settingsPosition);
        }
        public void HideSettingsButtonChild() => HideChildren();
        public void ShowOffOrOutButtonChild(string message)
        {
            if (activeChild == offOrOutButtonChild) { HideChildren(); return; }
            exitHintText.text = message;
            confirmationText.text = message;
            ShowChild(offOrOutButtonChild, exitPosition);
        }
        public void HideOffOrOutButtonChild() => HideChildren();
        private void ShowExitConfirmation() => ShowPage(confirmationPanel);
        public void Back()
        {
            if (activePage != null) ClosePage(); else HideChildren();
        }
        public void HideChildren()
        {
            ClosePage();
            var child = activeChild;
            activeChild = null;
            if (child == null) return;
            childTween?.Kill();
            child.blocksRaycasts = false;
            var rect = (RectTransform)child.transform;
            var origin = child == settingsButtonChild ? settingsPosition : exitPosition;
            childTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            childTween.Join(rect.DOAnchorPos(origin, animationDuration).SetEase(Ease.InCubic));
            childTween.Join(rect.DOScale(.5f, animationDuration));
            childTween.Join(child.DOFade(0f, animationDuration));
            childTween.OnComplete(() => child.gameObject.SetActive(false));
        }
        private void HideChildrenImmediate()
        {
            childTween?.Kill(); pageTween?.Kill();
            activeChild = null; activePage = null;
            foreach (var child in Children)
            {
                child.gameObject.SetActive(false);
                if (childHomes.TryGetValue(child, out var home)) ((RectTransform)child.transform).anchoredPosition = home;
                child.transform.localScale = Vector3.one;
            }
            foreach (var page in Pages) page.gameObject.SetActive(false);
        }
        private void ShowPage(CanvasGroup page)
        {
            pageTween?.Kill();
            foreach (var other in Pages) other.gameObject.SetActive(false);
            activePage = page;
            page.gameObject.SetActive(true);
            page.alpha = 0f;
            page.blocksRaycasts = true;
            pageTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            pageTween.Append(page.DOFade(1f, animationDuration));
        }
        public void ClosePage()
        {
            var page = activePage;
            activePage = null;
            pageTween?.Kill();
            if (page == null) return;
            page.blocksRaycasts = false;
            pageTween = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            pageTween.Append(page.DOFade(0f, animationDuration));
            pageTween.OnComplete(() => page.gameObject.SetActive(false));
        }
        public void EnterSyncAdjust() { ShowPage(syncAdjustChild); onEnterSyncAdjust.Invoke(); }
        public void EnterGameSettings() { ShowPage(gameSettingsChild); onEnterGameSettings.Invoke(); }
        public void EnterKeySettings() { ShowPage(keySettingsChild); onEnterKeySettings.Invoke(); }
        private void SetSyncOffset(float milliseconds)
        {
            syncOffsetLabel.text = $"{milliseconds:+0;-0;0} ms";
            onSyncOffsetChanged.Invoke(milliseconds / 1000f);
        }
        public void FadeOut(float alpha, float duration = .2f) => FadeTo(alpha, duration);
        public void FadeIn(float alpha = 1f, float duration = .2f) => FadeTo(alpha, duration);
        private void FadeTo(float alpha, float duration)
        {
            fadeTween?.Kill();
            fadeTween = pauseButtonGroup.DOFade(Mathf.Clamp01(alpha), Mathf.Max(0f, duration)).SetUpdate(true);
        }
        public void SetPauseInteractable(bool value)
        {
            pauseButton.interactable = value;
            hubButton.interactable = value;
            pauseButtonGroup.interactable = value;
            pauseButtonGroup.blocksRaycasts = value;
        }
        public void HideImmediate()
        {
            if (pauseButton == null || bgFader == null || pauseHub == null) return;
            menuTween?.Kill(); fadeTween?.Kill(); countdownTween?.Kill(); hubTween?.Kill();
            bgFader.DOKill();
            bgFader.alpha = 0f;
            bgFader.gameObject.SetActive(false);
            menuGroup.gameObject.SetActive(false);
            menuGroup.alpha = 0f;
            SetMenuInteractable(false);
            foreach (var button in new[] { settingsButton, resumeButton, offButton, outButton })
                button.GetComponent<RectTransform>().anchoredPosition = foldedPosition;
            countDownUI.gameObject.SetActive(false);
            hubIcon.gameObject.SetActive(true);
            HideChildrenImmediate();
            pauseHub.anchoredPosition = HubHidden;
            hubGroup.gameObject.SetActive(false);
            pauseButtonGroup.alpha = 1f;
            SetPauseInteractable(true);
        }
        private void OnDisable() => HideImmediate();
    }
}
