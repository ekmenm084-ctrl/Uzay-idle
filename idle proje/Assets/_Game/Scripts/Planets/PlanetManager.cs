using System;
using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using UnityEngine;

namespace AstroCore.Planets
{
    public enum PlanetUnlockState
    {
        Locked = 0,
        Unlocked = 1,
        Active = 2,
        Completed = 3
    }

    [Serializable]
    public sealed class PlanetRuntimeProgress
    {
        public string planetId;
        public double minedTotal;
        public bool isUnlocked;
        public bool isCompleted;
    }

    /// <summary>
    /// 6 gezegenli (DESERT-01 -> CRYSTAL-06) ilerleme, tamamlama yüzdesi (%0-%100)
    /// ve gezegenler arası Warp geçişini yöneten merkezi sistem.
    /// </summary>
    public sealed class PlanetManager : MonoBehaviour
    {
        public static PlanetManager Instance { get; private set; }

        [Header("Gezegen Sıralaması (DESERT-01 .. CRYSTAL-06)")]
        [SerializeField] private List<PlanetConfigSO> planets = new List<PlanetConfigSO>();
        [SerializeField] private Renderer terrainPlateauRenderer;
        [SerializeField] private string activePlanetId = "DESERT-01";

        private readonly Dictionary<string, PlanetRuntimeProgress> progressMap =
            new Dictionary<string, PlanetRuntimeProgress>(8);

        public IReadOnlyList<PlanetConfigSO> Planets => planets;
        public PlanetConfigSO ActivePlanet => GetPlanetConfig(activePlanetId);
        public string ActivePlanetId => activePlanetId;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeProgressIfEmpty();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(IEnumerable<PlanetConfigSO> planetConfigs, Renderer plateauRenderer)
        {
            planets.Clear();
            if (planetConfigs != null) planets.AddRange(planetConfigs);
            terrainPlateauRenderer = plateauRenderer;
            InitializeProgressIfEmpty();
        }

        private void InitializeProgressIfEmpty()
        {
            if (planets.Count == 0) return;

            for (int i = 0; i < planets.Count; i++)
            {
                PlanetConfigSO cfg = planets[i];
                if (cfg == null) continue;

                if (!progressMap.ContainsKey(cfg.planetId))
                {
                    progressMap[cfg.planetId] = new PlanetRuntimeProgress
                    {
                        planetId = cfg.planetId,
                        minedTotal = 0d,
                        isUnlocked = i <= 3, // Harita tasarımındaki ilk 4 gezegen (DESERT-01 .. MUSHROOM-04) açık; CYBER-05 ve CRYSTAL-06 kilitli başlar
                        isCompleted = false
                    };
                }
            }

            if (string.IsNullOrEmpty(activePlanetId) || !progressMap.ContainsKey(activePlanetId))
            {
                activePlanetId = planets[0].planetId;
            }

            ApplyPlanetVisualTheme(ActivePlanet);
        }

        public PlanetConfigSO GetPlanetConfig(string planetId)
        {
            for (int i = 0; i < planets.Count; i++)
            {
                if (planets[i] != null && planets[i].planetId == planetId)
                {
                    return planets[i];
                }
            }
            return planets.Count > 0 ? planets[0] : null;
        }

        public float GetCompletionRatio(string planetId)
        {
            PlanetConfigSO cfg = GetPlanetConfig(planetId);
            if (cfg == null || cfg.completionTargetOre <= 0d) return 0f;

            if (progressMap.TryGetValue(planetId, out PlanetRuntimeProgress prog))
            {
                return Mathf.Clamp01((float)(prog.minedTotal / cfg.completionTargetOre));
            }
            return 0f;
        }

        public PlanetUnlockState GetPlanetState(string planetId)
        {
            if (!progressMap.TryGetValue(planetId, out PlanetRuntimeProgress prog))
            {
                return PlanetUnlockState.Locked;
            }

            if (prog.isCompleted) return PlanetUnlockState.Completed;
            if (planetId == activePlanetId) return PlanetUnlockState.Active;
            return prog.isUnlocked ? PlanetUnlockState.Unlocked : PlanetUnlockState.Locked;
        }

        public bool IsActivePlanetLaunchReady()
        {
            return GetCompletionRatio(activePlanetId) >= 1f;
        }

        /// <summary>
        /// Maden kazılıp teslim edildikçe gezegenin tamamlama yüzdesini günceller.
        /// </summary>
        public void RecordMinedProgress(double oreUnits)
        {
            if (oreUnits <= 0d || string.IsNullOrEmpty(activePlanetId)) return;
            if (!progressMap.TryGetValue(activePlanetId, out PlanetRuntimeProgress prog)) return;

            PlanetConfigSO cfg = ActivePlanet;
            if (cfg == null) return;

            bool wasCompleted = prog.isCompleted;
            prog.minedTotal = System.Math.Min(cfg.completionTargetOre, prog.minedTotal + oreUnits);
            float ratio = GetCompletionRatio(activePlanetId);

            if (!wasCompleted && ratio >= 1f)
            {
                prog.isCompleted = true;
                UnlockNextPlanet(cfg.orderIndex);

                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, new BigNumber(cfg.completionBonusCredits));
                    EconomyManager.Instance.AddCurrency(CurrencyType.CrystalShards, new BigNumber(cfg.completionBonusShards));
                }
            }

            EventBus.Publish(new PlanetProgressChangedEvent(activePlanetId, ratio, prog.isCompleted));
        }

        public bool IsPlanetUnlocked(string planetId)
        {
            return progressMap.TryGetValue(planetId, out PlanetRuntimeProgress prog) && prog.isUnlocked;
        }

        public bool CanWarpToPlanet(string planetId)
        {
            if (planetId == activePlanetId) return false;
            return IsPlanetUnlocked(planetId);
        }

        public bool WarpOrEnterPlanet(string planetId)
        {
            if (!IsPlanetUnlocked(planetId)) return false;

            if (planetId == activePlanetId)
            {
                ApplyPlanetVisualTheme(ActivePlanet);
                return true;
            }

            return TryWarpToPlanet(planetId);
        }

        public bool TryWarpToPlanet(string planetId)
        {
            if (!CanWarpToPlanet(planetId)) return false;

            activePlanetId = planetId;
            PlanetConfigSO cfg = ActivePlanet;
            ApplyPlanetVisualTheme(cfg);

            EventBus.Publish(new PlanetChangedEvent(cfg.planetId, cfg.displayName));
            EventBus.Publish(new PlanetProgressChangedEvent(cfg.planetId, GetCompletionRatio(cfg.planetId), progressMap[planetId].isCompleted));
            return true;
        }

        public bool TryLaunchToNextPlanet()
        {
            PlanetConfigSO current = ActivePlanet;
            if (current == null || !IsActivePlanetLaunchReady()) return false;

            for (int i = 0; i < planets.Count; i++)
            {
                if (planets[i] != null && planets[i].orderIndex == current.orderIndex + 1)
                {
                    return TryWarpToPlanet(planets[i].planetId);
                }
            }
            return false;
        }

        public List<PlanetRuntimeProgress> ExportProgressSnapshot()
        {
            var list = new List<PlanetRuntimeProgress>(progressMap.Count);
            foreach (var kvp in progressMap)
            {
                list.Add(new PlanetRuntimeProgress
                {
                    planetId = kvp.Value.planetId,
                    minedTotal = kvp.Value.minedTotal,
                    isUnlocked = kvp.Value.isUnlocked,
                    isCompleted = kvp.Value.isCompleted
                });
            }
            return list;
        }

        public void ResetAllProgress()
        {
            progressMap.Clear();
            activePlanetId = planets.Count > 0 && planets[0] != null ? planets[0].planetId : "DESERT-01";
            InitializeProgressIfEmpty();
            EventBus.Publish(new PlanetChangedEvent(activePlanetId, ActivePlanet != null ? ActivePlanet.displayName : activePlanetId));
            EventBus.Publish(new PlanetProgressChangedEvent(activePlanetId, 0f, false));
        }

        public void RestoreProgress(string savedActivePlanetId, List<PlanetRuntimeProgress> snapshot)
        {
            if (snapshot != null)
            {
                foreach (PlanetRuntimeProgress entry in snapshot)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.planetId))
                    {
                        PlanetConfigSO cfg = GetPlanetConfig(entry.planetId);
                        if (cfg != null && cfg.orderIndex <= 3)
                        {
                            entry.isUnlocked = true;
                        }
                        progressMap[entry.planetId] = entry;
                    }
                }
            }

            if (!string.IsNullOrEmpty(savedActivePlanetId) && progressMap.ContainsKey(savedActivePlanetId))
            {
                activePlanetId = savedActivePlanetId;
            }

            ApplyPlanetVisualTheme(ActivePlanet);
            EventBus.Publish(new PlanetChangedEvent(activePlanetId, ActivePlanet != null ? ActivePlanet.displayName : activePlanetId));
        }

        private void UnlockNextPlanet(int currentOrderIndex)
        {
            for (int i = 0; i < planets.Count; i++)
            {
                if (planets[i] != null && planets[i].orderIndex == currentOrderIndex + 1)
                {
                    if (progressMap.TryGetValue(planets[i].planetId, out PlanetRuntimeProgress nextProg))
                    {
                        nextProg.isUnlocked = true;
                    }
                    break;
                }
            }
        }

        private void ApplyPlanetVisualTheme(PlanetConfigSO cfg)
        {
            if (cfg == null || terrainPlateauRenderer == null) return;

            var mpb0 = new MaterialPropertyBlock();
            terrainPlateauRenderer.GetPropertyBlock(mpb0, 0);
            mpb0.SetColor("_BaseColor", cfg.groundTint);
            terrainPlateauRenderer.SetPropertyBlock(mpb0, 0);

            if (terrainPlateauRenderer.sharedMaterials != null && terrainPlateauRenderer.sharedMaterials.Length > 1)
            {
                Color patchCol = new Color(
                    cfg.groundTint.r * 0.90f,
                    cfg.groundTint.g * 0.85f,
                    cfg.groundTint.b * 0.82f,
                    1f);
                var mpb1 = new MaterialPropertyBlock();
                terrainPlateauRenderer.GetPropertyBlock(mpb1, 1);
                mpb1.SetColor("_BaseColor", patchCol);
                terrainPlateauRenderer.SetPropertyBlock(mpb1, 1);
            }
        }
    }
}
