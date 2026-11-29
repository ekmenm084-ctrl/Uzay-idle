using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// Oyun içi sol-alt 360° Bilim-Kurgu Hareket Kontrol Butonu / Analog Joystick + Koşu (Sprint) Modu.
    /// Hem dokunmatik/fare ile sürükleme ve yön oklarına tıklamayı hem de klavye (WASD / Ok tuşları) girişini destekler.
    /// </summary>
    public sealed class MovementJoystickControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static MovementJoystickControl Instance { get; private set; }

        [Header("Joystick Görsel Referansları")]
        [SerializeField] private RectTransform padRect;
        [SerializeField] private RectTransform knobRect;
        [SerializeField] private UnityEngine.UI.Image outerRingImage;
        [SerializeField] private UnityEngine.UI.Image knobImage;
        [SerializeField] private TMP_Text arrowUpText;
        [SerializeField] private TMP_Text arrowDownText;
        [SerializeField] private TMP_Text arrowLeftText;
        [SerializeField] private TMP_Text arrowRightText;

        [Header("Koşu (Sprint) Butonu")]
        [SerializeField] private UnityEngine.UI.Button sprintToggleButton;
        [SerializeField] private UnityEngine.UI.Image sprintButtonBg;
        [SerializeField] private TMP_Text sprintButtonLabel;

        [Header("Kontrol Ayarları")]
        [SerializeField] private float maxKnobRadius = 68f;

        private Vector2 pointerInput;
        private Vector2 simulatedInput;
        private bool isPointerHeld;
        private bool sprintToggledOn = true; // Varsayılan olarak akıcı koşu/hızlı yürüyüş açık, tek tıkla değiştirilebilir

        private static readonly Color IdleRingColor = new Color(0.24f, 0.82f, 1.00f, 0.72f);
        private static readonly Color ActiveRingColor = new Color(0.32f, 0.96f, 1.00f, 1.00f);
        private static readonly Color IdleKnobColor = new Color(0.14f, 0.58f, 0.88f, 0.92f);
        private static readonly Color ActiveKnobColor = new Color(0.26f, 0.92f, 1.00f, 1.00f);
        private static readonly Color ArrowDimColor = new Color(0.55f, 0.82f, 0.96f, 0.45f);
        private static readonly Color ArrowLitColor = new Color(1.00f, 0.92f, 0.36f, 1.00f);
        private static readonly Color SprintOnBg = new Color(0.14f, 0.72f, 0.48f, 0.95f);
        private static readonly Color SprintOffBg = new Color(0.12f, 0.24f, 0.40f, 0.92f);

        public Vector2 InputVector { get; private set; }
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (padRect == null) padRect = GetComponent<RectTransform>();
            if (sprintToggleButton != null)
            {
                sprintToggleButton.onClick.AddListener(ToggleSprint);
            }
            RefreshSprintVisual();
        }

        private void OnEnable()
        {
            Instance = this;
            ResetPointerState();
            RefreshSprintVisual();
        }

        private void OnDisable()
        {
            ResetPointerState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void WireReferences(
            RectTransform pad,
            RectTransform knob,
            UnityEngine.UI.Image ringImg,
            UnityEngine.UI.Image knobImg,
            TMP_Text upTxt,
            TMP_Text downTxt,
            TMP_Text leftTxt,
            TMP_Text rightTxt,
            UnityEngine.UI.Button sprintBtn,
            UnityEngine.UI.Image sprintBg,
            TMP_Text sprintLbl,
            float knobRadius = 68f)
        {
            padRect = pad;
            knobRect = knob;
            outerRingImage = ringImg;
            knobImage = knobImg;
            arrowUpText = upTxt;
            arrowDownText = downTxt;
            arrowLeftText = leftTxt;
            arrowRightText = rightTxt;
            sprintToggleButton = sprintBtn;
            sprintButtonBg = sprintBg;
            sprintButtonLabel = sprintLbl;
            maxKnobRadius = knobRadius;
        }

        public void ToggleSprint()
        {
            sprintToggledOn = !sprintToggledOn;
            RefreshSprintVisual();
        }

        public void SetSprint(bool enabledSprint)
        {
            sprintToggledOn = enabledSprint;
            RefreshSprintVisual();
        }

        public void SetSimulatedInput(Vector2 input, bool sprint = true)
        {
            simulatedInput = Vector2.ClampMagnitude(input, 1f);
            sprintToggledOn = sprint;
            RefreshSprintVisual();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPointerHeld = true;
            UpdatePointerVector(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isPointerHeld) isPointerHeld = true;
            UpdatePointerVector(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetPointerState();
        }

        private void Update()
        {
            Vector2 kbInput = ReadKeyboardInput(out bool shiftHeld);

            Vector2 combined = pointerInput;
            if (kbInput.sqrMagnitude > combined.sqrMagnitude) combined = kbInput;
            if (simulatedInput.sqrMagnitude > combined.sqrMagnitude) combined = simulatedInput;

            InputVector = Vector2.ClampMagnitude(combined, 1f);
            IsSprinting = sprintToggledOn || shiftHeld;

            UpdateVisualFeedback(Time.deltaTime);
        }

        private void UpdatePointerVector(PointerEventData eventData)
        {
            if (padRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                padRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                float radius = Mathf.Max(24f, maxKnobRadius);
                Vector2 normalized = localPt / radius;
                // Kenardaki yön oklarına hafif dokunulduğunda bile net hareket başlasın
                if (normalized.magnitude > 0.08f && normalized.magnitude < 0.42f)
                {
                    normalized = normalized.normalized * 0.48f;
                }
                pointerInput = Vector2.ClampMagnitude(normalized, 1f);
            }
        }

        private void ResetPointerState()
        {
            isPointerHeld = false;
            pointerInput = Vector2.zero;
            simulatedInput = Vector2.zero;
            InputVector = Vector2.zero;
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
        }

        private static Vector2 ReadKeyboardInput(out bool shiftHeld)
        {
            shiftHeld = false;
            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            float hx = 0f, vy = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) hx -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) hx += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) vy -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) vy += 1f;
            shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            Vector2 v = new Vector2(hx, vy);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        private void UpdateVisualFeedback(float dt)
        {
            bool active = InputVector.sqrMagnitude > 0.01f;
            if (knobRect != null)
            {
                Vector2 targetKnobPos = InputVector * maxKnobRadius;
                knobRect.anchoredPosition = Vector2.Lerp(knobRect.anchoredPosition, targetKnobPos, 1f - Mathf.Exp(-22f * Mathf.Max(dt, 0.001f)));
            }

            if (outerRingImage != null) outerRingImage.color = active ? ActiveRingColor : IdleRingColor;
            if (knobImage != null) knobImage.color = active ? ActiveKnobColor : IdleKnobColor;

            if (arrowUpText != null) arrowUpText.color = InputVector.y > 0.25f ? ArrowLitColor : ArrowDimColor;
            if (arrowDownText != null) arrowDownText.color = InputVector.y < -0.25f ? ArrowLitColor : ArrowDimColor;
            if (arrowLeftText != null) arrowLeftText.color = InputVector.x < -0.25f ? ArrowLitColor : ArrowDimColor;
            if (arrowRightText != null) arrowRightText.color = InputVector.x > 0.25f ? ArrowLitColor : ArrowDimColor;
        }

        private void RefreshSprintVisual()
        {
            if (sprintButtonBg != null)
            {
                sprintButtonBg.color = sprintToggledOn ? SprintOnBg : SprintOffBg;
            }
            if (sprintButtonLabel != null)
            {
                sprintButtonLabel.text = sprintToggledOn ? "MOD: KOŞU" : "MOD: YÜRÜ";
            }
        }
    }
}
