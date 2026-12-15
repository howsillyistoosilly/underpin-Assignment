using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnderpinSlot.Audio;
using UnderpinSlot.Bonus;
using UnderpinSlot.Data;
using UnderpinSlot.Reels;
using UnderpinSlot.UI;

namespace UnderpinSlot.Core
{
    /// <summary>
    /// Top-level coordinator that wires RNG, Economy, Reels, Bonus Features, Audio, and UI.
    /// </summary>
    public class SlotGameController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private SlotMachineConfig config;

        [Header("Scene References")]
        [SerializeField] private ReelStripView[] reels;
        [SerializeField] private LeverAnimator leverAnimator;
        [SerializeField] private LeverAnimator buttonLeverAnimator;
        [SerializeField] private SlotHudView hudView;
        [SerializeField] private PopupModalView popupView;
        [SerializeField] private WinBannerAnimator winBanner;
        [SerializeField] private SlotAudioController audioController;
        [SerializeField] private AnimatedBackgroundController animatedBackground;

        private CryptoRandomNumberGenerator _cryptoRng;
        private WeightedSymbolSelector _symbolSelector;
        private PaytableEvaluator _paytableEvaluator;
        private PlayerWallet _wallet;
        private BonusFeatureManager _bonusManager;
        private SpinHistoryTracker _historyTracker;

        private int _betIndex;
        private int _pendingReelsRemaining;
        private int _activeSpinBet;
        private bool _activeSpinWasFree;
        private float _activeSpinMultiplier = 1f;
        private SlotSymbolData[] _plannedOutcomes;

        public SlotGameState State { get; private set; } = SlotGameState.Idle;
        public int CurrentBet => config.BetOptions[_betIndex];

        private void Awake()
        {
            _cryptoRng = new CryptoRandomNumberGenerator();
            _symbolSelector = new WeightedSymbolSelector(_cryptoRng, config.Symbols);
            _paytableEvaluator = new PaytableEvaluator();
            _wallet = new PlayerWallet(config.StartingCredits);
            _bonusManager = new BonusFeatureManager(config.FreeSpinMultiplier, config.StreakMultipliers);
            _historyTracker = new SpinHistoryTracker(15);

            _wallet.OnBalanceChanged += HandleBalanceChanged;
            _bonusManager.OnBonusStateChanged += RefreshHud;

            if (leverAnimator != null)
            {
                leverAnimator.OnLeverPulled += RequestSpin;
            }

            if (buttonLeverAnimator != null)
            {
                buttonLeverAnimator.OnLeverPulled += RequestSpin;
            }

            if (animatedBackground != null)
            {
                animatedBackground.InitializeSymbols(config.Symbols);
            }

            if (hudView != null)
            {
                hudView.OnSpinClicked += RequestSpin;
                hudView.OnBetPrevClicked += HandleBetPrev;
                hudView.OnBetNextClicked += HandleBetNext;
                hudView.OnPaytableClicked += OpenPaytablePopup;
                hudView.OnHistoryClicked += OpenHistoryPopup;
                hudView.OnResetClicked += RequestResetSession;
                hudView.OnMuteClicked += ToggleMute;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].Initialize(config.Symbols, i % config.Symbols.Count);
                reels[i].OnReelStopped += HandleReelStopped;
            }
        }

        private void Start()
        {
            RefreshHud();
            SetState(SlotGameState.Idle);
        }

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            // Support Space / Enter spin and Left / Right bet cycling when idle.
            if (State == SlotGameState.Idle)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    RequestSpin();
                }
                else if (Keyboard.current.leftArrowKey.wasPressedThisFrame ||
                         Keyboard.current.aKey.wasPressedThisFrame)
                {
                    ChangeBet(-1);
                }
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                         Keyboard.current.dKey.wasPressedThisFrame)
                {
                    ChangeBet(1);
                }
            }
            else if (State == SlotGameState.PopupOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                popupView?.Hide();
                SetState(SlotGameState.Idle);
            }
        }

        private void OnDestroy()
        {
            if (_wallet != null)
            {
                _wallet.OnBalanceChanged -= HandleBalanceChanged;
            }

            if (_bonusManager != null)
            {
                _bonusManager.OnBonusStateChanged -= RefreshHud;
            }

            if (leverAnimator != null)
            {
                leverAnimator.OnLeverPulled -= RequestSpin;
            }

            if (buttonLeverAnimator != null)
            {
                buttonLeverAnimator.OnLeverPulled -= RequestSpin;
            }

            if (hudView != null)
            {
                hudView.OnSpinClicked -= RequestSpin;
                hudView.OnBetPrevClicked -= HandleBetPrev;
                hudView.OnBetNextClicked -= HandleBetNext;
                hudView.OnPaytableClicked -= OpenPaytablePopup;
                hudView.OnHistoryClicked -= OpenHistoryPopup;
                hudView.OnResetClicked -= RequestResetSession;
                hudView.OnMuteClicked -= ToggleMute;
            }

            if (reels != null)
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] != null)
                    {
                        reels[i].OnReelStopped -= HandleReelStopped;
                    }
                }
            }

            _cryptoRng?.Dispose();
        }

        private void HandleBetPrev() => ChangeBet(-1);
        private void HandleBetNext() => ChangeBet(1);

        /// <summary>
        /// Cycles bet selection (-1 for lower bet, +1 for higher bet) while idle.
        /// </summary>
        public void ChangeBet(int delta)
        {
            if (State != SlotGameState.Idle)
            {
                return;
            }

            int count = config.BetOptions.Length;
            _betIndex = (_betIndex + delta + count) % count;
            audioController?.PlayButtonClick();
            RefreshHud();
        }

        /// <summary>
        /// Validates credits/free spins, draws RNG outcomes, and starts staggered reel animations.
        /// </summary>
        public void RequestSpin()
        {
            if (State != SlotGameState.Idle)
            {
                return;
            }

            bool isFreeSpin = _bonusManager.HasFreeSpins;
            int bet = CurrentBet;

            if (!isFreeSpin && !_wallet.CanAfford(bet))
            {
                // Step down to highest affordable bet if player still has enough for a smaller wager.
                if (TrySelectHighestAffordableBet())
                {
                    bet = CurrentBet;
                    RefreshHud();
                }
                else
                {
                    ShowRefillPrompt();
                    return;
                }
            }

            if (isFreeSpin)
            {
                _bonusManager.TryConsumeFreeSpin();
            }
            else
            {
                _wallet.TryDeduct(bet);
            }

            _activeSpinBet = bet;
            _activeSpinWasFree = isFreeSpin;
            _activeSpinMultiplier = _bonusManager.GetEffectiveMultiplier(isFreeSpin);

            // Draw fair, independent outcomes up-front via cryptographic RNG.
            _plannedOutcomes = _symbolSelector.SelectForReels(reels.Length);
            _pendingReelsRemaining = reels.Length;

            SetState(SlotGameState.Spinning);
            winBanner?.ShowSpinning(isFreeSpin, _activeSpinMultiplier);
            leverAnimator?.PlayPullAnimation();
            buttonLeverAnimator?.PlayPullAnimation();
            audioController?.PlaySpinStart();

            for (int i = 0; i < reels.Length; i++)
            {
                float duration = config.FirstReelSpinDuration + (i * config.ReelStopStagger);
                reels[i].StartSpin(
                    _plannedOutcomes[i],
                    duration,
                    config.MaxScrollSpeedSymbolsPerSec,
                    config.SettleDuration,
                    config.SettleOvershootPixels,
                    () => audioController?.PlayReelTick());
            }
        }

        public void OpenPaytablePopup()
        {
            if (State != SlotGameState.Idle || popupView == null)
            {
                return;
            }

            audioController?.PlayButtonClick();
            SetState(SlotGameState.PopupOpen);
            popupView.ShowInfo(
                "PAYTABLE & BONUS RULES",
                BuildPaytableDescription(),
                () =>
                {
                    audioController?.PlayButtonClick();
                    SetState(SlotGameState.Idle);
                });
        }

        public void OpenHistoryPopup()
        {
            if (State != SlotGameState.Idle || popupView == null)
            {
                return;
            }

            audioController?.PlayButtonClick();
            SetState(SlotGameState.PopupOpen);
            popupView.ShowInfo(
                "WIN HISTORY",
                _historyTracker != null ? _historyTracker.BuildFormattedReport() : "No spins yet.",
                () =>
                {
                    audioController?.PlayButtonClick();
                    SetState(SlotGameState.Idle);
                });
        }

        public void RequestResetSession()
        {
            if (State != SlotGameState.Idle || popupView == null)
            {
                return;
            }

            audioController?.PlayButtonClick();
            SetState(SlotGameState.PopupOpen);
            popupView.ShowConfirm(
                "RESET SESSION?",
                $"Reset credits to {config.StartingCredits:N0}G and clear bonus streak?",
                onYes: () =>
                {
                    audioController?.PlayButtonClick();
                    _wallet.Reset(config.StartingCredits);
                    _bonusManager.Reset();
                    _historyTracker?.Clear();
                    winBanner?.ShowIdle();
                    hudView?.SetLastWin(0);
                    SetState(SlotGameState.Idle);
                    RefreshHud();
                },
                onNo: () =>
                {
                    audioController?.PlayButtonClick();
                    SetState(SlotGameState.Idle);
                });
        }

        public void ToggleMute()
        {
            audioController?.ToggleMute();
            if (audioController != null && !audioController.IsMuted)
            {
                audioController.PlayButtonClick();
            }

            RefreshHud();
        }

        private bool TrySelectHighestAffordableBet()
        {
            for (int i = config.BetOptions.Length - 1; i >= 0; i--)
            {
                if (_wallet.CanAfford(config.BetOptions[i]))
                {
                    _betIndex = i;
                    return true;
                }
            }

            return false;
        }

        public void ConfigureReferences(
            SlotMachineConfig machineConfig,
            ReelStripView[] reelViews,
            LeverAnimator lever,
            SlotHudView hud,
            PopupModalView popup,
            WinBannerAnimator banner,
            SlotAudioController audio,
            AnimatedBackgroundController background = null,
            LeverAnimator buttonLever = null)
        {
            config = machineConfig;
            reels = reelViews;
            leverAnimator = lever;
            hudView = hud;
            popupView = popup;
            winBanner = banner;
            audioController = audio;
            animatedBackground = background;
            buttonLeverAnimator = buttonLever;
        }

        private void HandleReelStopped(ReelStripView reel, SlotSymbolData symbol)
        {
            audioController?.PlayReelStop();
            _pendingReelsRemaining--;

            if (_pendingReelsRemaining <= 0)
            {
                EvaluateCompletedSpin();
            }
        }

        private void EvaluateCompletedSpin()
        {
            SetState(SlotGameState.Evaluating);

            SpinResult result = _paytableEvaluator.Evaluate(
                _plannedOutcomes,
                _activeSpinBet,
                _activeSpinMultiplier,
                _activeSpinWasFree);

            if (result.IsWin)
            {
                _wallet.AddCredits(result.TotalPayout);
                animatedBackground?.TriggerWinBoost(result.IsJackpot);

                for (int i = 0; i < reels.Length; i++)
                {
                    reels[i].PlayWinPulse();
                }

                if (result.IsJackpot)
                {
                    audioController?.PlayJackpotFanfare();
                }
                else if (result.FreeSpinsAwarded > 0)
                {
                    audioController?.PlayBonusTrigger();
                }
                else
                {
                    audioController?.PlayWinChime();
                }
            }

            _bonusManager.RecordSpinOutcome(result.IsWin, result.FreeSpinsAwarded);
            _historyTracker?.RecordSpin(_plannedOutcomes, result);
            winBanner?.ShowResult(result, _bonusManager.CurrentStreakMultiplier);
            hudView?.SetLastWin(result.IsWin ? result.TotalPayout : 0);

            SetState(SlotGameState.Idle);
            RefreshHud();

            // Prompt refill automatically if the player can no longer cover the minimum bet and has no free spins.
            int minBet = config.BetOptions[0];
            if (!_bonusManager.HasFreeSpins && !_wallet.CanAfford(minBet))
            {
                ShowRefillPrompt();
            }
        }

        private void ShowRefillPrompt()
        {
            if (popupView == null)
            {
                _wallet.Reset(config.StartingCredits);
                return;
            }

            SetState(SlotGameState.PopupOpen);
            popupView.ShowConfirm(
                "OUT OF CREDITS!",
                $"Your balance is too low to spin.\nRefill {config.StartingCredits:N0}G to continue?",
                onYes: () =>
                {
                    audioController?.PlayButtonClick();
                    _wallet.Reset(config.StartingCredits);
                    _bonusManager.Reset();
                    winBanner?.ShowIdle();
                    SetState(SlotGameState.Idle);
                    RefreshHud();
                },
                onNo: () =>
                {
                    audioController?.PlayButtonClick();
                    SetState(SlotGameState.Idle);
                    RefreshHud();
                });
        }

        private void HandleBalanceChanged(int newBalance)
        {
            RefreshHud();
        }

        private void SetState(SlotGameState newState)
        {
            State = newState;
            bool canInteract = newState == SlotGameState.Idle;
            hudView?.SetInteractable(canInteract);
            leverAnimator?.SetInteractable(canInteract);
            buttonLeverAnimator?.SetInteractable(canInteract);
        }

        private void RefreshHud()
        {
            if (hudView == null || _wallet == null || _bonusManager == null)
            {
                return;
            }

            hudView.UpdateState(
                credits: _wallet.Balance,
                currentBet: CurrentBet,
                freeSpins: _bonusManager.FreeSpinsRemaining,
                streakMultiplier: _bonusManager.CurrentStreakMultiplier,
                isMuted: audioController != null && audioController.IsMuted);

            if (_historyTracker != null)
            {
                hudView.SetHistoryCount(_historyTracker.TotalSpins, _historyTracker.TotalWins);
            }
        }

        private string BuildPaytableDescription()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("HOW TO WIN");
            sb.AppendLine("  Match all 3 symbols across the center payline.");
            sb.AppendLine();
            sb.AppendLine("PAYOUTS (3 OF A KIND)");

            for (int i = config.Symbols.Count - 1; i >= 0; i--)
            {
                SlotSymbolData s = config.Symbols[i];
                string bonusNote = s.FreeSpinsOnWin > 0 ? $"  +  {s.FreeSpinsOnWin} Free Spins" : string.Empty;
                string jackpotNote = s.IsJackpotSymbol ? "  [JACKPOT]" : string.Empty;
                sb.AppendLine($"  • {s.DisplayName}:  {s.ThreeOfAKindMultiplier}x Bet{bonusNote}{jackpotNote}");
            }

            sb.AppendLine();
            sb.AppendLine("BONUS FEATURES");
            sb.AppendLine($"  • Free Spins:  0G wager & automatic {config.FreeSpinMultiplier:0.#}x payout multiplier.");
            sb.AppendLine("  • Win Streak:  Consecutive wins scale multiplier (1x -> 1.5x -> 2x -> 3x).");
            sb.AppendLine();
            sb.Append("CONTROLS:  Space/Enter = Spin  |  Left/Right = Bet  |  Esc = Close");
            return sb.ToString();
        }
    }
}
