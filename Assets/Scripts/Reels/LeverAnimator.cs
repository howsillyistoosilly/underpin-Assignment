using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UnderpinSlot.Reels
{
    /// <summary>
    /// Animates the physical slot machine lever sprite between resting (up) and pulled (down) states
    /// and forwards click/pull events to trigger a spin.
    /// </summary>
    public class LeverAnimator : MonoBehaviour
    {
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;
        [SerializeField] private Button leverButton;
        [SerializeField] private float pullHoldSeconds = 0.22f;

        private Coroutine _animCoroutine;

        public event Action OnLeverPulled;

        private void Awake()
        {
            if (leverButton != null)
            {
                leverButton.onClick.AddListener(HandleClicked);
            }

            if (leverImage != null && leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }
        }

        private void OnDestroy()
        {
            if (leverButton != null)
            {
                leverButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (leverButton != null)
            {
                leverButton.interactable = interactable;
            }
        }

        /// <summary>
        /// Triggers the visual pull-and-release lever animation.
        /// </summary>
        public void PlayPullAnimation()
        {
            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_animCoroutine != null)
            {
                StopCoroutine(_animCoroutine);
            }

            _animCoroutine = StartCoroutine(PullRoutine());
        }

        public void Configure(Image targetImage, Sprite upSprite, Sprite downSprite, Button button)
        {
            leverImage = targetImage;
            leverUpSprite = upSprite;
            leverDownSprite = downSprite;
            leverButton = button;
        }

        private void HandleClicked()
        {
            OnLeverPulled?.Invoke();
        }

        private IEnumerator PullRoutine()
        {
            if (leverImage != null && leverDownSprite != null)
            {
                leverImage.sprite = leverDownSprite;
            }

            yield return new WaitForSeconds(pullHoldSeconds);

            if (leverImage != null && leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }

            _animCoroutine = null;
        }
    }
}
