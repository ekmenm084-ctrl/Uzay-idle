using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// modeller/ayarlar menüsü.jpg referansıyla piksel-piksel birebir uyumlu Ayarlar Ekranı kontrolcüsü.
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [Header("Kapatma ve Ses Kaydırıcıları")]
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("ON / OFF Kapsül Anahtarları")]
        [SerializeField] private Sprite toggleOnSprite;
        [SerializeField] private Sprite toggleOffSprite;
        [SerializeField] private UnityEngine.UI.Button vibrationButton;
        [SerializeField] private UnityEngine.UI.Image vibrationImage;
        [SerializeField] private UnityEngine.UI.Button notificationsButton;
        [SerializeField] private UnityEngine.UI.Image notificationsImage;
        [SerializeField] private UnityEngine.UI.Button batterySaverButton;
        [SerializeField] private UnityEngine.UI.Image batterySaverImage;

        [Header("Grafik Kalitesi (LOW / MEDIUM / HIGH)")]
        [SerializeField] private Sprite qualityActiveSprite;
        [SerializeField] private Sprite qualityIdleSprite;
        [SerializeField] private UnityEngine.UI.Button lowQualityButton;
        [SerializeField] private UnityEngine.UI.Image lowQualityBg;
        [SerializeField] private TMP_Text lowQualityLabel;
        [SerializeField] private UnityEngine.UI.Button mediumQualityButton;
        [SerializeField] private UnityEngine.UI.Image mediumQualityBg;
        [SerializeField] private TMP_Text mediumQualityLabel;
        [SerializeField] private UnityEngine.UI.Button highQualityButton;
        [SerializeField] private UnityEngine.UI.Image highQualityBg;
        [SerializeField] private TMP_Text highQualityLabel;

        [Header("Dil ve Alt Aksiyon Butonları")]
        [SerializeField] private UnityEngine.UI.Button languageButton;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private UnityEngine.UI.Button cloudSaveButton;
        [SerializeField] private UnityEngine.UI.Button supportButton;

        private static readonly Color ActiveTextColor = Color.white;
        private static readonly Color IdleTextColor = new Color(0.76f, 0.84f, 0.94f, 0.92f);

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(() => UIManager.Instance?.CloseSettings());
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => UpdateSetting(s => s.musicVolume = v));
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => UpdateSetting(s => s.sfxVolume = v));

            if (vibrationButton != null) vibrationButton.onClick.AddListener(() => ToggleBool(s => s.hapticsEnabled = !s.hapticsEnabled));
            if (notificationsButton != null) notificationsButton.onClick.AddListener(() => ToggleBool(s => s.notificationsEnabled = !s.notificationsEnabled));
            if (batterySaverButton != null) batterySaverButton.onClick.AddListener(() => ToggleBool(s => s.batterySaverEnabled = !s.batterySaverEnabled));

            if (lowQualityButton != null) lowQualityButton.onClick.AddListener(() => SetQuality(0));
            if (mediumQualityButton != null) mediumQualityButton.onClick.AddListener(() => SetQuality(1));
            if (highQualityButton != null) highQualityButton.onClick.AddListener(() => SetQuality(2));

            if (languageButton != null) languageButton.onClick.AddListener(CycleLanguage);
            if (cloudSaveButton != null) cloudSaveButton.onClick.AddListener(OnCloudSaveClicked);
            if (supportButton != null) supportButton.onClick.AddListener(OnSupportClicked);
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                UIManager.Instance?.NavigateBack();
            }
        }

        public void WireExactReferences(
            UnityEngine.UI.Button closeBtn,
            UnityEngine.UI.Slider music, UnityEngine.UI.Slider sfx,
            Sprite onSp, Sprite offSp,
            UnityEngine.UI.Button vibBtn, UnityEngine.UI.Image vibImg,
            UnityEngine.UI.Button notifBtn, UnityEngine.UI.Image notifImg,
            UnityEngine.UI.Button batBtn, UnityEngine.UI.Image batImg,
            Sprite qActive, Sprite qIdle,
            UnityEngine.UI.Button lowBtn, UnityEngine.UI.Image lowImg, TMP_Text lowLbl,
            UnityEngine.UI.Button medBtn, UnityEngine.UI.Image medImg, TMP_Text medLbl,
            UnityEngine.UI.Button highBtn, UnityEngine.UI.Image highImg, TMP_Text highLbl,
            UnityEngine.UI.Button langBtn, TMP_Text langTxt,
            UnityEngine.UI.Button cloudBtn, UnityEngine.UI.Button supBtn)
        {
            closeButton = closeBtn; musicSlider = music; sfxSlider = sfx;
            toggleOnSprite = onSp; toggleOffSprite = offSp;
            vibrationButton = vibBtn; vibrationImage = vibImg;
            notificationsButton = notifBtn; notificationsImage = notifImg;
            batterySaverButton = batBtn; batterySaverImage = batImg;
            qualityActiveSprite = qActive; qualityIdleSprite = qIdle;
            lowQualityButton = lowBtn; lowQualityBg = lowImg; lowQualityLabel = lowLbl;
            mediumQualityButton = medBtn; mediumQualityBg = medImg; mediumQualityLabel = medLbl;
            highQualityButton = highBtn; highQualityBg = highImg; highQualityLabel = highLbl;
            languageButton = langBtn; languageLabel = langTxt;
            cloudSaveButton = cloudBtn; supportButton = supBtn;
        }

        private void ToggleBool(System.Action<GameSettingsData> mutator)
        {
            UpdateSetting(mutator);
            RefreshUI();
        }

        private void SetQuality(int level)
        {
            UpdateSetting(s => s.qualityLevel = level);
            RefreshUI();
        }

        private void CycleLanguage()
        {
            UpdateSetting(s => s.languageCode = s.languageCode == "EN" ? "TR" : "EN");
            RefreshUI();
        }

        private static void OnCloudSaveClicked()
        {
            SaveManager.Instance?.SaveNow();
        }

        private static void OnSupportClicked()
        {
            SaveManager.Instance?.SaveNow();
        }

        private static void UpdateSetting(System.Action<GameSettingsData> mutator)
        {
            if (SaveManager.Instance == null) return;
            GameSettingsData s = SaveManager.Instance.Settings;
            mutator(s);
            SaveManager.Instance.ApplySettings(s);
        }

        private void RefreshUI()
        {
            GameSettingsData s = SaveManager.Instance != null ? SaveManager.Instance.Settings : new GameSettingsData();

            if (musicSlider != null) musicSlider.SetValueWithoutNotify(s.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(s.sfxVolume);

            ApplyToggleSprite(vibrationImage, s.hapticsEnabled);
            ApplyToggleSprite(notificationsImage, s.notificationsEnabled);
            ApplyToggleSprite(batterySaverImage, s.batterySaverEnabled);

            ApplyQualityButton(lowQualityBg, lowQualityLabel, s.qualityLevel == 0);
            ApplyQualityButton(mediumQualityBg, mediumQualityLabel, s.qualityLevel == 1);
            ApplyQualityButton(highQualityBg, highQualityLabel, s.qualityLevel >= 2);

            if (languageLabel != null)
            {
                languageLabel.text = s.languageCode == "TR" ? "TÜRKÇE / ENGLISH" : "ENGLISH / TÜRKÇE";
            }
        }

        private void ApplyToggleSprite(UnityEngine.UI.Image img, bool isOn)
        {
            if (img == null) return;
            Sprite target = isOn ? toggleOnSprite : toggleOffSprite;
            if (target != null)
            {
                img.sprite = target;
                img.color = Color.white;
            }
        }

        private void ApplyQualityButton(UnityEngine.UI.Image img, TMP_Text label, bool isSelected)
        {
            if (img != null && qualityActiveSprite != null && qualityIdleSprite != null)
            {
                img.sprite = isSelected ? qualityActiveSprite : qualityIdleSprite;
                img.color = Color.white;
            }
            if (label != null)
            {
                label.color = isSelected ? ActiveTextColor : IdleTextColor;
            }
        }
    }
}
