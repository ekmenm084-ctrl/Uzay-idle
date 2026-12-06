using AstroCore.Buildings;
using AstroCore.CameraInput;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// 1. Şahıs (First-Person) kamera moduna geçildiğinde ekranın tam ortasında beliren
    /// sade nokta Crosshair ve maden / kapı / 4 cam silo etkileşim hedef algılayıcısı.
    /// </summary>
    public sealed class FirstPersonCrosshairUI : MonoBehaviour
    {
        public static FirstPersonCrosshairUI Instance { get; private set; }

        [Header("Görsel Referanslar")]
        [SerializeField] private GameObject crosshairRoot;
        [SerializeField] private RectTransform dotContainer;
        [SerializeField] private Image dotCoreImage;
        [SerializeField] private Image dotOutlineImage;
        [SerializeField] private TMP_Text targetPromptText;
        [SerializeField] private float reachDistance = 24f;

        private static readonly Color DotIdleColor = new Color(1f, 1f, 1f, 0.92f);
        private static readonly Color DotMineColor = new Color(0.24f, 0.96f, 1.00f, 1.00f);
        private static readonly Color DotInteractColor = new Color(0.26f, 1.00f, 0.62f, 1.00f);
        private static readonly Color DotWarnColor = new Color(1.00f, 0.72f, 0.20f, 1.00f);
        private static readonly Color DotHitColor = new Color(1.00f, 0.56f, 0.14f, 1.00f);

        private IsometricCameraRig cameraRig;
        private float hitPulseTimer;

        public MiningStation AimedMine { get; private set; }
        public Vector3 AimedHitPoint { get; private set; }
        public bool IsAimingBaseDoor { get; private set; }
        public bool IsAimingExitDoor { get; private set; }
        public bool IsAimingGlassSilos { get; private set; }
        public bool IsCrosshairVisible => crosshairRoot != null && crosshairRoot.activeSelf;

        private void Awake()
        {
            Instance = this;
            if (crosshairRoot != null) crosshairRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireReferences(GameObject root, RectTransform container, Image outlineImg, Image coreImg, TMP_Text promptTxt)
        {
            crosshairRoot = root;
            dotContainer = container;
            dotOutlineImage = outlineImg;
            dotCoreImage = coreImg;
            targetPromptText = promptTxt;
            if (crosshairRoot != null) crosshairRoot.SetActive(false);
        }

        public void TriggerHitConfirmPulse()
        {
            hitPulseTimer = 1f;
        }

        private void Update()
        {
            if (cameraRig == null)
            {
                cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            }

            bool hudActive = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;
            bool shouldShow = hudActive && cameraRig != null && cameraRig.IsFirstPerson;

            if (crosshairRoot != null && crosshairRoot.activeSelf != shouldShow)
            {
                crosshairRoot.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                ClearAimState();
                return;
            }

            UpdateAimRaycast();
            UpdateDotFeedback(Time.deltaTime);
        }

        private void ClearAimState()
        {
            AimedMine = null;
            IsAimingBaseDoor = false;
            IsAimingExitDoor = false;
            IsAimingGlassSilos = false;
        }

        private void UpdateAimRaycast()
        {
            ClearAimState();
            Camera cam = cameraRig != null && cameraRig.TargetCamera != null ? cameraRig.TargetCamera : Camera.main;
            if (cam == null) return;

            var baseCtrl = ColonyBaseController.Instance;
            bool insideBase = baseCtrl != null && baseCtrl.IsHeroInsideBase;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, reachDistance, ~0, QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0) return;

            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                Transform cur = hits[i].transform;
                while (cur != null)
                {
                    if (insideBase)
                    {
                        if (cur.name == "CentralGlassSilos")
                        {
                            IsAimingGlassSilos = true;
                            AimedHitPoint = hits[i].point;
                            return;
                        }
                        if (cur.name == "InteriorExitPadTrigger" || cur.name == "FrontEnergyAirlockPortal")
                        {
                            IsAimingExitDoor = true;
                            AimedHitPoint = hits[i].point;
                            return;
                        }
                    }
                    else
                    {
                        if (cur.name == "FrontEnergyAirlockPortal" || cur.name == "DoorEntryPadTrigger")
                        {
                            IsAimingBaseDoor = true;
                            AimedHitPoint = hits[i].point;
                            return;
                        }
                        if (cur.TryGetComponent<MiningStation>(out var mine) && mine.IsUnlocked)
                        {
                            AimedMine = mine;
                            AimedHitPoint = hits[i].point;
                            return;
                        }
                    }
                    cur = cur.parent;
                }
            }
        }

        private void UpdateDotFeedback(float dt)
        {
            if (hitPulseTimer > 0f)
            {
                hitPulseTimer = Mathf.Max(0f, hitPulseTimer - dt * 6.5f);
            }

            var baseCtrl = ColonyBaseController.Instance;
            bool backpackFull = baseCtrl != null && baseCtrl.IsBackpackFull;
            bool hasCarriedOre = baseCtrl != null && baseCtrl.CarriedPlayerOre >= 0.5d;

            bool hasInteractiveTarget = AimedMine != null || IsAimingBaseDoor || IsAimingExitDoor || IsAimingGlassSilos;
            float baseScale = hasInteractiveTarget ? 1.34f : 1.0f;
            float pulseScale = baseScale + Mathf.Sin(hitPulseTimer * Mathf.PI) * 0.45f;

            if (dotContainer != null)
            {
                dotContainer.localScale = Vector3.Lerp(dotContainer.localScale, Vector3.one * pulseScale, 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.001f)));
            }

            Color targetCol = DotIdleColor;
            string prompt = null;

            if (AimedMine != null)
            {
                string resName = AimedMine.Resource != null ? AimedMine.Resource.displayName : "Maden";
                if (backpackFull)
                {
                    targetCol = DotWarnColor;
                    prompt = $"ÇANTA DOLU ({baseCtrl.CarriedPlayerOre:0}/{baseCtrl.MaxPlayerCarryOre:0}) · Üsse Girip Silolara Boşalt!";
                }
                else
                {
                    targetCol = DotMineColor;
                    prompt = $"{resName}  [Sol Tık: Kaz]";
                }
            }
            else if (IsAimingGlassSilos)
            {
                bool hasStoredSilo = baseCtrl != null && baseCtrl.StoredBaseOre >= 0.5d;
                targetCol = (hasCarriedOre || hasStoredSilo) ? DotInteractColor : DotMineColor;
                if (hasCarriedOre)
                {
                    prompt = $"4 Cam Silo  [Sol Tık: +{baseCtrl.CarriedPlayerOre:0} Cevher Boşalt]";
                }
                else if (hasStoredSilo)
                {
                    prompt = $"4 Cam Silo  [Sol Tık: {baseCtrl.StoredBaseOre:0} Cevheri SAT (+{baseCtrl.EstimatedSiloSellCredits:0} Kredi)]";
                }
                else
                {
                    prompt = "4 Cam Silo Deposu (Boş)";
                }
            }
            else if (IsAimingBaseDoor)
            {
                targetCol = DotInteractColor;
                prompt = hasCarriedOre
                    ? "Ana Koloni Üssü  [Sol Tık / E: İçeri Gir & Silolara Boşalt]"
                    : "Ana Koloni Üssü  [Sol Tık / E: İçeri Gir]";
            }
            else if (IsAimingExitDoor)
            {
                targetCol = DotWarnColor;
                prompt = "Çıkış Kapısı  [Sol Tık / E: Dışarı Çık]";
            }

            if (hitPulseTimer > 0.1f) targetCol = DotHitColor;

            if (dotCoreImage != null)
            {
                dotCoreImage.color = targetCol;
            }

            if (targetPromptText != null)
            {
                if (!string.IsNullOrEmpty(prompt))
                {
                    targetPromptText.text = prompt;
                    if (!targetPromptText.gameObject.activeSelf) targetPromptText.gameObject.SetActive(true);
                }
                else if (targetPromptText.gameObject.activeSelf)
                {
                    targetPromptText.gameObject.SetActive(false);
                }
            }
        }
    }
}
