using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Planets;
using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// modeller/harita.jpg referansıyla piksel-piksel birebir uyumlu Galaksi Haritası ve Gezegenler Arası Warp Ekranı.
    /// </summary>
    public sealed class GalaxyMapView : MonoBehaviour
    {
        [System.Serializable]
        public sealed class PlanetCardSlot
        {
            public string planetId;
            public UnityEngine.UI.Button warpButton;
            public RectTransform nodeTransform;
            public TMP_Text titleText;
            public TMP_Text statusText;
        }

        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button warpConfirmButton;
        [SerializeField] private List<PlanetCardSlot> planetSlots = new List<PlanetCardSlot>();

        private string selectedPlanetId = "DESERT-01";
        private bool hasUserClickedNode;
        private float lastClickTime = -10f;
        private string lastClickedPlanetId = string.Empty;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(ReturnToPreviousScreen);
            }

            if (warpConfirmButton != null)
            {
                warpConfirmButton.onClick.AddListener(OnWarpConfirmClicked);
            }

            BindSlotListeners();
        }

        private void OnEnable()
        {
            hasUserClickedNode = false;
            if (PlanetManager.Instance != null && !string.IsNullOrEmpty(PlanetManager.Instance.ActivePlanetId))
            {
                selectedPlanetId = PlanetManager.Instance.ActivePlanetId;
            }

            EventBus.Subscribe<PlanetProgressChangedEvent>(OnProgressChanged);
            EventBus.Subscribe<PlanetChangedEvent>(OnPlanetChanged);
            RefreshCards();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlanetProgressChangedEvent>(OnProgressChanged);
            EventBus.Unsubscribe<PlanetChangedEvent>(OnPlanetChanged);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ReturnToPreviousScreen();
            }
        }

        public void WireReferences(
            UnityEngine.UI.Button back,
            UnityEngine.UI.Button warpConfirm,
            List<PlanetCardSlot> slots)
        {
            backButton = back;
            warpConfirmButton = warpConfirm;
            planetSlots = slots ?? new List<PlanetCardSlot>();
        }

        private void BindSlotListeners()
        {
            for (int i = 0; i < planetSlots.Count; i++)
            {
                string id = planetSlots[i].planetId;
                if (planetSlots[i].warpButton != null)
                {
                    planetSlots[i].warpButton.onClick.RemoveAllListeners();
                    planetSlots[i].warpButton.onClick.AddListener(() => OnPlanetNodeClicked(id));
                }
            }
        }

        private void OnPlanetNodeClicked(string planetId)
        {
            if (PlanetManager.Instance == null || !PlanetManager.Instance.IsPlanetUnlocked(planetId))
            {
                return;
            }

            float now = Time.unscaledTime;
            bool isDoubleClick = lastClickedPlanetId == planetId && (now - lastClickTime) < 0.42f;
            lastClickedPlanetId = planetId;
            lastClickTime = now;

            selectedPlanetId = planetId;
            hasUserClickedNode = true;
            RefreshCards();

            if (isDoubleClick)
            {
                ExecuteWarp(planetId);
            }
        }

        private void OnWarpConfirmClicked()
        {
            ExecuteWarp(selectedPlanetId);
        }

        private static void ExecuteWarp(string planetId)
        {
            if (PlanetManager.Instance != null && PlanetManager.Instance.WarpOrEnterPlanet(planetId))
            {
                SaveManager.Instance?.SaveNow();
                UIManager.Instance?.ShowScreen(UIScreenType.GameplayHUD);
            }
        }

        private static void ReturnToPreviousScreen()
        {
            if (UIManager.Instance == null) return;
            UIScreenType prev = UIManager.Instance.PreviousScreen;
            if (prev == UIScreenType.GalaxyMap || prev == UIScreenType.Settings)
            {
                prev = UIScreenType.MainMenu;
            }
            UIManager.Instance.ShowScreen(prev);
        }

        private void OnProgressChanged(PlanetProgressChangedEvent evt) => RefreshCards();
        private void OnPlanetChanged(PlanetChangedEvent evt) => RefreshCards();

        public void RefreshCards()
        {
            bool mgrReady = PlanetManager.Instance != null;

            for (int i = 0; i < planetSlots.Count; i++)
            {
                PlanetCardSlot slot = planetSlots[i];
                bool unlocked = !mgrReady || PlanetManager.Instance.IsPlanetUnlocked(slot.planetId);

                if (slot.warpButton != null)
                {
                    slot.warpButton.interactable = unlocked;
                }

                if (slot.nodeTransform != null)
                {
                    bool highlightSelected = hasUserClickedNode && slot.planetId == selectedPlanetId && unlocked;
                    slot.nodeTransform.localScale = highlightSelected ? new Vector3(1.045f, 1.045f, 1f) : Vector3.one;
                }
            }

            if (warpConfirmButton != null)
            {
                warpConfirmButton.interactable = !mgrReady || PlanetManager.Instance.IsPlanetUnlocked(selectedPlanetId);
            }
        }
    }
}
