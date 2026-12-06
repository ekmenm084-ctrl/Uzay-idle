using System.Collections.Generic;
using System.IO;
using AstroCore.CameraInput;
using AstroCore.Characters;
using AstroCore.Data;
using AstroCore.Drones;
using AstroCore.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AstroCore.EditorTools
{
    /// <summary>
    /// 6 eklemli 3D karakter prefab'ını, URP materyallerini, 3D önizleme stüdyosunu ve "KARAKTERİNİ SEÇ" ekranını kurar.
    /// </summary>
    public static class CharacterSystemBuilder
    {
        private const string ModelsFolder = "Assets/_Game/Art/Characters/Models";
        private const string MeshesFolder = "Assets/_Game/Art/Characters/Meshes";
        private const string MatsFolder = "Assets/_Game/Art/Characters/Materials";
        private const string PrefabsFolder = "Assets/_Game/Prefabs/Characters";
        private const string DataFolder = "Assets/_Game/Data/Characters";

        private static readonly (string id, string title, string role, string bonus, Color accent)[] Specs =
        {
            ("Commander", "COMMANDER", "Koloni Komutanı",  "+%15 Tüm Maden Geliri",     new Color(0.24f, 0.72f, 1.00f, 1f)),
            ("Operator",  "OPERATOR",  "Drone Operatörü",  "+%20 Drone Uçuş Hızı",      new Color(0.28f, 0.92f, 0.68f, 1f)),
            ("Miner",     "MINER",     "Baş Madenci",      "+%25 Kazı Hızı",            new Color(1.00f, 0.62f, 0.18f, 1f)),
            ("Scout",     "SCOUT",     "Keşif Uzmanı",     "+%20 Gezegen İlerlemesi",   new Color(0.38f, 0.82f, 1.00f, 1f)),
            ("Scientist", "SCIENTIST", "Baş Bilimci",      "+%25 Kristal Verimi",       new Color(0.98f, 0.88f, 0.28f, 1f)),
            ("Mechanic",  "MECHANIC",  "Mekanik Ustası",   "+%25 Kargo Kapasitesi",     new Color(1.00f, 0.38f, 0.34f, 1f)),
        };

        public static List<CharacterDefinitionSO> BuildAssetsAndPrefabs(Dictionary<string, Sprite> uiSprites)
        {
            EnsureFolder("Assets/_Game/Art/Characters");
            EnsureFolder(MeshesFolder);
            EnsureFolder(MatsFolder);
            EnsureFolder("Assets/_Game/Prefabs");
            EnsureFolder(PrefabsFolder);
            EnsureFolder(DataFolder);

            Shader charShader = Shader.Find("AstroCore/StylizedCharacter3D");
            if (charShader == null) charShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var definitions = new List<CharacterDefinitionSO>(Specs.Length);

            for (int i = 0; i < Specs.Length; i++)
            {
                var s = Specs[i];
                string meshBinPath = $"{ModelsFolder}/Char_{s.id}.meshbin";

                // Gerçek 360° Vertex-Lit PBR Materyal (Sıfır UV dikişi, Default-Material asla kullanılmaz)
                string matPath = $"{MatsFolder}/Mat_Char_{s.id}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(charShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.shader = charShader;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_AmbientFloor")) mat.SetFloat("_AmbientFloor", 0.36f);
                if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.16f);
                EditorUtility.SetDirty(mat);

                // Tek Parça Gerçek 3D SkinnedMesh Prefab (Hips -> Torso -> Head / LeftArm / RightArm, Hips -> LeftLeg / RightLeg)
                string prefabPath = $"{PrefabsFolder}/Prefab_Char_{s.id}.prefab";
                GameObject prefab = BuildArticulatedCharacterPrefab(s.id, meshBinPath, mat, prefabPath);

                // CharacterDefinitionSO
                string soPath = $"{DataFolder}/Char_{i + 1:00}_{s.id}.asset";
                CharacterDefinitionSO def = AssetDatabase.LoadAssetAtPath<CharacterDefinitionSO>(soPath);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<CharacterDefinitionSO>();
                    AssetDatabase.CreateAsset(def, soPath);
                }
                def.characterId = s.id;
                def.displayName = s.title;
                def.roleSubtitle = s.role;
                def.bonusDescription = s.bonus;
                def.accentColor = s.accent;
                def.character3DPrefab = prefab;
                if (uiSprites != null && uiSprites.TryGetValue($"CharCard_{s.id}", out Sprite cardSp))
                {
                    def.portraitSprite = cardSp;
                }
                EditorUtility.SetDirty(def);
                definitions.Add(def);
            }

            return definitions;
        }

        public static void WireSceneAndPreviewStage(
            Scene scene,
            GameObject coreRoot,
            List<CharacterDefinitionSO> defs,
            out GameObject stageRoot,
            out Camera previewCam,
            out Transform turntableMount)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "--- CHARACTER 3D PREVIEW STAGE ---")
                {
                    Object.DestroyImmediate(root);
                }
            }

            // 1. 5x Koloni Üssü Önündeki Giriş Platformunun Hemen Önünde Seçili 3D Karakterin (1x Boyutunda) Doğacağı Nokta!
            GameObject colonyBuildingsRoot = GameObject.Find("--- COLONY BUILDINGS & DRONES ---");
            Transform spawnParent = colonyBuildingsRoot != null ? colonyBuildingsRoot.transform : coreRoot.transform;

            GameObject oldAnywhere = GameObject.Find("ColonyHeroSpawnPoint");
            if (oldAnywhere != null) Object.DestroyImmediate(oldAnywhere);

            var spawnGo = new GameObject("ColonyHeroSpawnPoint");
            spawnGo.transform.SetParent(spawnParent, false);
            spawnGo.transform.position = new Vector3(0.0f, 0.02f, -15.5f);
            // Oyuna 1. Şahıs başlandığında (-Z yönü ön) doğrudan avludaki ham Bakır/Demir damarlarına baksın
            spawnGo.transform.rotation = Quaternion.Euler(0f, 32f, 0f);

            var locomotion = spawnGo.AddComponent<ColonyHeroLocomotion>();
            locomotion.Configure(Object.FindAnyObjectByType<IsometricCameraRig>());
            EditorUtility.SetDirty(locomotion);

            var actionCtrl = spawnGo.AddComponent<ColonyHeroActionController>();
            var colonyMeshes = ColonyHabitatMeshBuilder.BuildOrLoadAllMeshes();
            var colonyMats = ColonyWorldVisualBuilder.EnsureColonyMaterials();
            GameObject pickaxePrefab = ToolAssetsBuilder.EnsureMiningPickaxeAssets(out _);
            actionCtrl.ConfigureAssets(
                colonyMeshes["CrystalChunk"],
                colonyMeshes["BevelBox_Unit"],
                colonyMeshes["BevelBox_Flat"],
                colonyMats["SlateTrim"],
                colonyMats["CeramicWhite"],
                colonyMats["HabitatOrange"],
                colonyMats["GlowCyan"],
                colonyMats["GlowGold"],
                colonyMats["VfxParticleSoft"],
                colonyMats["VfxPlasmaBeam"],
                pickaxePrefab);
            EditorUtility.SetDirty(actionCtrl);

            var charMgr = coreRoot.GetComponentInChildren<CharacterManager>(true);
            if (charMgr == null)
            {
                var mgrGo = new GameObject("CharacterManager");
                mgrGo.transform.SetParent(coreRoot.transform, false);
                charMgr = mgrGo.AddComponent<CharacterManager>();
            }
            charMgr.Configure(defs, spawnGo.transform);
            EditorUtility.SetDirty(charMgr);

            // 2. İzole 3D Karakter Önizleme Stüdyosu (RenderTexture için - 10x harita kraterinin çok altında)
            stageRoot = new GameObject("--- CHARACTER 3D PREVIEW STAGE ---");
            stageRoot.transform.position = new Vector3(0f, -600f, 0f);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material padSilverMat = GetOrCreateStageMaterial($"{MatsFolder}/Mat_Pedestal_Silver.mat", urpLit, new Color(0.74f, 0.83f, 0.92f, 1f), 0.65f, 0.45f, Color.black);
            Material padGlowMat = GetOrCreateStageMaterial($"{MatsFolder}/Mat_Pedestal_CyanGlow.mat", urpLit, new Color(0.28f, 0.92f, 1.00f, 1f), 0.85f, 0.10f, new Color(0.22f, 0.88f, 1.00f, 1f) * 1.8f);

            // 3D Parlak Bilim-Kurgu Platformu (Fotoğraftaki gümüş-neon dairesel tabanın gerçek 3D karşılığı)
            var pedestalRoot = new GameObject("Pedestal3D");
            pedestalRoot.transform.SetParent(stageRoot.transform, false);
            pedestalRoot.transform.localPosition = new Vector3(0f, -0.06f, 0f);

            CreateStageCylinder("BaseRim", pedestalRoot.transform, Vector3.zero, new Vector3(1.18f, 0.055f, 1.18f), padSilverMat);
            CreateStageCylinder("GlowRing", pedestalRoot.transform, new Vector3(0f, 0.032f, 0f), new Vector3(1.06f, 0.032f, 1.06f), padGlowMat);
            CreateStageCylinder("InnerDeck", pedestalRoot.transform, new Vector3(0f, 0.048f, 0f), new Vector3(0.94f, 0.024f, 0.94f), padSilverMat);

            var mountGo = new GameObject("TurntableCharacterMount");
            mountGo.transform.SetParent(stageRoot.transform, false);
            mountGo.transform.localPosition = Vector3.zero;
            mountGo.transform.localRotation = Quaternion.identity;
            turntableMount = mountGo.transform;

            // Stüdyo Ana & Kontur Işıkları
            var keyLightGo = new GameObject("PreviewKeyLight");
            keyLightGo.transform.SetParent(stageRoot.transform, false);
            keyLightGo.transform.localPosition = new Vector3(1.6f, 2.6f, -2.4f);
            keyLightGo.transform.LookAt(stageRoot.transform.position + new Vector3(0f, 1.0f, 0f));
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 10f;
            keyLight.intensity = 5.5f;
            keyLight.color = new Color(0.98f, 0.98f, 1.0f, 1f);

            var rimLightGo = new GameObject("PreviewCyanRimLight");
            rimLightGo.transform.SetParent(stageRoot.transform, false);
            rimLightGo.transform.localPosition = new Vector3(-1.8f, 1.8f, 1.5f);
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.range = 9f;
            rimLight.intensity = 4.2f;
            rimLight.color = new Color(0.32f, 0.88f, 1.0f, 1f);

            // Önizleme Kamerası
            var camGo = new GameObject("CharacterPreviewCamera");
            camGo.transform.SetParent(stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.96f, -3.25f);
            camGo.transform.localRotation = Quaternion.Euler(2.5f, 0f, 0f);
            previewCam = camGo.AddComponent<Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.05f, 0.11f, 0.20f, 1f);
            previewCam.fieldOfView = 36f;
            previewCam.nearClipPlane = 0.2f;
            previewCam.farClipPlane = 14f;
            previewCam.enabled = true;

            stageRoot.SetActive(false);
        }

        public static GameObject BuildCharacterSelectPanel(
            Transform canvasTransform,
            Dictionary<string, Sprite> sprites,
            List<CharacterDefinitionSO> defs,
            GameObject stageRoot,
            Camera previewCam,
            Transform turntableMount)
        {
            var panel = new GameObject("CharacterSelectPanel");
            panel.transform.SetParent(canvasTransform, false);
            var pRt = panel.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            var dimImg = panel.AddComponent<UnityEngine.UI.Image>();
            dimImg.color = new Color(0.03f, 0.05f, 0.10f, 0.70f);

            var view = panel.AddComponent<CharacterSelectView>();

            Sprite dialogSp = GetSp(sprites, "CharacterSelect_Dialog_Exact");
            Sprite closeSp = GetSp(sprites, "Hangar_CloseX_Exact");
            Sprite greenBtnSp = GetSp(sprites, "UI_Btn_Green3D");
            Sprite blueBtnSp = GetSp(sprites, "UI_Btn_Blue3D");
            Sprite cardFrameSp = GetSp(sprites, "UI_Card_Neon");
            Sprite checkSp = GetSp(sprites, "DailyReward_Checkmark_Exact");

            var safeFrame = new GameObject("CharacterSelectSafeBounds");
            safeFrame.transform.SetParent(panel.transform, false);
            var safeRt = safeFrame.AddComponent<RectTransform>();
            safeRt.anchorMin = new Vector2(0.03f, 0.02f);
            safeRt.anchorMax = new Vector2(0.97f, 0.97f);
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            var win = new GameObject("CharacterSelectWindow");
            win.transform.SetParent(safeFrame.transform, false);
            win.AddComponent<RectTransform>();
            var arf = win.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 1794f / 1042f;

            var winImg = win.AddComponent<UnityEngine.UI.Image>();
            winImg.sprite = dialogSp;
            winImg.preserveAspect = false;
            winImg.color = Color.white;
            winImg.raycastTarget = true;

            // Üst Altın Başlık: "KARAKTERİNİ SEÇ"
            TMP_Text headerTitle = CreateBoxLabel("HeaderTitle", win.transform, 760f, 34f, 1162f, 148f, "KARAKTER SEÇ", 54f, new Color(1.00f, 0.84f, 0.26f, 1f), TextAlignmentOptions.Midline);
            headerTitle.outlineWidth = 0.22f;
            headerTitle.outlineColor = new Color(0.18f, 0.10f, 0.02f, 0.95f);

            // Sağ Üst Kırmızı X Kapatma
            UnityEngine.UI.Button closeBtn = CreateBoxSpriteButton("CloseButton", win.transform, 1762f, 46f, 1864f, 148f, closeSp, string.Empty, 0f, out _);

            // SOL BÖLÜM: Canlı 3D Dönen Karakter Sahnesi (x=136..806, y=196..852)
            var showcaseCard = CreateBoxImage("Showcase3DFrame", win.transform, 136f, 196f, 806f, 852f, cardFrameSp, new Color(0.05f, 0.11f, 0.20f, 0.96f), sliced: true);

            var rawSlot = new GameObject("Live3DViewportSlot");
            rawSlot.transform.SetParent(showcaseCard.transform, false);
            var slotRt = rawSlot.AddComponent<RectTransform>();
            slotRt.anchorMin = new Vector2(0.04f, 0.24f);
            slotRt.anchorMax = new Vector2(0.96f, 0.98f);
            slotRt.offsetMin = Vector2.zero;
            slotRt.offsetMax = Vector2.zero;

            var rawGo = new GameObject("Live3DRenderView");
            rawGo.transform.SetParent(rawSlot.transform, false);
            rawGo.AddComponent<RectTransform>();
            var rawArf = rawGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            rawArf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            rawArf.aspectRatio = 1f;
            var rawImg = rawGo.AddComponent<UnityEngine.UI.RawImage>();
            rawImg.color = Color.white;
            rawImg.raycastTarget = true;

            // Sol & Sağ 3D Döndürme Okları (< / >)
            UnityEngine.UI.Button rotLeftBtn = CreateBoxSpriteButton("RotateLeftBtn", win.transform, 156f, 444f, 232f, 536f, blueBtnSp, "<", 42f, out _, sliced: true);
            UnityEngine.UI.Button rotRightBtn = CreateBoxSpriteButton("RotateRightBtn", win.transform, 710f, 444f, 786f, 536f, blueBtnSp, ">", 42f, out _, sliced: true);

            // Seçili Karakter İsim, Rol ve Bonus Bilgisi
            TMP_Text pNameTxt = CreateBoxLabel("PreviewName", win.transform, 160f, 718f, 782f, 766f, "COMMANDER", 36f, Color.white, TextAlignmentOptions.Midline);
            TMP_Text pRoleTxt = CreateBoxLabel("PreviewRole", win.transform, 160f, 764f, 782f, 800f, "Koloni Komutanı", 22f, new Color(0.58f, 0.88f, 1f, 1f), TextAlignmentOptions.Midline);
            TMP_Text pBonusTxt = CreateBoxLabel("PreviewBonus", win.transform, 160f, 800f, 782f, 838f, "+%15 Tüm Maden Geliri", 22f, new Color(0.45f, 1.00f, 0.68f, 1f), TextAlignmentOptions.Midline);

            // Alt Onay Butonu: "KARAKTERİ SEÇ"
            UnityEngine.UI.Button confirmBtn = CreateBoxSpriteButton("SelectConfirmBtn", win.transform, 210f, 868f, 732f, 992f, greenBtnSp, "KARAKTERİ SEÇ", 38f, out TMP_Text confirmLbl, sliced: true);

            // SAĞ BÖLÜM: 6 Karakter Kartı (3 Sütun x 2 Satır -> COMMANDER, OPERATOR, MINER / SCOUT, SCIENTIST, MECHANIC)
            var entries = new List<CharacterSelectView.CharacterCardEntry>(defs.Count);
            const float startX = 842f, startY = 196f, cardW = 296f, cardH = 386f, gapX = 24f, gapY = 24f;

            for (int i = 0; i < defs.Count; i++)
            {
                CharacterDefinitionSO def = defs[i];
                int col = i % 3;
                int row = i / 3;
                float cx1 = startX + col * (cardW + gapX);
                float cy1 = startY + row * (cardH + gapY);
                float cx2 = cx1 + cardW;
                float cy2 = cy1 + cardH;

                var cardGo = CreateBoxImage($"CharCard_{def.characterId}", win.transform, cx1, cy1, cx2, cy2, cardFrameSp, Color.white, sliced: true);
                var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
                cardImg.raycastTarget = true;

                var cardBtn = cardGo.AddComponent<UnityEngine.UI.Button>();
                cardBtn.targetGraphic = cardImg;

                // Karakter Portresi (2.5K konsept görselinden birebir)
                var portGo = new GameObject("Portrait");
                portGo.transform.SetParent(cardGo.transform, false);
                var portRt = portGo.AddComponent<RectTransform>();
                portRt.anchorMin = new Vector2(0.07f, 0.20f);
                portRt.anchorMax = new Vector2(0.93f, 0.94f);
                portRt.offsetMin = Vector2.zero;
                portRt.offsetMax = Vector2.zero;
                var portImg = portGo.AddComponent<UnityEngine.UI.Image>();
                portImg.sprite = def.portraitSprite;
                portImg.preserveAspect = true;
                portImg.color = Color.white;
                portImg.raycastTarget = false;

                // Alt Karakter İsmi (COMMANDER, OPERATOR, MINER, SCOUT, SCIENTIST, MECHANIC)
                var titleBar = new GameObject("NameLabel");
                titleBar.transform.SetParent(cardGo.transform, false);
                var tbRt = titleBar.AddComponent<RectTransform>();
                tbRt.anchorMin = new Vector2(0.05f, 0.03f);
                tbRt.anchorMax = new Vector2(0.95f, 0.19f);
                tbRt.offsetMin = Vector2.zero;
                tbRt.offsetMax = Vector2.zero;
                var tbTmp = titleBar.AddComponent<TextMeshProUGUI>();
                tbTmp.text = def.displayName;
                tbTmp.fontStyle = FontStyles.Bold;
                tbTmp.color = Color.white;
                tbTmp.alignment = TextAlignmentOptions.Midline;
                tbTmp.textWrappingMode = TextWrappingModes.NoWrap;
                tbTmp.enableAutoSizing = true;
                tbTmp.fontSizeMin = 14f;
                tbTmp.fontSizeMax = 28f;
                tbTmp.raycastTarget = false;

                // Seçili Onay Rozeti (✓)
                var chkGo = new GameObject("EquippedCheckmark");
                chkGo.transform.SetParent(cardGo.transform, false);
                var chkRt = chkGo.AddComponent<RectTransform>();
                chkRt.anchorMin = new Vector2(0.72f, 0.76f);
                chkRt.anchorMax = new Vector2(0.95f, 0.95f);
                chkRt.offsetMin = Vector2.zero;
                chkRt.offsetMax = Vector2.zero;
                var chkImg = chkGo.AddComponent<UnityEngine.UI.Image>();
                chkImg.sprite = checkSp;
                chkImg.preserveAspect = true;
                chkImg.raycastTarget = false;

                entries.Add(new CharacterSelectView.CharacterCardEntry
                {
                    characterId = def.characterId,
                    cardButton = cardBtn,
                    borderHighlight = cardImg,
                    equippedBadge = chkGo
                });
            }

            view.WireReferences(
                closeBtn, confirmBtn, confirmLbl,
                rawImg, previewCam, turntableMount, stageRoot,
                rotLeftBtn, rotRightBtn,
                pNameTxt, pRoleTxt, pBonusTxt,
                entries);

            return panel;
        }

        private static GameObject BuildArticulatedCharacterPrefab(string charId, string meshBinPath, Material mat, string prefabPath)
        {
            var root = new GameObject($"Char3D_{charId}");
            var rig = root.AddComponent<CharacterRigController>();

            GetCharacterJointWorldCoords(
                charId,
                out float legX,
                out Vector3 rShW, out Vector3 rElW, out Vector3 rWrW,
                out Vector3 lShW, out Vector3 lElW, out Vector3 lWrW);

            // 16 eklemli tam insan iskeleti (Humanoid Skeleton: 0..15 kemik dizini mesh_core.py ile birebir eşleşir!)
            Transform hips   = CreateJointWorld("Hips", root.transform, new Vector3(0f, 0.820f, 0.006f));
            Transform spine  = CreateJointWorld("Spine", hips,          new Vector3(0f, 0.940f, 0.006f));
            Transform chest  = CreateJointWorld("Chest", spine,         new Vector3(0f, 1.100f, 0.006f));
            Transform head   = CreateJointWorld("Head", chest,          new Vector3(0f, 1.350f, 0.005f));

            Transform rUpArm = CreateJointWorld("RightUpperArm", chest,  rShW);
            Transform rFore  = CreateJointWorld("RightForearm",  rUpArm, rElW);
            Transform rHand  = CreateJointWorld("RightHand",     rFore,  rWrW);

            Transform lUpArm = CreateJointWorld("LeftUpperArm",  chest,  lShW);
            Transform lFore  = CreateJointWorld("LeftForearm",   lUpArm, lElW);
            Transform lHand  = CreateJointWorld("LeftHand",      lFore,  lWrW);

            Transform rThigh = CreateJointWorld("RightThigh", hips,   new Vector3(-legX, 0.790f, 0.006f));
            Transform rShin  = CreateJointWorld("RightShin",  rThigh, new Vector3(-legX, 0.480f, 0.005f));
            Transform rFoot  = CreateJointWorld("RightFoot",  rShin,  new Vector3(-legX, 0.130f, 0.005f));

            Transform lThigh = CreateJointWorld("LeftThigh",  hips,   new Vector3( legX, 0.790f, 0.006f));
            Transform lShin  = CreateJointWorld("LeftShin",   lThigh, new Vector3( legX, 0.480f, 0.005f));
            Transform lFoot  = CreateJointWorld("LeftFoot",   lShin,  new Vector3( legX, 0.130f, 0.005f));

            Transform[] bones =
            {
                hips, spine, chest, head,
                rUpArm, rFore, rHand,
                lUpArm, lFore, lHand,
                rThigh, rShin, rFoot,
                lThigh, lShin, lFoot
            };

            if (File.Exists(meshBinPath))
            {
                var meshGo = new GameObject("Body_SkinnedMesh");
                meshGo.transform.SetParent(root.transform, false);
                meshGo.transform.localPosition = Vector3.zero;
                meshGo.transform.localRotation = Quaternion.identity;

                string skinnedAssetPath = $"{MeshesFolder}/SkinnedMesh_{charId}.asset";
                Mesh skinnedMesh = BuildVolumetricSkinnedMeshFromBin(charId, meshBinPath, bones, meshGo.transform, skinnedAssetPath);

                var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = skinnedMesh;
                smr.bones = bones;
                smr.rootBone = hips;
                smr.sharedMaterial = mat;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.receiveShadows = true;
                smr.updateWhenOffscreen = true;
            }

            bool twoHandedCarry = charId == "Miner";
            bool heldLeft = charId == "Commander" || charId == "Scout" || charId == "Scientist" || charId == "Operator" || charId == "Mechanic";
            bool heldRight = charId == "Scientist" || charId == "Mechanic";

            rig.BindHumanoidJoints(
                hips, spine, chest, head,
                rUpArm, rFore, rHand,
                lUpArm, lFore, lHand,
                rThigh, rShin, rFoot,
                lThigh, lShin, lFoot,
                twoHandedCarry, heldLeft, heldRight);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void GetCharacterJointWorldCoords(
            string charId,
            out float legX,
            out Vector3 rSh, out Vector3 rEl, out Vector3 rWr,
            out Vector3 lSh, out Vector3 lEl, out Vector3 lWr)
        {
            switch (charId)
            {
                case "Miner":
                    legX = 0.148f;
                    rSh = new Vector3(-0.265f, 1.205f,  0.010f); rEl = new Vector3(-0.345f, 0.995f, -0.045f); rWr = new Vector3(-0.235f, 0.835f, -0.185f);
                    lSh = new Vector3( 0.265f, 1.205f,  0.010f); lEl = new Vector3( 0.335f, 1.005f, -0.055f); lWr = new Vector3( 0.165f, 0.855f, -0.235f);
                    break;
                case "Commander":
                    legX = 0.118f;
                    rSh = new Vector3(-0.225f, 1.185f,  0.008f); rEl = new Vector3(-0.268f, 1.005f,  0.018f); rWr = new Vector3(-0.278f, 0.820f, -0.022f);
                    lSh = new Vector3( 0.225f, 1.185f,  0.008f); lEl = new Vector3( 0.268f, 1.005f,  0.025f); lWr = new Vector3( 0.215f, 0.995f, -0.155f);
                    break;
                case "Scout":
                    legX = 0.092f;
                    rSh = new Vector3(-0.148f, 1.215f,  0.008f); rEl = new Vector3(-0.195f, 1.015f,  0.005f); rWr = new Vector3(-0.205f, 0.855f, -0.045f);
                    lSh = new Vector3( 0.148f, 1.215f,  0.008f); lEl = new Vector3( 0.198f, 1.015f, -0.015f); lWr = new Vector3( 0.185f, 1.025f, -0.180f);
                    break;
                case "Scientist":
                    legX = 0.102f;
                    rSh = new Vector3(-0.148f, 1.215f,  0.012f); rEl = new Vector3(-0.205f, 0.995f,  0.005f); rWr = new Vector3(-0.132f, 0.960f, -0.175f);
                    lSh = new Vector3( 0.148f, 1.215f,  0.012f); lEl = new Vector3( 0.205f, 0.995f,  0.005f); lWr = new Vector3( 0.145f, 0.955f, -0.172f);
                    break;
                case "Mechanic":
                    legX = 0.105f;
                    rSh = new Vector3(-0.152f, 1.215f,  0.008f); rEl = new Vector3(-0.245f, 1.075f, -0.025f); rWr = new Vector3(-0.285f, 1.215f, -0.135f);
                    lSh = new Vector3( 0.152f, 1.215f,  0.008f); lEl = new Vector3( 0.235f, 1.045f,  0.012f); lWr = new Vector3( 0.238f, 0.835f, -0.025f);
                    break;
                default: // Operator
                    legX = 0.095f;
                    rSh = new Vector3(-0.145f, 1.225f,  0.006f); rEl = new Vector3(-0.205f, 1.025f,  0.005f); rWr = new Vector3(-0.195f, 0.855f, -0.045f);
                    lSh = new Vector3( 0.145f, 1.225f,  0.006f); lEl = new Vector3( 0.205f, 1.025f,  0.005f); lWr = new Vector3( 0.125f, 0.995f, -0.175f);
                    break;
            }
        }

        private static Transform CreateJointWorld(string name, Transform parent, Vector3 worldPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        private static Mesh BuildVolumetricSkinnedMeshFromBin(string charId, string binPath, Transform[] bones, Transform meshTransform, string assetPath)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = m == null;
            if (isNew)
            {
                m = new Mesh { name = $"Skinned3D_{charId}" };
            }
            else
            {
                m.Clear();
            }
            m.indexFormat = IndexFormat.UInt32;

            Vector3[] verts;
            Vector3[] normals;
            Color[] colors;
            Vector2[] uv2;
            int[] tris;

            int[] explicitB0 = null;
            int[] explicitB1 = null;
            float[] explicitW0 = null;
            float[] explicitW1 = null;

            using (var fs = File.OpenRead(binPath))
            using (var br = new BinaryReader(fs))
            {
                int vCount = (int)br.ReadUInt32();
                int tCount = (int)br.ReadUInt32();

                verts = new Vector3[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                }

                normals = new Vector3[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    normals[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                }

                colors = new Color[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    float r = br.ReadSingle();
                    float g = br.ReadSingle();
                    float b = br.ReadSingle();
                    float a = br.ReadSingle();
                    Color c = new Color(r, g, b, a);
                    colors[i] = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
                }

                uv2 = new Vector2[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    uv2[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
                }

                tris = new int[tCount * 3];
                for (int i = 0; i < tris.Length; i++)
                {
                    tris[i] = br.ReadInt32();
                }

                if (fs.Position + 4 <= fs.Length)
                {
                    uint magic = br.ReadUInt32();
                    if (magic == 0x324E4F42u && fs.Position + vCount * 16 <= fs.Length) // 'BON2' 16-bone dual-weight table
                    {
                        explicitB0 = new int[vCount];
                        explicitB1 = new int[vCount];
                        explicitW0 = new float[vCount];
                        explicitW1 = new float[vCount];
                        for (int i = 0; i < vCount; i++) explicitB0[i] = Mathf.Clamp(br.ReadInt32(), 0, bones.Length - 1);
                        for (int i = 0; i < vCount; i++) explicitB1[i] = Mathf.Clamp(br.ReadInt32(), 0, bones.Length - 1);
                        for (int i = 0; i < vCount; i++) explicitW0[i] = br.ReadSingle();
                        for (int i = 0; i < vCount; i++) explicitW1[i] = br.ReadSingle();
                    }
                    else if (magic == 0x424F4E45u && fs.Position + vCount * 4 <= fs.Length) // 'BONE' single-bone table
                    {
                        explicitB0 = new int[vCount];
                        for (int i = 0; i < vCount; i++) explicitB0[i] = Mathf.Clamp(br.ReadInt32(), 0, bones.Length - 1);
                    }
                }
            }

            var weights = new BoneWeight[verts.Length];
            if (explicitB0 != null && explicitW0 != null)
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    float w0 = Mathf.Max(0f, explicitW0[i]);
                    float w1 = Mathf.Max(0f, explicitW1[i]);
                    float sum = w0 + w1;
                    if (sum < 1e-5f)
                    {
                        weights[i].boneIndex0 = explicitB0[i];
                        weights[i].weight0 = 1f;
                    }
                    else
                    {
                        weights[i].boneIndex0 = explicitB0[i];
                        weights[i].weight0 = w0 / sum;
                        if (w1 > 1e-4f)
                        {
                            weights[i].boneIndex1 = explicitB1[i];
                            weights[i].weight1 = w1 / sum;
                        }
                    }
                }
            }
            else if (explicitB0 != null)
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    weights[i].boneIndex0 = explicitB0[i];
                    weights[i].weight0 = 1f;
                }
            }
            else
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    weights[i].boneIndex0 = 2;
                    weights[i].weight0 = 1f;
                }
            }

            var bindposes = new Matrix4x4[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                bindposes[b] = bones[b].worldToLocalMatrix * meshTransform.localToWorldMatrix;
            }

            m.vertices = verts;
            m.normals = normals;
            m.colors = colors;
            m.uv2 = uv2;
            m.triangles = tris;
            m.boneWeights = weights;
            m.bindposes = bindposes;
            m.RecalculateBounds();

            if (isNew)
            {
                AssetDatabase.CreateAsset(m, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        private static void AssignTopTwoBoneWeights(ref BoneWeight bw, float wTorso, float wHead, float wLArm, float wRArm, float wLLeg, float wRLeg)
        {
            // Bone indices: 1=Torso, 2=Head, 3=LeftArm, 4=RightArm, 5=LeftLeg, 6=RightLeg
            float[] vals = { 0f, wTorso, wHead, wLArm, wRArm, wLLeg, wRLeg };
            int best1 = 1, best2 = 0;
            for (int i = 1; i < vals.Length; i++)
            {
                if (vals[i] > vals[best1]) best1 = i;
            }
            for (int i = 1; i < vals.Length; i++)
            {
                if (i != best1 && vals[i] > vals[best2]) best2 = i;
            }
            float v1 = vals[best1];
            float v2 = best2 > 0 ? vals[best2] : 0f;
            float sum = v1 + v2;
            if (sum < 1e-5f)
            {
                bw.boneIndex0 = 1;
                bw.weight0 = 1f;
                return;
            }
            bw.boneIndex0 = best1;
            bw.weight0 = v1 / sum;
            if (v2 > 1e-4f)
            {
                bw.boneIndex1 = best2;
                bw.weight1 = v2 / sum;
            }
        }

        private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static void CreateStageCylinder(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = name;
            cyl.transform.SetParent(parent, false);
            cyl.transform.localPosition = localPos;
            cyl.transform.localScale = localScale;
            Collider col = cyl.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = cyl.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static Material GetOrCreateStageMaterial(string path, Shader shader, Color baseCol, float smooth, float metal, Color emission)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.maxColorComponent > 0.01f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void ConfigureTextureImport(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            if (imp.textureType != TextureImporterType.Default || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed)
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureModelImport(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None || !imp.isReadable)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.isReadable = true;
                imp.importNormals = ModelImporterNormals.Import;
                imp.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            int idx = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, idx);
            string child = folderPath.Substring(idx + 1);
            AssetDatabase.CreateFolder(parent, child);
        }

        private static Sprite GetSp(Dictionary<string, Sprite> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out Sprite sp) ? sp : null;
        }

        private static void SetBox(GameObject go, float x1, float y1, float x2, float y2)
        {
            const float WX = 74f, WY = 18f, WW = 1794f, WH = 1042f;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2((x1 - WX) / WW, 1f - ((y2 - WY) / WH));
            rt.anchorMax = new Vector2((x2 - WX) / WW, 1f - ((y1 - WY) / WH));
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static GameObject CreateBoxImage(string name, Transform parent, float x1, float y1, float x2, float y2, Sprite sp, Color col, bool sliced = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetBox(go, x1, y1, x2, y2);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sp;
            img.color = col;
            img.raycastTarget = false;
            if (sliced && sp != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return go;
        }

        private static TMP_Text CreateBoxLabel(string name, Transform parent, float x1, float y1, float x2, float y2, string text, float maxSize, Color col, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetBox(go, x1, y1, x2, y2);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = maxSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = col;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = maxSize;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateBoxSpriteButton(string name, Transform parent, float x1, float y1, float x2, float y2, Sprite sp, string labelText, float fontSize, out TMP_Text lbl, bool sliced = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SetBox(go, x1, y1, x2, y2);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sp;
            img.color = Color.white;
            if (sliced && sp != null) img.type = UnityEngine.UI.Image.Type.Sliced;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            if (!string.IsNullOrEmpty(labelText))
            {
                var lGo = new GameObject("Label");
                lGo.transform.SetParent(go.transform, false);
                var lRt = lGo.AddComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.06f, 0.08f);
                lRt.anchorMax = new Vector2(0.94f, 0.92f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
                lbl = lGo.AddComponent<TextMeshProUGUI>();
                lbl.text = labelText;
                lbl.fontSize = fontSize;
                lbl.fontStyle = FontStyles.Bold;
                lbl.color = Color.white;
                lbl.alignment = TextAlignmentOptions.Midline;
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 14f;
                lbl.fontSizeMax = fontSize;
                lbl.raycastTarget = false;
            }
            else
            {
                lbl = null;
            }

            return btn;
        }

        /// <summary>
        /// GameplayHUDPanel sol-alt güvenli alanına 360° Bilim-Kurgu Hareket Kontrol Butonu (Analog Joystick) + Koşu Modu butonu kurar.
        /// </summary>
        public static MovementJoystickControl BuildOrUpdateMovementControlUI(Transform hudPanelTransform)
        {
            if (hudPanelTransform == null) return null;

            Transform existing = hudPanelTransform.Find("MovementControlWidget");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Sprite ringSp = LoadOrImportUiSprite("Assets/_Game/Art/UI/UI_Joystick_Ring.png");
            Sprite knobSp = LoadOrImportUiSprite("Assets/_Game/Art/UI/UI_Joystick_Knob.png");

            var widgetRoot = new GameObject("MovementControlWidget");
            widgetRoot.transform.SetParent(hudPanelTransform, false);
            var wRt = widgetRoot.AddComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0f, 0f);
            wRt.anchorMax = new Vector2(0f, 0f);
            wRt.pivot = new Vector2(0f, 0f);
            // Sol-alt güvenli köşe konumlandırması (yalnızca 360° analog kontrol joysticki)
            wRt.anchoredPosition = new Vector2(42f, 42f);
            wRt.sizeDelta = new Vector2(212f, 212f);

            // 1. Dairesel 360° Hareket Kontrol Pad'i (212x212)
            var padGo = new GameObject("MovementPadButton");
            padGo.transform.SetParent(widgetRoot.transform, false);
            var padRt = padGo.AddComponent<RectTransform>();
            padRt.anchorMin = new Vector2(0.5f, 0f);
            padRt.anchorMax = new Vector2(0.5f, 0f);
            padRt.pivot = new Vector2(0.5f, 0f);
            padRt.anchoredPosition = Vector2.zero;
            padRt.sizeDelta = new Vector2(212f, 212f);

            var ringImg = padGo.AddComponent<UnityEngine.UI.Image>();
            ringImg.sprite = ringSp;
            ringImg.color = new Color(0.26f, 0.86f, 1.00f, 0.88f);
            ringImg.raycastTarget = true;

            var joystick = padGo.AddComponent<MovementJoystickControl>();

            // Yön İndikatörleri (LiberationSans SDF içinde %100 desteklenen keskin şevronlar)
            TMP_Text upTxt = CreatePadArrow("ArrowUp", padGo.transform, new Vector2(0f, 76f), "▲", 90f);
            TMP_Text downTxt = CreatePadArrow("ArrowDown", padGo.transform, new Vector2(0f, -76f), "▼", -90f);
            TMP_Text leftTxt = CreatePadArrow("ArrowLeft", padGo.transform, new Vector2(-76f, 0f), "<", 0f);
            TMP_Text rightTxt = CreatePadArrow("ArrowRight", padGo.transform, new Vector2(76f, 0f), ">", 0f);

            // Merkez Sürüklenebilir Parlak Kontrol Topuzu ("HAREKET")
            var knobGo = new GameObject("ThumbKnob");
            knobGo.transform.SetParent(padGo.transform, false);
            var knobRt = knobGo.AddComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = Vector2.zero;
            knobRt.sizeDelta = new Vector2(92f, 92f);

            var knobImg = knobGo.AddComponent<UnityEngine.UI.Image>();
            knobImg.sprite = knobSp;
            knobImg.color = new Color(0.14f, 0.58f, 0.88f, 0.94f);
            knobImg.raycastTarget = false;

            var knobLblGo = new GameObject("KnobLabel");
            knobLblGo.transform.SetParent(knobGo.transform, false);
            var klRt = knobLblGo.AddComponent<RectTransform>();
            klRt.anchorMin = Vector2.zero;
            klRt.anchorMax = Vector2.one;
            klRt.offsetMin = Vector2.zero;
            klRt.offsetMax = Vector2.zero;
            var knobTmp = knobLblGo.AddComponent<TextMeshProUGUI>();
            knobTmp.text = "HAREKET";
            knobTmp.fontSize = 15f;
            knobTmp.fontStyle = FontStyles.Bold;
            knobTmp.color = Color.white;
            knobTmp.alignment = TextAlignmentOptions.Midline;
            knobTmp.raycastTarget = false;
            var knobShadow = knobLblGo.AddComponent<UnityEngine.UI.Shadow>();
            knobShadow.effectColor = new Color(0.02f, 0.06f, 0.14f, 0.92f);
            knobShadow.effectDistance = new Vector2(1.5f, -1.5f);

            joystick.WireReferences(
                padRt, knobRt, ringImg, knobImg,
                upTxt, downTxt, leftTxt, rightTxt,
                null, null, null, 60f);

            // 2. Joystick'in hemen sağ-üst çaprazında (45° radyal yay) 1. Şahıs / İzometrik Kamera Geçiş Butonu
            Sprite camIsoSp = LoadOrImportUiSprite("Assets/_Game/Art/UI/HudExact/Hud_Btn_Camera_Iso.png");
            Sprite camFpsSp = LoadOrImportUiSprite("Assets/_Game/Art/UI/HudExact/Hud_Btn_Camera_Fps.png");

            var camBtnGo = new GameObject("CameraToggleButton");
            camBtnGo.transform.SetParent(widgetRoot.transform, false);
            var cbRt = camBtnGo.AddComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0f, 0f);
            cbRt.anchorMax = new Vector2(0f, 0f);
            cbRt.pivot = new Vector2(0.5f, 0.5f);
            cbRt.anchoredPosition = new Vector2(223f, 223f);
            cbRt.sizeDelta = new Vector2(92f, 92f);

            var camBtnImg = camBtnGo.AddComponent<UnityEngine.UI.Image>();
            camBtnImg.sprite = camIsoSp;
            camBtnImg.preserveAspect = true;
            camBtnImg.color = Color.white;
            camBtnImg.raycastTarget = true;

            var camBtn = camBtnGo.AddComponent<UnityEngine.UI.Button>();
            camBtn.targetGraphic = camBtnImg;
            var camColors = camBtn.colors;
            camColors.normalColor = Color.white;
            camColors.highlightedColor = new Color(0.94f, 1.0f, 1.0f, 1f);
            camColors.pressedColor = new Color(0.78f, 0.88f, 0.96f, 1f);
            camColors.fadeDuration = 0.08f;
            camBtn.colors = camColors;

            var camToggleCtrl = camBtnGo.AddComponent<CameraViewToggleControl>();
            var sceneCamRig = Object.FindAnyObjectByType<AstroCore.CameraInput.IsometricCameraRig>();
            camToggleCtrl.WireReferences(camBtn, camBtnImg, camIsoSp, camFpsSp, sceneCamRig);

            EditorUtility.SetDirty(widgetRoot);
            return joystick;
        }

        private static TMP_Text CreatePadArrow(string name, Transform parent, Vector2 anchoredPos, string symbol, float zRotDeg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(36f, 36f);
            rt.localRotation = Quaternion.Euler(0f, 0f, zRotDeg);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = zRotDeg != 0f ? ">" : symbol;
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.55f, 0.82f, 0.96f, 0.55f);
            tmp.alignment = TextAlignmentOptions.Midline;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite LoadOrImportUiSprite(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
