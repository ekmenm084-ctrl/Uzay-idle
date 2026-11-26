using System.Collections.Generic;
using AstroCore.Buildings;
using AstroCore.Core;
using AstroCore.Data;
using UnityEngine;

namespace AstroCore.Drones
{
    /// <summary>
    /// Sahnedeki aktif maden kuyularını ve drone filosunu yöneten merkez üs yöneticisi (Issue #7).
    /// </summary>
    public sealed class DroneHub : MonoBehaviour
    {
        [Header("Bağlantılar")]
        [SerializeField] private DroneConfigSO defaultDroneConfig;
        [SerializeField] private RefineryStation refinery;
        [SerializeField] private List<MiningStation> miningStations = new List<MiningStation>();
        [SerializeField] private List<DroneController> activeDrones = new List<DroneController>();

        public IReadOnlyList<MiningStation> MiningStations => miningStations;
        public IReadOnlyList<DroneController> ActiveDrones => activeDrones;
        public Vector3 HubHoverPosition => transform.position + Vector3.up * 2.5f;

        private void Awake()
        {
            for (int i = 0; i < activeDrones.Count; i++)
            {
                if (activeDrones[i] != null)
                {
                    activeDrones[i].BindHubAndRefinery(this, refinery, defaultDroneConfig);
                }
            }
        }

        public void Configure(
            DroneConfigSO droneConfig,
            RefineryStation refineryStation,
            IEnumerable<MiningStation> mines,
            IEnumerable<DroneController> initialDrones)
        {
            defaultDroneConfig = droneConfig;
            refinery = refineryStation;

            miningStations.Clear();
            if (mines != null) miningStations.AddRange(mines);

            activeDrones.Clear();
            if (initialDrones != null) activeDrones.AddRange(initialDrones);
        }

        /// <summary>
        /// En yüksek doluluk oranına sahip (en az 1 cevher bulunduran) açık madeni seçer.
        /// </summary>
        public MiningStation SelectBestMine()
        {
            MiningStation best = null;
            float highestScore = -1f;

            for (int i = 0; i < miningStations.Count; i++)
            {
                MiningStation station = miningStations[i];
                if (station == null || !station.IsUnlocked) continue;
                if (station.StoredOre <= BigNumber.Zero) continue;

                float score = station.FillRatio;
                if (score > highestScore)
                {
                    highestScore = score;
                    best = station;
                }
            }

            return best;
        }
    }
}
