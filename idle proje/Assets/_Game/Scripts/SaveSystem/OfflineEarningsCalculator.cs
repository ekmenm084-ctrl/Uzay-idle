using System;
using AstroCore.Core;
using UnityEngine;

namespace AstroCore.SaveSystem
{
    public readonly struct OfflineRewardResult
    {
        public readonly TimeSpan Elapsed;
        public readonly BigNumber EarnedCredits;
        public readonly BigNumber EarnedShards;
        public readonly bool ShouldShowPopup;

        public OfflineRewardResult(TimeSpan elapsed, BigNumber credits, BigNumber shards, bool showPopup)
        {
            Elapsed = elapsed;
            EarnedCredits = credits;
            EarnedShards = shards;
            ShouldShowPopup = showPopup;
        }
    }

    /// <summary>
    /// Oyundan çıkış ile dönüş arasında geçen süreyi hesaplayarak dengeli çevrimdışı kazanç üreten modül.
    /// </summary>
    public static class OfflineEarningsCalculator
    {
        private const double MaxOfflineSeconds = 8d * 3600d; // 8 saat üst sınır
        private const double MinimumPopupSeconds = 60d;     // 1 dakikadan kısa ise popup açma
        private const double OfflineEfficiency = 0.5d;      // %50 çevrimdışı verimlilik

        public static OfflineRewardResult Calculate(
            long lastSaveUtcTicks,
            DateTime utcNow,
            double estimatedCreditsPerSecond,
            double planetIncomeMultiplier)
        {
            if (lastSaveUtcTicks <= 0L)
            {
                return new OfflineRewardResult(TimeSpan.Zero, BigNumber.Zero, BigNumber.Zero, false);
            }

            DateTime lastUtc = new DateTime(lastSaveUtcTicks, DateTimeKind.Utc);
            TimeSpan rawElapsed = utcNow - lastUtc;
            double seconds = rawElapsed.TotalSeconds;

            if (seconds < MinimumPopupSeconds)
            {
                return new OfflineRewardResult(TimeSpan.Zero, BigNumber.Zero, BigNumber.Zero, false);
            }

            double clampedSeconds = Math.Min(seconds, MaxOfflineSeconds);
            double rate = Math.Max(2d, estimatedCreditsPerSecond) * Math.Max(1d, planetIncomeMultiplier);

            BigNumber credits = new BigNumber(rate * clampedSeconds * OfflineEfficiency).Floor();
            double shardCount = Math.Floor(clampedSeconds / 1800d); // Her 30 dakikada +1 Kristal Parçası
            BigNumber shards = new BigNumber(shardCount);

            return new OfflineRewardResult(TimeSpan.FromSeconds(clampedSeconds), credits, shards, credits > BigNumber.Zero);
        }
    }
}
