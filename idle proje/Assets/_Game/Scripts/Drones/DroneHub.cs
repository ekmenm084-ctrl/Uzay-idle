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
        [SerializeField] private DroneController dronePrefab;
        [SerializeField] private RefineryStation refinery;
        [SerializeField] private List<MiningStation> miningStations = new List<MiningStation>();
        [SerializeField] private List<DroneController> activeDrones = new List<DroneController>();

        private const float StructureScale = 5f;

        public IReadOnlyList<MiningStation> MiningStations => miningStations;
        public IReadOnlyList<DroneController> ActiveDrones => activeDrones;
        public Vector3 HubHoverPosition => transform.position + transform.up * (2.5f * StructureScale);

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
            IEnumerable<DroneController> initialDrones,
            DroneController prefab = null)
        {
            defaultDroneConfig = droneConfig;
            if (prefab != null) dronePrefab = prefab;
            refinery = refineryStation;

            miningStations.Clear();
            if (mines != null) miningStations.AddRange(mines);

            activeDrones.Clear();
            if (initialDrones != null) activeDrones.AddRange(initialDrones);
        }

        public DroneController SpawnAdditionalDrone()
        {
            DroneController source = dronePrefab != null ? dronePrefab : (activeDrones.Count > 0 ? activeDrones[0] : null);
            if (source == null) return null;

            float spread = 1.5f * StructureScale;
            Vector3 spawnPos = HubHoverPosition + new Vector3(UnityEngine.Random.Range(-spread, spread), 0f, UnityEngine.Random.Range(-spread, spread));
            DroneController spawned = Instantiate(source, spawnPos, Quaternion.identity, transform.parent);
            spawned.transform.localScale = Vector3.one * StructureScale;
            spawned.name = $"HarvesterDrone_{activeDrones.Count + 1:00}";
            spawned.BindHubAndRefinery(this, refinery, defaultDroneConfig);
            activeDrones.Add(spawned);
            return spawned;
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
                if (station == null || !station.IsUnlocked || !station.HasAutomatedRig) continue;
                if (station.StoredOre <= BigNumber.Zero) continue;

                float dist = Vector3.Distance(transform.position, station.transform.position);
                float score = station.FillRatio / (1f + dist * 0.015f);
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
