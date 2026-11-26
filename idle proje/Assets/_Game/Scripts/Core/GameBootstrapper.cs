using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstroCore.Core
{
    /// <summary>
    /// Oyunun açılışında çalışan ilk yönetici bileşen.
    /// Mobil kare hızı (FPS), ekran kapanmama ayarı ve Boot -> MainColony sahne geçişini yönetir.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        private static GameBootstrapper instance;

        [Header("Mobil Çalışma Ayarları")]
        [SerializeField, Range(30, 120)] private int targetFrameRate = 60;
        [SerializeField] private bool preventScreenSleep = true;

        [Header("Sahne Yönlendirme")]
        [SerializeField] private bool loadGameplaySceneOnBoot = false;
        [SerializeField] private string gameplaySceneName = "MainColony";

        public static bool IsInitialized => instance != null;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            ApplyRuntimeSettings();
            EventBus.Publish(new GameBootstrappedEvent(targetFrameRate));

            if (loadGameplaySceneOnBoot &&
                !string.IsNullOrWhiteSpace(gameplaySceneName) &&
                SceneManager.GetActiveScene().name != gameplaySceneName)
            {
                SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
            }
        }

        public void SetTargetFrameRate(int fps)
        {
            targetFrameRate = Mathf.Clamp(fps, 30, 120);
            ApplyRuntimeSettings();
        }

        private void ApplyRuntimeSettings()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = preventScreenSleep
                ? SleepTimeout.NeverSleep
                : SleepTimeout.SystemSetting;
        }
    }
}
