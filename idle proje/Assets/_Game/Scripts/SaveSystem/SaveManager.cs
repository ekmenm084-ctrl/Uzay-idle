using System;
using System.Collections.Generic;
using System.IO;
using AstroCore.Buildings;
using AstroCore.Characters;
using AstroCore.Core;
using AstroCore.Economy;
using AstroCore.Planets;
using AstroCore.Rewards;
using UnityEngine;

namespace AstroCore.SaveSystem
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.85f;
        public bool hapticsEnabled = true;
        public bool notificationsEnabled = true;
        public bool batterySaverEnabled = false;
        public int qualityLevel = 2; // 0: LOW, 1: MEDIUM, 2: HIGH (Varsayılan HIGH)
        public string languageCode = "EN";
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int saveVersion = 3;
        public long lastSaveUtcTicks;

        // Ekonomi
        public double creditsMantissa = 0d;
        public int creditsExponent = 0;
        public double shardsMantissa = 0d;
        public int shardsExponent = 0;
        public double fuelMantissa = 0d;
        public int fuelExponent = 0;
        public double goldMantissa = 0d;
        public int goldExponent = 0;

        // Yükseltmeler ve Bina Seviyeleri
        public int miningSpeedLevel = 1;
        public int cargoCapacityLevel = 1;
        public int droneHangarLevel = 0;
        public int flightThrustersLevel = 1;
        public int mine01Level = 1;
        public int mine02Level = 1;
        public int refineryLevel = 1;
        public int launchpadLevel = 1;
        public List<string> automatedMineNames = new List<string>();

        // Gezegen İlerlemesi ve Seçili 3D Karakter
        public string activePlanetId = "DESERT-01";
        public string selectedCharacterId = "Commander";
        public List<PlanetRuntimeProgress> planetProgress = new List<PlanetRuntimeProgress>();

        // Günlük Ödül (DAY 1 & DAY 2 alınmış, DAY 3 TODAY hazır olarak başlar)
        public int dailyClaimedCount = 2;
        public string lastDailyClaimDateUtc = string.Empty;

        // Ayarlar
        public GameSettingsData settings = new GameSettingsData();
    }

    /// <summary>
    /// Yedekli JSON Save/Load ve Çevrimdışı Kazanç yöneticisi.
    /// </summary>
    public sealed class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private const int CurrentSaveVersion = 3;
        private const string SaveFileName = "astrocore_save.json";
        private const float AutoSaveIntervalSeconds = 20f;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private float autoSaveTimer;

        public GameSettingsData Settings { get; private set; } = new GameSettingsData();
        public OfflineRewardResult PendingOfflineReward { get; private set; }

        public event Action<OfflineRewardResult> OnOfflineRewardReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            LoadOrInitialize();
        }

        private void Update()
        {
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= AutoSaveIntervalSeconds)
            {
                autoSaveTimer = 0f;
                SaveNow();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SaveNow()
        {
            var data = new GameSaveData
            {
                lastSaveUtcTicks = DateTime.UtcNow.Ticks,
                settings = Settings
            };

            if (EconomyManager.Instance != null)
            {
                BigNumber cr = EconomyManager.Instance.GetBalance(CurrencyType.GalacticCredits);
                BigNumber sh = EconomyManager.Instance.GetBalance(CurrencyType.CrystalShards);
                BigNumber fu = EconomyManager.Instance.GetBalance(CurrencyType.PlasmaFuel);
                BigNumber go = EconomyManager.Instance.GetBalance(CurrencyType.GoldIngots);

                data.creditsMantissa = cr.Mantissa; data.creditsExponent = cr.Exponent;
                data.shardsMantissa = sh.Mantissa; data.shardsExponent = sh.Exponent;
                data.fuelMantissa = fu.Mantissa; data.fuelExponent = fu.Exponent;
                data.goldMantissa = go.Mantissa; data.goldExponent = go.Exponent;
            }

            if (UpgradeManager.Instance != null)
            {
                data.miningSpeedLevel = UpgradeManager.Instance.GetLevel(UpgradeCategory.MiningSpeed);
                data.cargoCapacityLevel = UpgradeManager.Instance.GetLevel(UpgradeCategory.CargoCapacity);
                data.droneHangarLevel = UpgradeManager.Instance.GetLevel(UpgradeCategory.DroneHangar);
                data.flightThrustersLevel = UpgradeManager.Instance.GetLevel(UpgradeCategory.FlightThrusters);
            }

            CaptureBuildingLevels(data);

            if (PlanetManager.Instance != null)
            {
                data.activePlanetId = PlanetManager.Instance.ActivePlanetId;
                data.planetProgress = PlanetManager.Instance.ExportProgressSnapshot();
            }

            if (CharacterManager.Instance != null)
            {
                data.selectedCharacterId = CharacterManager.Instance.SelectedCharacterId;
            }

            if (RewardService.Instance != null)
            {
                data.dailyClaimedCount = RewardService.Instance.ClaimedDaysCount;
                data.lastDailyClaimDateUtc = RewardService.Instance.LastClaimDateUtc;
            }

            try
            {
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Kayıt yazılamadı: {ex.Message}");
            }
        }

        public void LoadOrInitialize()
        {
            if (!File.Exists(SaveFilePath))
            {
                ApplySettings(Settings);
                return;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null || data.saveVersion < CurrentSaveVersion)
                {
                    // Eski sürümden kalan varlıkları/ilerlemeyi temiz sıfırlama ile yeni sürüme geçir
                    ResetAllProgress();
                    ApplySettings(Settings);
                    SaveNow();
                    return;
                }

                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.SetBalanceForRestore(CurrencyType.GalacticCredits, new BigNumber(data.creditsMantissa, data.creditsExponent));
                    EconomyManager.Instance.SetBalanceForRestore(CurrencyType.CrystalShards, new BigNumber(data.shardsMantissa, data.shardsExponent));
                    EconomyManager.Instance.SetBalanceForRestore(CurrencyType.PlasmaFuel, new BigNumber(data.fuelMantissa, data.fuelExponent));
                    EconomyManager.Instance.SetBalanceForRestore(CurrencyType.GoldIngots, new BigNumber(data.goldMantissa, data.goldExponent));
                }

                if (UpgradeManager.Instance != null)
                {
                    UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.MiningSpeed, data.miningSpeedLevel);
                    UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.CargoCapacity, data.cargoCapacityLevel);
                    UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.DroneHangar, Mathf.Max(0, data.droneHangarLevel));
                    UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.FlightThrusters, Mathf.Max(1, data.flightThrustersLevel));
                }

                RestoreBuildingLevels(data);

                if (PlanetManager.Instance != null)
                {
                    PlanetManager.Instance.RestoreProgress(data.activePlanetId, data.planetProgress);
                }

                if (CharacterManager.Instance != null && !string.IsNullOrEmpty(data.selectedCharacterId))
                {
                    CharacterManager.Instance.RestoreSelectedCharacter(data.selectedCharacterId);
                }

                if (RewardService.Instance != null)
                {
                    RewardService.Instance.RestoreDailyState(data.dailyClaimedCount, data.lastDailyClaimDateUtc);
                }

                if (data.settings != null)
                {
                    Settings = data.settings;
                    ApplySettings(Settings);
                }

                // Çevrimdışı kazanç yalnızca en az bir otomatik kazıcı kurulmuşsa hesaplanır
                int autoCount = data.automatedMineNames != null ? data.automatedMineNames.Count : 0;
                if (autoCount > 0)
                {
                    double estRate = autoCount * 2.5d * (UpgradeManager.Instance != null ? UpgradeManager.Instance.MiningSpeedMultiplier : 1d);
                    double mult = PlanetManager.Instance != null && PlanetManager.Instance.ActivePlanet != null
                        ? PlanetManager.Instance.ActivePlanet.incomeMultiplier
                        : 1d;

                    PendingOfflineReward = OfflineEarningsCalculator.Calculate(data.lastSaveUtcTicks, DateTime.UtcNow, estRate, mult);
                    if (PendingOfflineReward.ShouldShowPopup)
                    {
                        OnOfflineRewardReady?.Invoke(PendingOfflineReward);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Kayıt okunamadı: {ex.Message}");
            }
        }

        public void ClaimPendingOfflineReward()
        {
            if (!PendingOfflineReward.ShouldShowPopup || EconomyManager.Instance == null) return;

            EconomyManager.Instance.AddCurrency(CurrencyType.GalacticCredits, PendingOfflineReward.EarnedCredits);
            if (PendingOfflineReward.EarnedShards > BigNumber.Zero)
            {
                EconomyManager.Instance.AddCurrency(CurrencyType.CrystalShards, PendingOfflineReward.EarnedShards);
            }
            PendingOfflineReward = default;
            SaveNow();
        }

        public void ApplySettings(GameSettingsData s)
        {
            if (s == null) return;
            Settings = s;
            QualitySettings.SetQualityLevel(Mathf.Clamp(s.qualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1)), true);
            Application.targetFrameRate = s.batterySaverEnabled ? 30 : 60;
        }

        public void ResetAllProgress()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SetBalanceForRestore(CurrencyType.GalacticCredits, BigNumber.Zero);
                EconomyManager.Instance.SetBalanceForRestore(CurrencyType.CrystalShards, BigNumber.Zero);
                EconomyManager.Instance.SetBalanceForRestore(CurrencyType.PlasmaFuel, BigNumber.Zero);
                EconomyManager.Instance.SetBalanceForRestore(CurrencyType.GoldIngots, BigNumber.Zero);
            }

            if (ColonyBaseController.Instance != null)
            {
                ColonyBaseController.Instance.ResetOres();
            }

            if (PlanetManager.Instance != null)
            {
                PlanetManager.Instance.ResetAllProgress();
            }

            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.MiningSpeed, 1);
                UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.CargoCapacity, 1);
                UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.DroneHangar, 0);
                UpgradeManager.Instance.SetLevelForRestore(UpgradeCategory.FlightThrusters, 1);
            }

            MiningStation[] mines = FindObjectsByType<MiningStation>(FindObjectsSortMode.None);
            for (int i = 0; i < mines.Length; i++)
            {
                if (mines[i] != null)
                {
                    mines[i].SetAutomatedRigForRestore(false);
                    mines[i].SetLevel(1);
                }
            }
        }

        private static void CaptureBuildingLevels(GameSaveData data)
        {
            data.automatedMineNames.Clear();
            MiningStation[] mines = FindObjectsByType<MiningStation>(FindObjectsSortMode.None);
            for (int i = 0; i < mines.Length; i++)
            {
                if (mines[i].HasAutomatedRig)
                {
                    data.automatedMineNames.Add(mines[i].name);
                }

                if (mines[i].name.Contains("02") || mines[i].transform.position.x > 0f)
                    data.mine02Level = mines[i].Level;
                else
                    data.mine01Level = mines[i].Level;
            }

            RefineryStation refSt = FindAnyObjectByType<RefineryStation>();
            if (refSt != null) data.refineryLevel = refSt.Level;

            LaunchpadStation padSt = FindAnyObjectByType<LaunchpadStation>();
            if (padSt != null) data.launchpadLevel = padSt.Level;
        }

        private static void RestoreBuildingLevels(GameSaveData data)
        {
            var autoSet = new HashSet<string>(data.automatedMineNames ?? new List<string>());
            MiningStation[] mines = FindObjectsByType<MiningStation>(FindObjectsSortMode.None);
            for (int i = 0; i < mines.Length; i++)
            {
                mines[i].SetAutomatedRigForRestore(autoSet.Contains(mines[i].name));

                if (mines[i].name.Contains("02") || mines[i].transform.position.x > 0f)
                    mines[i].SetLevel(Mathf.Max(1, data.mine02Level));
                else
                    mines[i].SetLevel(Mathf.Max(1, data.mine01Level));
            }

            RefineryStation refSt = FindAnyObjectByType<RefineryStation>();
            if (refSt != null) refSt.SetLevel(Mathf.Max(1, data.refineryLevel));

            LaunchpadStation padSt = FindAnyObjectByType<LaunchpadStation>();
            if (padSt != null) padSt.SetLevel(Mathf.Max(1, data.launchpadLevel));
        }
    }
}
