using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnderpinSlot.Core;
using UnderpinSlot.Data;

namespace UnderpinSlot.UI
{
    /// <summary>
    /// Structured visual view for the Win History modal with summary KPI cards,
    /// symbol icons per spin, color-coded outcome badges, and scrollable rows.
    /// </summary>
    public class WinHistoryModalView : MonoBehaviour
    {
        [Serializable]
        public sealed class SummaryStatCard
        {
            public Text ValueText;
            public Image CardBackground;
            public Outline CardOutline;
        }

        [Serializable]
        public sealed class HistoryRowView
        {
            public GameObject Root;
            public Image RowBackground;
            public Outline RowOutline;
            public Text SpinNumberText;
            public Image WagerBadgeBg;
            public Text WagerBadgeText;
            public Image[] ReelIcons;
            public Text SymbolsLabel;
            public Image OutcomeBadgeBg;
            public Text OutcomeBadgeText;
        }

        [Header("Summary KPI Cards")]
        [SerializeField] private SummaryStatCard totalSpinsCard;
        [SerializeField] private SummaryStatCard winsRateCard;
        [SerializeField] private SummaryStatCard bestWinCard;
        [SerializeField] private SummaryStatCard netProfitCard;

        [Header("Table & Scroll")]
        [SerializeField] private GameObject emptyStateCard;
        [SerializeField] private GameObject tableContainer;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform scrollContent;
        [SerializeField] private Text footerHintText;
        [SerializeField] private HistoryRowView[] rows;

        private const float RowStep = 51f;
        private const float ContentTopPadding = 6f;

        private static readonly Color SpinsCardColor = new Color(0.56f, 0.84f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.85f, 0.32f);
        private static readonly Color JackpotColor = new Color(1f, 0.56f, 0.22f);
        private static readonly Color WinGreenColor = new Color(0.42f, 0.96f, 0.64f);
        private static readonly Color LossRedColor = new Color(1f, 0.50f, 0.52f);
        private static readonly Color NeutralMutedColor = new Color(0.72f, 0.76f, 0.88f);

        private static readonly Color RowEvenBg = new Color(0.06f, 0.04f, 0.18f, 0.84f);
        private static readonly Color RowOddBg = new Color(0.09f, 0.06f, 0.24f, 0.84f);
        private static readonly Color RowWinBg = new Color(0.11f, 0.09f, 0.30f, 0.94f);
        private static readonly Color RowJackpotBg = new Color(0.20f, 0.11f, 0.26f, 0.96f);

        private static readonly Color RowDefaultOutline = new Color(0.45f, 0.35f, 0.85f, 0.30f);
        private static readonly Color RowWinOutline = new Color(0.86f, 0.72f, 0.28f, 0.70f);
        private static readonly Color RowJackpotOutline = new Color(1f, 0.62f, 0.20f, 0.92f);

        private static readonly Color FreeTagBg = new Color(0.10f, 0.36f, 0.28f, 0.95f);
        private static readonly Color PaidTagBg = new Color(0.14f, 0.12f, 0.34f, 0.95f);

        private static readonly Color OutcomeJackpotBg = new Color(0.48f, 0.22f, 0.08f, 0.96f);
        private static readonly Color OutcomeWinBg = new Color(0.12f, 0.36f, 0.22f, 0.95f);
        private static readonly Color OutcomeLossBg = new Color(0.12f, 0.10f, 0.24f, 0.78f);

        public void Configure(
            SummaryStatCard spinsCard,
            SummaryStatCard winsCard,
            SummaryStatCard bestCard,
            SummaryStatCard netCard,
            GameObject emptyCard,
            GameObject tableRoot,
            ScrollRect scroller,
            RectTransform contentRect,
            Text footerText,
            HistoryRowView[] rowViews)
        {
            totalSpinsCard = spinsCard;
            winsRateCard = winsCard;
            bestWinCard = bestCard;
            netProfitCard = netCard;
            emptyStateCard = emptyCard;
            tableContainer = tableRoot;
            scrollRect = scroller;
            scrollContent = contentRect;
            footerHintText = footerText;
            rows = rowViews;
        }

        public void Render(SpinHistoryTracker tracker)
        {
            if (tracker == null)
            {
                return;
            }

            UpdateSummaryCards(tracker);

            IReadOnlyList<SpinHistoryEntry> entries = tracker.Entries;
            bool hasEntries = entries != null && entries.Count > 0;

            if (emptyStateCard != null) emptyStateCard.SetActive(!hasEntries);
            if (tableContainer != null) tableContainer.SetActive(hasEntries);

            if (footerHintText != null)
            {
                footerHintText.text = !hasEntries
                    ? "Your last 15 spins will appear here with reels, wagers & multipliers."
                    : entries.Count > 6
                        ? $"Showing latest {entries.Count} spins  •  Scroll down for earlier spins"
                        : $"Showing all {entries.Count} recorded spin{(entries.Count == 1 ? string.Empty : "s")}  •  Verified by Cryptographic RNG";
            }

            if (!hasEntries || rows == null)
            {
                return;
            }

            int visibleCount = Mathf.Min(entries.Count, rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                HistoryRowView row = rows[i];
                if (row == null || row.Root == null)
                {
                    continue;
                }

                if (i >= visibleCount)
                {
                    row.Root.SetActive(false);
                    continue;
                }

                row.Root.SetActive(true);
                BindRow(row, entries[i], i);
            }

            if (scrollContent != null)
            {
                float height = Mathf.Max(320f, ContentTopPadding + (visibleCount * RowStep));
                scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x, height);
                scrollContent.anchoredPosition = new Vector2(scrollContent.anchoredPosition.x, 0f);
            }

            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void UpdateSummaryCards(SpinHistoryTracker tracker)
        {
            if (totalSpinsCard?.ValueText != null)
            {
                totalSpinsCard.ValueText.text = tracker.TotalSpins.ToString("N0");
                totalSpinsCard.ValueText.color = SpinsCardColor;
            }

            if (winsRateCard?.ValueText != null)
            {
                winsRateCard.ValueText.text = tracker.TotalSpins > 0
                    ? $"{tracker.TotalWins}  ({tracker.WinRatePercent:0}%)"
                    : "0  (0%)";
                winsRateCard.ValueText.color = tracker.TotalWins > 0 ? WinGreenColor : NeutralMutedColor;
            }

            if (bestWinCard?.ValueText != null)
            {
                bestWinCard.ValueText.text = $"{tracker.BiggestWin:N0}G";
                bestWinCard.ValueText.color = tracker.BiggestWin > 0 ? GoldColor : NeutralMutedColor;
            }

            if (netProfitCard?.ValueText != null)
            {
                int net = tracker.NetCredits;
                netProfitCard.ValueText.text = net > 0
                    ? $"+{net:N0}G"
                    : net < 0
                        ? $"{net:N0}G"
                        : "0G";
                netProfitCard.ValueText.color = net > 0
                    ? WinGreenColor
                    : net < 0
                        ? LossRedColor
                        : NeutralMutedColor;
            }
        }

        private static void BindRow(HistoryRowView row, SpinHistoryEntry entry, int index)
        {
            if (row.RowBackground != null)
            {
                row.RowBackground.color = entry.IsJackpot
                    ? RowJackpotBg
                    : entry.IsWin
                        ? RowWinBg
                        : (index % 2 == 0 ? RowEvenBg : RowOddBg);
            }

            if (row.RowOutline != null)
            {
                row.RowOutline.effectColor = entry.IsJackpot
                    ? RowJackpotOutline
                    : entry.IsWin
                        ? RowWinOutline
                        : RowDefaultOutline;
            }

            if (row.SpinNumberText != null)
            {
                row.SpinNumberText.text = $"#{entry.SpinNumber:00}";
                row.SpinNumberText.color = entry.IsWin ? GoldColor : NeutralMutedColor;
            }

            if (row.WagerBadgeBg != null)
            {
                row.WagerBadgeBg.color = entry.WasFreeSpin ? FreeTagBg : PaidTagBg;
            }

            if (row.WagerBadgeText != null)
            {
                row.WagerBadgeText.text = entry.WasFreeSpin ? "FREE" : $"{entry.BetAmount:N0}G";
                row.WagerBadgeText.color = entry.WasFreeSpin ? WinGreenColor : new Color(0.86f, 0.90f, 1f);
            }

            if (row.ReelIcons != null)
            {
                for (int i = 0; i < row.ReelIcons.Length; i++)
                {
                    Image icon = row.ReelIcons[i];
                    if (icon == null)
                    {
                        continue;
                    }

                    SlotSymbolData sym = (entry.Symbols != null && i < entry.Symbols.Count) ? entry.Symbols[i] : null;
                    if (sym != null && sym.Sprite != null)
                    {
                        icon.enabled = true;
                        icon.sprite = sym.Sprite;
                        icon.color = entry.IsWin ? Color.white : new Color(0.86f, 0.88f, 0.95f, 0.85f);
                    }
                    else
                    {
                        icon.enabled = false;
                    }
                }
            }

            if (row.SymbolsLabel != null)
            {
                if (entry.IsWin && entry.Symbols != null && entry.Symbols.Count > 0 && entry.Symbols[0] != null)
                {
                    row.SymbolsLabel.text = $"3× {entry.Symbols[0].DisplayName.ToUpperInvariant()}";
                    row.SymbolsLabel.color = entry.Symbols[0].AccentColor;
                    row.SymbolsLabel.fontStyle = FontStyle.Bold;
                }
                else
                {
                    row.SymbolsLabel.text = entry.SymbolsSummary;
                    row.SymbolsLabel.color = new Color(0.76f, 0.80f, 0.92f);
                    row.SymbolsLabel.fontStyle = FontStyle.Normal;
                }
            }

            if (row.OutcomeBadgeBg != null)
            {
                row.OutcomeBadgeBg.color = entry.IsJackpot
                    ? OutcomeJackpotBg
                    : entry.IsWin
                        ? OutcomeWinBg
                        : OutcomeLossBg;
            }

            if (row.OutcomeBadgeText != null)
            {
                if (entry.IsJackpot)
                {
                    row.OutcomeBadgeText.text = $"JACKPOT +{entry.Payout:N0}G";
                    row.OutcomeBadgeText.color = GoldColor;
                }
                else if (entry.IsWin)
                {
                    string mult = entry.Multiplier > 1.01f ? $" ({entry.Multiplier:0.#}x)" : string.Empty;
                    row.OutcomeBadgeText.text = $"WIN +{entry.Payout:N0}G{mult}";
                    row.OutcomeBadgeText.color = WinGreenColor;
                }
                else
                {
                    row.OutcomeBadgeText.text = "No win";
                    row.OutcomeBadgeText.color = NeutralMutedColor;
                }
            }
        }
    }
}
