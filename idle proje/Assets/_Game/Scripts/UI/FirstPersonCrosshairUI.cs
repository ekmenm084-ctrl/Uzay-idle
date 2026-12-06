using AstroCore.Buildings;
using AstroCore.CameraInput;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AstroCore.UI
{
    /// <summary>
    /// 1. Şahıs (First-Person) kamera moduna geçildiğinde ekranın tam ortasında beliren
    /// sade nokta Crosshair ve maden hedef algılayıcısı.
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
        private static readonly Color DotHitColor = new Color(1.00f, 0.62f, 0.16f, 1.00f);

        private IsometricCameraRig cameraRig;
        private float hitPulseTimer;

        public MiningStation AimedMine { get; private set; }
        public Vector3 AimedHitPoint { get; private set; }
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
                AimedMine = null;
                return;
            }

            UpdateAimRaycast();
            UpdateDotFeedback(Time.deltaTime);
        }

        private void UpdateAimRaycast()
        {
            AimedMine = null;
            Camera cam = cameraRig != null && cameraRig.TargetCamera != null ? cameraRig.TargetCamera : Camera.main;
            if (cam == null) return;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, reachDistance, ~0, QueryTriggerInteraction.Collide))
            {
                Transform cur = hit.transform;
                while (cur != null)
                {
                    if (cur.TryGetComponent<MiningStation>(out var mine) && mine.IsUnlocked)
                    {
                        AimedMine = mine;
                        AimedHitPoint = hit.point;
                        break;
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

            bool aimingMine = AimedMine != null;
            float baseScale = aimingMine ? 1.32f : 1.0f;
            float pulseScale = baseScale + Mathf.Sin(hitPulseTimer * Mathf.PI) * 0.45f;

            if (dotContainer != null)
            {
                dotContainer.localScale = Vector3.Lerp(dotContainer.localScale, Vector3.one * pulseScale, 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.001f)));
            }

            Color targetCol = hitPulseTimer > 0.1f ? DotHitColor : (aimingMine ? DotMineColor : DotIdleColor);
            if (dotCoreImage != null)
            {
                dotCoreImage.color = targetCol;
            }

            if (targetPromptText != null)
            {
                if (aimingMine)
                {
                    string resName = AimedMine.Resource != null ? AimedMine.Resource.displayName : "Maden";
                    targetPromptText.text = $"{resName}  [Sol Tık: Kaz]";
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
