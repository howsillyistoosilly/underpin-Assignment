using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnderpinSlot.Bonus;
using UnderpinSlot.Core;
using UnderpinSlot.Data;

namespace UnderpinSlot.Tests
{
    public class SlotCoreTests
    {
        private SlotSymbolData CreateSymbol(string id, string name, int weight, int mult, bool jackpot = false, int freeSpins = 0)
        {
            SlotSymbolData symbol = ScriptableObject.CreateInstance<SlotSymbolData>();
            symbol.Configure(id, name, null, Color.white, weight, mult, jackpot, freeSpins);
            return symbol;
        }

        [Test]
        public void PaytableEvaluator_AllMatchingSymbols_ReturnsWinWithMultiplier()
        {
            SlotSymbolData seven = CreateSymbol("seven", "Lucky 7", 5, 50, jackpot: true, freeSpins: 3);
            PaytableEvaluator evaluator = new PaytableEvaluator();

            SpinResult result = evaluator.Evaluate(new[] { seven, seven, seven }, betAmount: 50, activeMultiplier: 2f, wasFreeSpin: true);

            Assert.IsTrue(result.IsWin);
            Assert.IsTrue(result.IsJackpot);
            Assert.IsTrue(result.WasFreeSpin);
            Assert.AreEqual(2500, result.BasePayout);
            Assert.AreEqual(5000, result.TotalPayout);
            Assert.AreEqual(3, result.FreeSpinsAwarded);
        }

        [Test]
        public void PaytableEvaluator_MismatchedSymbols_ReturnsLoss()
        {
            SlotSymbolData cherry = CreateSymbol("cherry", "Cherry", 40, 5);
            SlotSymbolData bell = CreateSymbol("bell", "Bell", 25, 10);
            PaytableEvaluator evaluator = new PaytableEvaluator();

            SpinResult result = evaluator.Evaluate(new[] { cherry, cherry, bell }, betAmount: 100, activeMultiplier: 1.5f, wasFreeSpin: false);

            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(0, result.TotalPayout);
            Assert.AreEqual(0, result.FreeSpinsAwarded);
        }

        [Test]
        public void WeightedSymbolSelector_RespectsConfiguredWeights()
        {
            SlotSymbolData common = CreateSymbol("cherry", "Cherry", 90, 5);
            SlotSymbolData rare = CreateSymbol("seven", "Lucky 7", 10, 50, jackpot: true);
            SeededRandomNumberGenerator rng = new SeededRandomNumberGenerator(42);
            WeightedSymbolSelector selector = new WeightedSymbolSelector(rng, new List<SlotSymbolData> { common, rare });

            int commonCount = 0;
            const int samples = 2000;
            for (int i = 0; i < samples; i++)
            {
                if (selector.SelectNext().SymbolId == "cherry")
                {
                    commonCount++;
                }
            }

            float commonRatio = (float)commonCount / samples;
            Assert.Greater(commonRatio, 0.85f);
            Assert.Less(commonRatio, 0.95f);
        }

        [Test]
        public void CryptoRandomNumberGenerator_StaysWithinBounds()
        {
            using CryptoRandomNumberGenerator rng = new CryptoRandomNumberGenerator();
            for (int i = 0; i < 500; i++)
            {
                int val = rng.NextInt(0, 10);
                Assert.GreaterOrEqual(val, 0);
                Assert.Less(val, 10);
            }
        }

        [Test]
        public void PlayerWallet_HandlesDeductionsCreditsAndReset()
        {
            PlayerWallet wallet = new PlayerWallet(100);
            Assert.IsTrue(wallet.TryDeduct(50));
            Assert.AreEqual(50, wallet.Balance);
            Assert.IsFalse(wallet.TryDeduct(100));
            Assert.AreEqual(50, wallet.Balance);

            wallet.AddCredits(250);
            Assert.AreEqual(300, wallet.Balance);

            wallet.Reset(1000);
            Assert.AreEqual(1000, wallet.Balance);
        }

        [Test]
        public void BonusFeatureManager_TracksFreeSpinsAndStreak()
        {
            BonusFeatureManager bonus = new BonusFeatureManager(2f, new[] { 1f, 1.5f, 2f });
            Assert.AreEqual(1f, bonus.CurrentStreakMultiplier);

            bonus.RecordSpinOutcome(isWin: true, freeSpinsAwarded: 2);
            Assert.AreEqual(2, bonus.FreeSpinsRemaining);
            Assert.AreEqual(1.5f, bonus.CurrentStreakMultiplier);
            Assert.AreEqual(3f, bonus.GetEffectiveMultiplier(isFreeSpin: true));

            Assert.IsTrue(bonus.TryConsumeFreeSpin());
            Assert.AreEqual(1, bonus.FreeSpinsRemaining);

            bonus.RecordSpinOutcome(isWin: false, freeSpinsAwarded: 0);
            Assert.AreEqual(1f, bonus.CurrentStreakMultiplier);
        }

        [Test]
        public void BonusFeatureManager_ClampsStreakMultiplierAtMaxTier()
        {
            BonusFeatureManager bonus = new BonusFeatureManager(2f, new[] { 1f, 1.5f, 2f, 3f });
            for (int i = 0; i < 10; i++)
            {
                bonus.RecordSpinOutcome(isWin: true, freeSpinsAwarded: 0);
            }

            Assert.AreEqual(3f, bonus.CurrentStreakMultiplier);
            Assert.AreEqual(6f, bonus.GetEffectiveMultiplier(isFreeSpin: true));
        }

        [Test]
        public void SpinHistoryTracker_RecordsOutcomesAndCapsMaxEntries()
        {
            SlotSymbolData cherry = CreateSymbol("cherry", "Cherry", 45, 5);
            SlotSymbolData bell = CreateSymbol("bell", "Golden Bell", 27, 10);
            SpinHistoryTracker tracker = new SpinHistoryTracker(maxEntries: 2);

            tracker.RecordSpin(new[] { cherry, cherry, cherry }, new SpinResult(true, false, false, cherry, 50, 250, 1f, 250, 0));
            tracker.RecordSpin(new[] { cherry, bell, cherry }, new SpinResult(false, false, false, null, 50, 0, 1f, 0, 0));
            tracker.RecordSpin(new[] { bell, bell, bell }, new SpinResult(true, false, true, bell, 50, 500, 2f, 1000, 2));

            Assert.AreEqual(3, tracker.TotalSpins);
            Assert.AreEqual(2, tracker.TotalWins);
            Assert.AreEqual(1000, tracker.BiggestWin);
            Assert.AreEqual(1150, tracker.NetCredits);
            Assert.AreEqual(2, tracker.Entries.Count);
            Assert.AreEqual(3, tracker.Entries[0].SpinNumber);
            Assert.AreEqual(3, tracker.Entries[0].Symbols.Count);
            Assert.AreEqual("bell", tracker.Entries[0].Symbols[0].SymbolId);
            StringAssert.Contains("Best Win: 1,000G", tracker.BuildFormattedReport());
        }
    }
}
