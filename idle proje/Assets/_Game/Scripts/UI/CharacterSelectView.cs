using System.Collections.Generic;
using AstroCore.Characters;
using AstroCore.Data;
using AstroCore.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AstroCore.UI
{
    /// <summary>
    /// 6 karakterin gerçek 3D modellerini canlı RenderTexture sahnesinde döndürerek inceleme ve seçme ekranı ("KARAKTERİNİ SEÇ").
    /// </summary>
    public sealed class CharacterSelectView : MonoBehaviour, IDragHandler
    {
        [System.Serializable]
        public sealed class CharacterCardEntry
        {
            public string characterId;
            public UnityEngine.UI.Button cardButton;
            public UnityEngine.UI.Image borderHighlight;
            public GameObject equippedBadge;
        }

        [Header("Üst Kapatma ve Onay Butonları")]
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private UnityEngine.UI.Button selectConfirmButton;
        [SerializeField] private TMP_Text selectButtonLabel;

        [Header("Canlı 3D Önizleme Sahnesi")]
        [SerializeField] private UnityEngine.UI.RawImage previewRawImage;
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Transform previewTurntableMount;
        [SerializeField] private GameObject previewStageRoot;
        [SerializeField] private UnityEngine.UI.Button rotateLeftButton;
        [SerializeField] private UnityEngine.UI.Button rotateRightButton;

        [Header("Seçili Karakter Bilgi Alanları")]
        [SerializeField] private TMP_Text previewNameText;
        [SerializeField] private TMP_Text previewRoleText;
        [SerializeField] private TMP_Text previewBonusText;

        [Header("6 Karakter Kartı")]
        [SerializeField] private List<CharacterCardEntry> cardEntries = new List<CharacterCardEntry>();

        private RenderTexture previewRenderTexture;
        private GameObject currentPreviewInstance;
        private string previewingCharacterId = "Commander";
        private float manualYawDegrees;
        private float autoOscillateTimer;
        private bool userRotatedManually;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(() => UIManager.Instance?.CloseModalOverlay());
            }

            if (selectConfirmButton != null)
            {
                selectConfirmButton.onClick.AddListener(OnConfirmSelectionClicked);
            }

            if (rotateLeftButton != null)
            {
                rotateLeftButton.onClick.AddListener(() => RotateTurntable(28f));
            }

            if (rotateRightButton != null)
            {
                rotateRightButton.onClick.AddListener(() => RotateTurntable(-28f));
            }

            for (int i = 0; i < cardEntries.Count; i++)
            {
                string cid = cardEntries[i].characterId;
                if (cardEntries[i].cardButton != null)
                {
                    cardEntries[i].cardButton.onClick.AddListener(() => ShowCharacterInPreview(cid));
                }
            }
        }

        private void OnEnable()
        {
            EnsureRenderTextureBound();
            if (previewStageRoot != null) previewStageRoot.SetActive(true);

            userRotatedManually = false;
            manualYawDegrees = 0f;
            autoOscillateTimer = 0f;

            string activeId = CharacterManager.Instance != null ? CharacterManager.Instance.SelectedCharacterId : "Commander";
            ShowCharacterInPreview(activeId);
        }

        private void OnDisable()
        {
            if (previewStageRoot != null) previewStageRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (previewRenderTexture != null)
            {
                if (previewCamera != null && previewCamera.targetTexture == previewRenderTexture)
                {
                    previewCamera.targetTexture = null;
                }
                previewRenderTexture.Release();
                Destroy(previewRenderTexture);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                UIManager.Instance?.CloseModalOverlay();
                return;
            }

            if (previewTurntableMount != null)
            {
                if (!userRotatedManually)
                {
                    autoOscillateTimer += Time.deltaTime;
                    float gentleSwing = Mathf.Sin(autoOscillateTimer * 1.35f) * 22f;
                    previewTurntableMount.localRotation = Quaternion.Euler(0f, gentleSwing, 0f);
                }
                else
                {
                    Quaternion targetRot = Quaternion.Euler(0f, manualYawDegrees, 0f);
                    previewTurntableMount.localRotation = Quaternion.Slerp(previewTurntableMount.localRotation, targetRot, 12f * Time.deltaTime);
                }
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            userRotatedManually = true;
            manualYawDegrees -= eventData.delta.x * 0.65f;
        }

        public void WireReferences(
            UnityEngine.UI.Button closeBtn,
            UnityEngine.UI.Button confirmBtn,
            TMP_Text confirmLbl,
            UnityEngine.UI.RawImage rawImg,
            Camera prevCam,
            Transform turntableMount,
            GameObject stageRoot,
            UnityEngine.UI.Button rotLeftBtn,
            UnityEngine.UI.Button rotRightBtn,
            TMP_Text nameTxt,
            TMP_Text roleTxt,
            TMP_Text bonusTxt,
            List<CharacterCardEntry> entries)
        {
            closeButton = closeBtn;
            selectConfirmButton = confirmBtn;
            selectButtonLabel = confirmLbl;
            previewRawImage = rawImg;
            previewCamera = prevCam;
            previewTurntableMount = turntableMount;
            previewStageRoot = stageRoot;
            rotateLeftButton = rotLeftBtn;
            rotateRightButton = rotRightBtn;
            previewNameText = nameTxt;
            previewRoleText = roleTxt;
            previewBonusText = bonusTxt;
            cardEntries = entries ?? new List<CharacterCardEntry>();
        }

        private void EnsureRenderTextureBound()
        {
            if (previewRenderTexture == null)
            {
                previewRenderTexture = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Character3DPreviewRT",
                    antiAliasing = 4
                };
                previewRenderTexture.Create();
            }

            if (previewCamera != null)
            {
                previewCamera.targetTexture = previewRenderTexture;
            }

            if (previewRawImage != null)
            {
                previewRawImage.texture = previewRenderTexture;
                previewRawImage.color = Color.white;
            }
        }

        private void RotateTurntable(float deltaYaw)
        {
            if (!userRotatedManually)
            {
                manualYawDegrees = Mathf.Sin(autoOscillateTimer * 1.35f) * 24f;
                userRotatedManually = true;
            }
            manualYawDegrees += deltaYaw;
        }

        private void ShowCharacterInPreview(string characterId)
        {
            previewingCharacterId = characterId;
            CharacterDefinitionSO def = CharacterManager.Instance != null ? CharacterManager.Instance.GetCharacter(characterId) : null;

            if (currentPreviewInstance != null)
            {
                currentPreviewInstance.SetActive(false);
                Destroy(currentPreviewInstance);
                currentPreviewInstance = null;
            }

            if (def != null && def.character3DPrefab != null && previewTurntableMount != null)
            {
                currentPreviewInstance = Instantiate(def.character3DPrefab, previewTurntableMount, false);
                currentPreviewInstance.name = $"Preview3D_{def.characterId}";
                currentPreviewInstance.transform.localPosition = Vector3.zero;
                currentPreviewInstance.transform.localRotation = Quaternion.identity;
                currentPreviewInstance.transform.localScale = Vector3.one;
            }

            if (def != null)
            {
                if (previewNameText != null) previewNameText.text = def.displayName;
                if (previewRoleText != null) previewRoleText.text = def.roleSubtitle;
                if (previewBonusText != null) previewBonusText.text = def.bonusDescription;
            }

            RefreshCardHighlights();
        }

        private void OnConfirmSelectionClicked()
        {
            if (CharacterManager.Instance != null && CharacterManager.Instance.SelectCharacter(previewingCharacterId))
            {
                SaveManager.Instance?.SaveNow();
            }
            RefreshCardHighlights();
        }

        private void RefreshCardHighlights()
        {
            string equippedId = CharacterManager.Instance != null ? CharacterManager.Instance.SelectedCharacterId : "Commander";
            bool isAlreadyEquipped = previewingCharacterId == equippedId;

            if (selectButtonLabel != null)
            {
                selectButtonLabel.text = isAlreadyEquipped ? "SEÇİLDİ" : "KARAKTERİ SEÇ";
            }

            for (int i = 0; i < cardEntries.Count; i++)
            {
                CharacterCardEntry entry = cardEntries[i];
                bool isPreviewed = entry.characterId == previewingCharacterId;
                bool isEquipped = entry.characterId == equippedId;

                if (entry.borderHighlight != null)
                {
                    entry.borderHighlight.color = isPreviewed
                        ? new Color(0.22f, 0.94f, 1.00f, 1f)
                        : new Color(0.24f, 0.36f, 0.54f, 0.72f);
                }

                if (entry.equippedBadge != null)
                {
                    entry.equippedBadge.SetActive(isEquipped);
                }
            }
        }
    }
}
