using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnderpinSlot.UI
{
    /// <summary>
    /// Reusable modal dialog using the provided popup frame and YES/NO buttons.
    /// Supports both confirmation prompts and single-button info dialogs (e.g., Paytable).
    /// </summary>
    public class PopupModalView : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;
        [SerializeField] private Button closeButton;

        private Action _onYes;
        private Action _onNo;

        private void Awake()
        {
            if (yesButton != null) yesButton.onClick.AddListener(HandleYes);
            if (noButton != null) noButton.onClick.AddListener(HandleNo);
            if (closeButton != null) closeButton.onClick.AddListener(HandleNo);

            Hide();
        }

        private void Start()
        {
            // Ensure modal stays hidden on initial frame if configured after Awake.
            if (_onYes == null && _onNo == null)
            {
                Hide();
            }
        }

        public void ShowConfirm(string title, string body, Action onYes, Action onNo)
        {
            _onYes = onYes;
            _onNo = onNo;

            if (titleText != null) titleText.text = title;
            if (bodyText != null)
            {
                bodyText.text = body;
                bodyText.alignment = TextAnchor.MiddleCenter;
                bodyText.fontSize = 28;
                bodyText.lineSpacing = 1.2f;
                bodyText.rectTransform.anchoredPosition = new Vector2(0f, 30f);
                bodyText.rectTransform.sizeDelta = new Vector2(800f, 220f);
            }

            if (yesButton != null) yesButton.gameObject.SetActive(true);
            if (noButton != null) noButton.gameObject.SetActive(true);
            if (rootPanel != null) rootPanel.SetActive(true);
        }

        public void ShowInfo(string title, string body, Action onClosed)
        {
            _onYes = onClosed;
            _onNo = onClosed;

            if (titleText != null) titleText.text = title;
            if (bodyText != null)
            {
                bodyText.text = body;
                bodyText.alignment = TextAnchor.MiddleLeft;
                bodyText.fontSize = 23;
                bodyText.lineSpacing = 1.28f;
                bodyText.rectTransform.anchoredPosition = new Vector2(0f, -24f);
                bodyText.rectTransform.sizeDelta = new Vector2(800f, 410f);
            }

            if (yesButton != null) yesButton.gameObject.SetActive(false);
            if (noButton != null) noButton.gameObject.SetActive(false);
            if (rootPanel != null) rootPanel.SetActive(true);
        }

        public void Hide()
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }

        public void Configure(
            GameObject root,
            Text title,
            Text body,
            Button yes,
            Button no,
            Button close)
        {
            rootPanel = root;
            titleText = title;
            bodyText = body;
            yesButton = yes;
            noButton = no;
            closeButton = close;
        }

        private void HandleYes()
        {
            Action callback = _onYes;
            Hide();
            callback?.Invoke();
        }

        private void HandleNo()
        {
            Action callback = _onNo;
            Hide();
            callback?.Invoke();
        }
    }
}
