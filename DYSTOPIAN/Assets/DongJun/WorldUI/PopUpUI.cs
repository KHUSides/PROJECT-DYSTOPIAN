using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Dystopian.UI
{
    public enum PopUpKind { Notice, Confirm, Warning }
    public sealed class PopUpUI : MonoBehaviour
    {
        public CanvasGroup panel;
        public Image kindImage;
        public TMP_Text messageText, agreeText, cancelText;
        public Button agreeButton, cancelButton;
        public Button backdropButton;
        private UnityAction agree, cancel;
        public bool IsOpen => panel.gameObject.activeSelf;
        private void Awake()
        {
            agreeButton.onClick.AddListener(Agree);
            cancelButton.onClick.AddListener(Cancel);
            backdropButton.onClick.AddListener(Cancel);
        }
        public void ShowPopUp(PopUpKind kind, string message, string agreeLabel, string cancelLabel,
            UnityAction onAgree = null, UnityAction onCancel = null)
        {
            HideImmediate();
            agree = onAgree; cancel = onCancel;
            messageText.text = message ?? string.Empty;
            agreeText.text = agreeLabel ?? "확인";
            cancelText.text = cancelLabel ?? "취소";
            cancelButton.gameObject.SetActive(kind != PopUpKind.Notice);
            kindImage.color = kind == PopUpKind.Warning ? new Color(.85f, .35f, .3f) : new Color(.25f, .55f, .85f);
            panel.gameObject.SetActive(true);
            panel.alpha = 0f;
            panel.DOFade(1f, .18f).SetUpdate(true);
        }
        public void Agree()
        {
            if (!IsOpen) return;
            var callback = agree;
            HideImmediate();
            callback?.Invoke();
        }
        public void Cancel()
        {
            if (!IsOpen) return;
            var callback = cancel;
            HideImmediate();
            callback?.Invoke();
        }
        public void HideImmediate()
        {
            if (panel == null) return;
            panel.DOKill();
            panel.gameObject.SetActive(false);
            agree = null; cancel = null;
        }
        private void OnDisable() => HideImmediate();
    }
}
