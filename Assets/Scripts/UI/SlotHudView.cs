using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UnderpinSlot.UI
{
    /// <summary>
    /// Displays player bankroll, current bet, last win, bonus indicators (Free Spins & Streak),
    /// and forwards Spin / Bet / Paytable / Audio / Reset button interactions.
    /// </summary>
    public class SlotHudView : MonoBehaviour
    {
        [Header("Readouts")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text lastWinText;
        [SerializeField] private Text bonusBadgeText;
        [SerializeField] private Text spinButtonLabel;
        [SerializeField] private Text muteButtonLabel;
        [SerializeField] private Text historyButtonLabel;
        [SerializeField] private Text creditDeltaText;

        [Header("Interactive Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betPrevButton;
        [SerializeField] private Button betNextButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button historyButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button muteButton;

        private int _displayedCredits = -1;
        private int _lastObservedCredits = -1;
        private Coroutine _creditsCoroutine;
        private Coroutine _deltaCoroutine;
        private Vector2 _deltaStartPos;
        private bool _capturedDeltaPos;

        public event Action OnSpinClicked;
        public event Action OnBetPrevClicked;
        public event Action OnBetNextClicked;
        public event Action OnPaytableClicked;
        public event Action OnHistoryClicked;
        public event Action OnResetClicked;
        public event Action OnMuteClicked;

        private void Awake()
        {
            if (spinButton != null) spinButton.onClick.AddListener(() => OnSpinClicked?.Invoke());
            if (betPrevButton != null) betPrevButton.onClick.AddListener(() => OnBetPrevClicked?.Invoke());
            if (betNextButton != null) betNextButton.onClick.AddListener(() => OnBetNextClicked?.Invoke());
            if (paytableButton != null) paytableButton.onClick.AddListener(() => OnPaytableClicked?.Invoke());
            if (historyButton != null) historyButton.onClick.AddListener(() => OnHistoryClicked?.Invoke());
            if (resetButton != null) resetButton.onClick.AddListener(() => OnResetClicked?.Invoke());
            if (muteButton != null) muteButton.onClick.AddListener(() => OnMuteClicked?.Invoke());
        }

        public void SetInteractable(bool interactable)
        {
            if (spinButton != null) spinButton.interactable = interactable;
            if (betPrevButton != null) betPrevButton.interactable = interactable;
            if (betNextButton != null) betNextButton.interactable = interactable;
            if (paytableButton != null) paytableButton.interactable = interactable;
            if (historyButton != null) historyButton.interactable = interactable;
            if (resetButton != null) resetButton.interactable = interactable;
        }

        public void UpdateState(int credits, int currentBet, int freeSpins, float streakMultiplier, bool isMuted)
        {
            if (creditsText != null)
            {
                int delta = (_lastObservedCredits >= 0) ? (credits - _lastObservedCredits) : 0;
                _lastObservedCredits = credits;

                if (_displayedCredits < 0 || credits <= _displayedCredits || !gameObject.activeInHierarchy)
                {
                    if (_creditsCoroutine != null)
                    {
                        StopCoroutine(_creditsCoroutine);
                        _creditsCoroutine = null;
                    }

                    _displayedCredits = credits;
                    creditsText.text = $"{credits:N0}G";
                }
                else
                {
                    if (_creditsCoroutine != null)
                    {
                        StopCoroutine(_creditsCoroutine);
                    }

                    _creditsCoroutine = StartCoroutine(AnimateCreditsCountUp(_displayedCredits, credits));
                }

                if (delta != 0 && gameObject.activeInHierarchy)
                {
                    PlayCreditDelta(delta);
                }
            }

            if (betText != null)
            {
                betText.text = $"BET {currentBet}G";
            }

            if (spinButtonLabel != null)
            {
                spinButtonLabel.text = freeSpins > 0 ? $"FREE ({freeSpins})" : "SPIN";
            }

            if (bonusBadgeText != null)
            {
                if (freeSpins > 0)
                {
                    bonusBadgeText.text = $"FREE SPINS: {freeSpins}  |  2x BONUS";
                    bonusBadgeText.color = new Color(1f, 0.86f, 0.25f);
                }
                else if (streakMultiplier > 1.01f)
                {
                    bonusBadgeText.text = $"WIN STREAK: {streakMultiplier:0.#}x MULTIPLIER";
                    bonusBadgeText.color = new Color(0.45f, 1f, 0.65f);
                }
                else
                {
                    bonusBadgeText.text = "MATCH 3 SYMBOLS TO WIN";
                    bonusBadgeText.color = new Color(0.82f, 0.86f, 1f);
                }
            }

            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = isMuted ? "SFX: OFF" : "SFX: ON";
            }
        }

        public void SetLastWin(int amount)
        {
            if (lastWinText != null)
            {
                lastWinText.text = amount > 0 ? $"+{amount:N0}G" : "0G";
            }
        }

        public void SetHistoryCount(int totalSpins, int totalWins)
        {
            if (historyButtonLabel != null)
            {
                historyButtonLabel.text = totalSpins > 0
                    ? $"HISTORY ({totalWins}/{totalSpins})"
                    : "WIN HISTORY";
            }
        }

        public void Configure(
            Text credits,
            Text bet,
            Text lastWin,
            Text bonusBadge,
            Text spinLabel,
            Text muteLabel,
            Text historyLabel,
            Text creditDelta,
            Button spin,
            Button betPrev,
            Button betNext,
            Button paytable,
            Button history,
            Button reset,
            Button mute)
        {
            creditsText = credits;
            betText = bet;
            lastWinText = lastWin;
            bonusBadgeText = bonusBadge;
            spinButtonLabel = spinLabel;
            muteButtonLabel = muteLabel;
            historyButtonLabel = historyLabel;
            creditDeltaText = creditDelta;
            spinButton = spin;
            betPrevButton = betPrev;
            betNextButton = betNext;
            paytableButton = paytable;
            historyButton = history;
            resetButton = reset;
            muteButton = mute;

            if (creditDeltaText != null)
            {
                _deltaStartPos = creditDeltaText.rectTransform.anchoredPosition;
                _capturedDeltaPos = true;
                creditDeltaText.gameObject.SetActive(false);
            }
        }

        private void PlayCreditDelta(int delta)
        {
            if (_deltaCoroutine != null)
            {
                StopCoroutine(_deltaCoroutine);
            }

            _deltaCoroutine = StartCoroutine(AnimateCreditDeltaRoutine(delta));
        }

        private IEnumerator AnimateCreditDeltaRoutine(int delta)
        {
            bool isGain = delta > 0;
            Color accent = isGain ? new Color(0.42f, 1f, 0.58f, 1f) : new Color(1f, 0.42f, 0.48f, 1f);

            if (creditDeltaText != null)
            {
                if (!_capturedDeltaPos)
                {
                    _deltaStartPos = creditDeltaText.rectTransform.anchoredPosition;
                    _capturedDeltaPos = true;
                }

                creditDeltaText.gameObject.SetActive(true);
                creditDeltaText.text = isGain ? $"+{delta:N0}G" : $"{delta:N0}G";
                creditDeltaText.color = accent;
                creditDeltaText.rectTransform.anchoredPosition = _deltaStartPos;
                creditDeltaText.rectTransform.localScale = new Vector3(0.85f, 0.85f, 1f);
            }

            RectTransform creditsRt = creditsText != null ? creditsText.rectTransform : null;
            float duration = isGain ? 1.15f : 0.85f;
            float driftY = isGain ? 28f : -24f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - (1f - t) * (1f - t);

                // Quick scale punch/dip on the Credits readout during the first 0.28s.
                if (creditsRt != null && creditsText != null)
                {
                    float pulseT = Mathf.Clamp01(elapsed / 0.28f);
                    float wave = Mathf.Sin(pulseT * Mathf.PI);
                    float scale = isGain ? (1f + 0.16f * wave) : (1f - 0.08f * wave);
                    creditsRt.localScale = new Vector3(scale, scale, 1f);
                    creditsText.color = Color.Lerp(Color.white, accent, wave * 0.85f);
                }

                if (creditDeltaText != null)
                {
                    creditDeltaText.rectTransform.anchoredPosition = _deltaStartPos + new Vector2(0f, driftY * easeOut);
                    float popScale = t < 0.2f ? Mathf.Lerp(0.85f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 1f, (t - 0.2f) / 0.8f);
                    creditDeltaText.rectTransform.localScale = new Vector3(popScale, popScale, 1f);

                    Color c = accent;
                    c.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
                    creditDeltaText.color = c;
                }

                yield return null;
            }

            if (creditsRt != null && creditsText != null)
            {
                creditsRt.localScale = Vector3.one;
                creditsText.color = Color.white;
            }

            if (creditDeltaText != null)
            {
                creditDeltaText.gameObject.SetActive(false);
            }

            _deltaCoroutine = null;
        }

        private IEnumerator AnimateCreditsCountUp(int from, int to)
        {
            const float duration = 0.55f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - t) * (1f - t);
                _displayedCredits = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
                creditsText.text = $"{_displayedCredits:N0}G";
                yield return null;
            }

            _displayedCredits = to;
            creditsText.text = $"{to:N0}G";
            _creditsCoroutine = null;
        }
    }
}
