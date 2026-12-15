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
        [SerializeField] private float pullHoldSeconds = 0.24f;

        [Header("Transform Recoil (Optional for Button Lever)")]
        [SerializeField] private bool animateTransformPull;
        [SerializeField] private float pullDropPixels = 42f;
        [SerializeField] private float pullSquashY = 0.48f;

        private Coroutine _animCoroutine;
        private Vector2 _restingAnchoredPos;
        private Vector3 _restingScale = Vector3.one;
        private bool _capturedRestingTransform;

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

            CaptureRestingTransform();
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

        public void Configure(
            Image targetImage,
            Sprite upSprite,
            Sprite downSprite,
            Button button,
            bool useTransformPull = false,
            float dropPixels = 42f,
            float squashY = 0.48f)
        {
            leverImage = targetImage;
            leverUpSprite = upSprite;
            leverDownSprite = downSprite;
            leverButton = button;
            animateTransformPull = useTransformPull;
            pullDropPixels = dropPixels;
            pullSquashY = squashY;
            CaptureRestingTransform();
        }

        private void CaptureRestingTransform()
        {
            if (leverImage == null || _capturedRestingTransform) return;
            _restingAnchoredPos = leverImage.rectTransform.anchoredPosition;
            _restingScale = leverImage.rectTransform.localScale;
            _capturedRestingTransform = true;
        }

        private void HandleClicked()
        {
            OnLeverPulled?.Invoke();
        }

        private IEnumerator PullRoutine()
        {
            CaptureRestingTransform();

            if (leverImage != null && leverDownSprite != null)
            {
                leverImage.sprite = leverDownSprite;
            }

            if (animateTransformPull && leverImage != null)
            {
                RectTransform rt = leverImage.rectTransform;
                const float downDur = 0.11f;
                float elapsed = 0f;
                while (elapsed < downDur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / downDur);
                    rt.anchoredPosition = Vector2.Lerp(_restingAnchoredPos, _restingAnchoredPos - new Vector2(0f, pullDropPixels), t);
                    rt.localScale = new Vector3(_restingScale.x, Mathf.Lerp(_restingScale.y, _restingScale.y * pullSquashY, t), _restingScale.z);
                    yield return null;
                }

                yield return new WaitForSeconds(pullHoldSeconds * 0.6f);

                const float upDur = 0.16f;
                elapsed = 0f;
                while (elapsed < upDur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / upDur);
                    float smooth = 1f - (1f - t) * (1f - t);
                    rt.anchoredPosition = Vector2.Lerp(_restingAnchoredPos - new Vector2(0f, pullDropPixels), _restingAnchoredPos, smooth);
                    rt.localScale = new Vector3(_restingScale.x, Mathf.Lerp(_restingScale.y * pullSquashY, _restingScale.y, smooth), _restingScale.z);
                    yield return null;
                }

                rt.anchoredPosition = _restingAnchoredPos;
                rt.localScale = _restingScale;
            }
            else
            {
                yield return new WaitForSeconds(pullHoldSeconds);
            }

            if (leverImage != null && leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }

            _animCoroutine = null;
        }
    }
}
