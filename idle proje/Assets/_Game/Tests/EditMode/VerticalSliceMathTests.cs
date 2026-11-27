using System;
using AstroCore.Core;
using AstroCore.Economy;
using AstroCore.SaveSystem;
using NUnit.Framework;

namespace AstroCore.Tests.EditMode
{
    public sealed class VerticalSliceMathTests
    {
        [Test]
        public void CostCalculator_LevelAndBulkCosts_ComputeAccurately()
        {
            BigNumber lv1 = CostCalculator.GetLevelCost(100d, 1.15f, 1);
            BigNumber lv2 = CostCalculator.GetLevelCost(100d, 1.15f, 2);
            BigNumber lv3 = CostCalculator.GetLevelCost(100d, 1.15f, 3);

            Assert.AreEqual(new BigNumber(100), lv1);
            Assert.AreEqual(new BigNumber(115), lv2);
            Assert.AreEqual(new BigNumber(132), lv3);

            BigNumber bulk3 = CostCalculator.GetBulkCost(100d, 1.15f, 1, 3);
            Assert.IsTrue(bulk3 >= new BigNumber(346) && bulk3 <= new BigNumber(348));

            int maxCount = CostCalculator.GetMaxAffordableCount(100d, 1.15f, 1, new BigNumber(350));
            Assert.AreEqual(3, maxCount);
        }

        [Test]
        public void OfflineEarningsCalculator_ComputesClampedRewardAndIgnoresShortAbsence()
        {
            DateTime now = new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);

            // 30 saniye -> Popup açılmamalı
            var shortRes = OfflineEarningsCalculator.Calculate(now.AddSeconds(-30).Ticks, now, 10d, 1d);
            Assert.IsFalse(shortRes.ShouldShowPopup);
            Assert.AreEqual(BigNumber.Zero, shortRes.EarnedCredits);

            // 2 saat (7200 sn) * 10/sn * 0.5 verimlilik = 36,000 kredi + 4 kristal
            var twoHourRes = OfflineEarningsCalculator.Calculate(now.AddHours(-2).Ticks, now, 10d, 1d);
            Assert.IsTrue(twoHourRes.ShouldShowPopup);
            Assert.AreEqual(new BigNumber(36000), twoHourRes.EarnedCredits);
            Assert.AreEqual(new BigNumber(4), twoHourRes.EarnedShards);

            // 24 saat -> 8 saat üst sınırına kırpılmalı
            var cappedRes = OfflineEarningsCalculator.Calculate(now.AddHours(-24).Ticks, now, 10d, 1d);
            Assert.AreEqual(TimeSpan.FromHours(8), cappedRes.Elapsed);
        }
    }
}
