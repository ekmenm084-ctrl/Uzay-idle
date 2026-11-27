using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Economy
{
    /// <summary>
    /// Idle yükseltmeleri için geometrik seri tabanlı O(1) maliyet ve toplu satın alma (x1, x10, xMax) hesaplayıcısı.
    /// Formül: Cost(L) = BaseCost * r^(L - 1)
    /// </summary>
    public static class CostCalculator
    {
        public static BigNumber GetLevelCost(double baseCost, float growthRate, int currentLevel)
        {
            int safeLevel = Mathf.Max(1, currentLevel);
            double r = System.Math.Round(Mathf.Max(1.01f, growthRate), 4);
            return (new BigNumber(baseCost) * BigNumber.Pow(r, safeLevel - 1)).Floor();
        }

        public static BigNumber GetBulkCost(double baseCost, float growthRate, int currentLevel, int count)
        {
            if (count <= 0) return BigNumber.Zero;
            if (count == 1) return GetLevelCost(baseCost, growthRate, currentLevel);

            BigNumber first = GetLevelCost(baseCost, growthRate, currentLevel);
            double r = System.Math.Round(Mathf.Max(1.01f, growthRate), 4);

            // Geometrik seri toplamı: First * (r^n - 1) / (r - 1)
            BigNumber numerator = BigNumber.Pow(r, count) - BigNumber.One;
            BigNumber denominator = new BigNumber(r - 1d);
            return (first * (numerator / denominator)).Floor();
        }

        public static int GetMaxAffordableCount(double baseCost, float growthRate, int currentLevel, BigNumber balance, int cap = 500)
        {
            if (balance <= BigNumber.Zero) return 0;

            BigNumber first = GetLevelCost(baseCost, growthRate, currentLevel);
            if (balance < first) return 0;

            double r = System.Math.Round(Mathf.Max(1.01f, growthRate), 4);
            BigNumber ratioTerm = ((balance * (r - 1d)) / first) + BigNumber.One;
            double ratioDouble = ratioTerm.ToDouble();
            if (double.IsInfinity(ratioDouble) || ratioDouble <= 1d) return 1;

            int n = (int)System.Math.Floor(System.Math.Log(ratioDouble, r));
            n = Mathf.Clamp(n, 0, cap);

            // Kayan nokta yuvarlama hatasını önlemek için 1 adım doğrulama
            while (n > 0 && GetBulkCost(baseCost, growthRate, currentLevel, n) > balance)
            {
                n--;
            }
            return n;
        }
    }
}
