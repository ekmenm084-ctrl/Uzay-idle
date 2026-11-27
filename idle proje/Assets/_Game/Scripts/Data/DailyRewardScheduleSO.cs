using System;
using System.Collections.Generic;
using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    [Serializable]
    public struct DailyRewardEntry
    {
        public int dayNumber; // 1..7
        public string label;
        public CurrencyType currency;
        public double amount;
    }

    /// <summary>
    /// 7 günlük sıralı giriş ödül takvimi veri kartı.
    /// </summary>
    [CreateAssetMenu(fileName = "DailyRewards_7Day", menuName = "AstroCore/Data/Daily Reward Schedule")]
    public sealed class DailyRewardScheduleSO : ScriptableObject
    {
        public List<DailyRewardEntry> days = new List<DailyRewardEntry>();
    }
}
