using AstroCore.Core;
using UnityEngine;

namespace AstroCore.Data
{
    /// <summary>
    /// Otonom maden taşıma drone'larının uçuş, taşıma ve kazım parametreleri.
    /// </summary>
    [CreateAssetMenu(fileName = "Drone_New", menuName = "AstroCore/Data/Drone Config")]
    public sealed class DroneConfigSO : ScriptableObject
    {
        [Header("Kimlik")]
        public string droneId = "harvester_mk1";
        public string displayName = "Toplayıcı Drone Mk1";

        [Header("Hareket ve Görev Süreleri")]
        [Min(0.5f)] public float baseMoveSpeed = 32.5f;
        [Min(0.5f)] public float flightAltitude = 11.0f;
        [Min(0.1f)] public float harvestDuration = 1.0f;
        [Min(0.1f)] public float unloadDuration = 0.6f;

        [Header("Taşıma Kapasitesi")]
        public double baseCarryCapacity = 10d;
        [Min(1f)] public float capacityGrowthPerLevel = 1.15f;

        public BigNumber GetCarryCapacity(int level)
        {
            int safeLevel = Mathf.Max(1, level);
            return new BigNumber(baseCarryCapacity * System.Math.Pow(capacityGrowthPerLevel, safeLevel - 1)).Floor();
        }
    }
}
