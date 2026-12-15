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

        [Header("Interactive Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betPrevButton;
        [SerializeField] private Button betNextButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button historyButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button muteButton;

        private int _displayedCredits = -1;
        private Coroutine _creditsCoroutine;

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
            spinButton = spin;
            betPrevButton = betPrev;
            betNextButton = betNext;
            paytableButton = paytable;
            historyButton = history;
            resetButton = reset;
            muteButton = mute;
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
