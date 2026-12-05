using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Dystopian.UI
{
    [Serializable]
    public sealed class GameOverResult
    {
        public string reachedStage = "—";
        [Range(0f, 100f)] public float progressPercent;
        public int bestCombo;
        public int totalDamage;
        [TextArea] public string dialogue = "휴, 너 죽을 뻔했어.";
    }
    public enum GameOverPresentationState { Hidden, Covering, Covered, Revealing, Dialogue, AwaitingInput, Dismissing }

    // Game flow can move the player to the lobby at the fully covered boundary.
    public sealed class GameOverUI : MonoBehaviour
    {
        public CanvasGroup panel, resultsGroup, dialogueGroup;
        public RectTransform upperCover, lowerCover;
        public TMP_Text title, overTitle, result, stageValue, progressValue, comboValue, damageValue, dialogueText, continuePrompt;
        [Min(.01f)] public float coverSeconds = .45f;
        [Min(.01f)] public float revealSeconds = .65f;
        [Min(0f)] public float dialogueLeadSeconds = 1.2f;
        [Min(0f)] public float letterboxHeight = 197f;
        public UnityEvent onCovered = new UnityEvent();
        public UnityEvent onDialogueStarted = new UnityEvent();
        public UnityEvent onControlAvailable = new UnityEvent();
        public UnityEvent onDismissed = new UnityEvent();
        public GameOverPresentationState State { get; private set; }
        public bool CanDismiss => State == GameOverPresentationState.AwaitingInput;
        private Sequence transition;
        private GameOverResult currentResult = new GameOverResult();

        private void Update()
        {
            if (CanDismiss && Input.anyKeyDown) Dismiss();
        }
        private float HalfHeight => ((RectTransform)panel.transform).rect.height * .5f;
        private void ResizeCovers()
        {
            upperCover.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HalfHeight);
            lowerCover.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HalfHeight);
        }
        public void GameOver()
        {
            transition?.Kill();
            panel.gameObject.SetActive(true);
            panel.alpha = 1f;
            panel.interactable = true;
            panel.blocksRaycasts = true;
            ResizeCovers();
            resultsGroup.alpha = 0f;
            dialogueGroup.alpha = 0f;
            continuePrompt.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            upperCover.anchoredPosition = new Vector2(0f, HalfHeight);
            lowerCover.anchoredPosition = new Vector2(0f, -HalfHeight);
            State = GameOverPresentationState.Covering;
            transition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            transition.Join(upperCover.DOAnchorPosY(0f, coverSeconds).SetEase(Ease.InOutSine));
            transition.Join(lowerCover.DOAnchorPosY(0f, coverSeconds).SetEase(Ease.InOutSine));
            transition.OnComplete(() =>
            {
                transition = null;
                State = GameOverPresentationState.Covered;
                onCovered.Invoke();
            });
        }
        public void SetResult(GameOverResult data)
        {
            currentResult = data ?? new GameOverResult();
            title.text = "GAME";
            overTitle.text = "OVER";
            stageValue.text = string.IsNullOrEmpty(currentResult.reachedStage) ? "—" : currentResult.reachedStage;
            progressValue.text = Mathf.Clamp(currentResult.progressPercent, 0f, 100f).ToString("0.0") + "%";
            comboValue.text = Mathf.Max(0, currentResult.bestCombo).ToString("N0");
            damageValue.text = Mathf.Max(0, currentResult.totalDamage).ToString("N0");
            dialogueText.text = currentResult.dialogue ?? string.Empty;
        }
        public void Reveal(GameOverResult data)
        {
            if (State != GameOverPresentationState.Covered) return;
            transition?.Kill();
            SetResult(data);
            // The results already exist when the opening first exposes them.
            resultsGroup.alpha = 1f;
            State = GameOverPresentationState.Revealing;
            float inset = Mathf.Min(letterboxHeight, HalfHeight);
            transition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            transition.Join(upperCover.DOAnchorPosY(HalfHeight - inset, revealSeconds).SetEase(Ease.OutCubic));
            transition.Join(lowerCover.DOAnchorPosY(-HalfHeight + inset, revealSeconds).SetEase(Ease.OutCubic));
            transition.AppendCallback(() =>
            {
                State = GameOverPresentationState.Dialogue;
                dialogueGroup.alpha = 1f;
                onDialogueStarted.Invoke();
            });
            transition.AppendInterval(dialogueLeadSeconds);
            transition.OnComplete(() =>
            {
                transition = null;
                State = GameOverPresentationState.AwaitingInput;
                continuePrompt.gameObject.SetActive(true);
                onControlAvailable.Invoke();
            });
        }
        public void ShowResult(string text)
        {
            result.text = text ?? string.Empty;
            result.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (State == GameOverPresentationState.Hidden)
            {
                panel.gameObject.SetActive(true);
                panel.alpha = 1f;
                ResizeCovers();
                upperCover.anchoredPosition = Vector2.zero;
                lowerCover.anchoredPosition = Vector2.zero;
                State = GameOverPresentationState.Covered;
                Reveal(currentResult);
            }
        }
        public void Dismiss()
        {
            if (!CanDismiss) return;
            State = GameOverPresentationState.Dismissing;
            continuePrompt.gameObject.SetActive(false);
            transition?.Kill();
            transition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            transition.Join(resultsGroup.DOFade(0f, .25f));
            transition.Join(dialogueGroup.DOFade(0f, .25f));
            transition.Join(upperCover.DOAnchorPosY(HalfHeight, .4f).SetEase(Ease.InCubic));
            transition.Join(lowerCover.DOAnchorPosY(-HalfHeight, .4f).SetEase(Ease.InCubic));
            transition.OnComplete(() =>
            {
                transition = null;
                HideImmediate();
                onDismissed.Invoke();
            });
        }
        public void HideImmediate()
        {
            transition?.Kill();
            transition = null;
            State = GameOverPresentationState.Hidden;
            if (panel != null) panel.gameObject.SetActive(false);
        }
        private void OnDisable() => HideImmediate();
    }
}
