using System.Collections.Generic;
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

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            var definitions = new List<CharacterDefinitionSO>(Specs.Length);

            for (int i = 0; i < Specs.Length; i++)
            {
                var s = Specs[i];
                string texPath = $"{ModelsFolder}/Char_{s.id}_Tex.png";
                string objPath = $"{ModelsFolder}/Char_{s.id}.obj";

                ConfigureTextureImport(texPath);
                ConfigureModelImport(objPath);

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                GameObject importedModel = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);

                // URP Lit Materyal (Default-Material asla kullanılmaz)
                string matPath = $"{MatsFolder}/Mat_Char_{s.id}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.shader = urpLit;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", tex);
                    mat.SetColor("_EmissionColor", new Color(0.30f, 0.30f, 0.32f, 1f));
                }
                EditorUtility.SetDirty(mat);

                // Eklemli 3D Prefab (Hips -> Torso -> Head / LeftArm / RightArm, Hips -> LeftLeg / RightLeg)
                string prefabPath = $"{PrefabsFolder}/Prefab_Char_{s.id}.prefab";
                GameObject prefab = BuildArticulatedCharacterPrefab(s.id, importedModel, mat, prefabPath);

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

            // 1. Koloni Üssü Üzerinde Seçili 3D Karakterin Doğacağı Nokta
            DroneHub hub = Object.FindAnyObjectByType<DroneHub>();
            Transform spawnParent = hub != null ? hub.transform : coreRoot.transform;
            Transform existingSpawn = spawnParent.Find("ColonyHeroSpawnPoint");
            if (existingSpawn != null) Object.DestroyImmediate(existingSpawn.gameObject);

            var spawnGo = new GameObject("ColonyHeroSpawnPoint");
            spawnGo.transform.SetParent(spawnParent, false);
            spawnGo.transform.localPosition = new Vector3(-2.35f, 0.02f, -1.65f);
            spawnGo.transform.localRotation = Quaternion.Euler(0f, -20f, 0f);

            var charMgr = coreRoot.GetComponentInChildren<CharacterManager>(true);
            if (charMgr == null)
            {
                var mgrGo = new GameObject("CharacterManager");
                mgrGo.transform.SetParent(coreRoot.transform, false);
                charMgr = mgrGo.AddComponent<CharacterManager>();
            }
            charMgr.Configure(defs, spawnGo.transform);
            EditorUtility.SetDirty(charMgr);

            // 2. İzole 3D Karakter Önizleme Stüdyosu (RenderTexture için)
            stageRoot = new GameObject("--- CHARACTER 3D PREVIEW STAGE ---");
            stageRoot.transform.position = new Vector3(0f, -260f, 0f);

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

        private static GameObject BuildArticulatedCharacterPrefab(string charId, GameObject importedObj, Material mat, string prefabPath)
        {
            var root = new GameObject($"Char3D_{charId}");
            var rig = root.AddComponent<CharacterRigController>();

            // Anatomik 3D iskelet kemikleri (Tek parça SkinnedMeshRenderer ile kesintisiz yürüme/koşma animasyonlarına hazır!)
            Transform hips = CreateJoint("Hips", root.transform, new Vector3(0f, 0.85f, 0f));
            Transform torso = CreateJoint("Torso", hips, Vector3.zero);
            Transform head = CreateJoint("Head", torso, new Vector3(0f, 0.48f, 0f));
            Transform leftArm = CreateJoint("LeftArm", torso, new Vector3(-0.22f, 0.42f, 0f));
            Transform rightArm = CreateJoint("RightArm", torso, new Vector3(0.22f, 0.42f, 0f));
            Transform leftLeg = CreateJoint("LeftLeg", hips, new Vector3(-0.11f, 0f, 0f));
            Transform rightLeg = CreateJoint("RightLeg", hips, new Vector3(0.11f, 0f, 0f));

            Transform[] bones = { hips, torso, head, leftArm, rightArm, leftLeg, rightLeg };

            if (importedObj != null)
            {
                MeshFilter mf = importedObj.GetComponentInChildren<MeshFilter>(true);
                if (mf != null && mf.sharedMesh != null)
                {
                    var meshGo = new GameObject("Body_SkinnedMesh");
                    meshGo.transform.SetParent(root.transform, false);
                    meshGo.transform.localPosition = Vector3.zero;
                    meshGo.transform.localRotation = Quaternion.identity;

                    string skinnedAssetPath = $"{MeshesFolder}/SkinnedMesh_{charId}.asset";
                    Mesh skinnedMesh = BuildSeamlessSkinnedMeshAsset(mf.sharedMesh, bones, meshGo.transform, skinnedAssetPath);

                    var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                    smr.sharedMesh = skinnedMesh;
                    smr.bones = bones;
                    smr.rootBone = hips;
                    smr.sharedMaterial = mat;
                    smr.shadowCastingMode = ShadowCastingMode.On;
                    smr.receiveShadows = true;
                    smr.updateWhenOffscreen = true;
                }
            }

            rig.BindJoints(hips, torso, head, leftArm, rightArm, leftLeg, rightLeg);

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static Mesh BuildSeamlessSkinnedMeshAsset(Mesh src, Transform[] bones, Transform meshTransform, string assetPath)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool isNew = m == null;
            if (isNew)
            {
                m = new Mesh { name = $"Skinned_{src.name}" };
            }
            else
            {
                m.Clear();
            }

            Vector3[] verts = src.vertices;
            Vector2[] uvs = src.uv;
            int[] tris = src.triangles;

            // Konum bazlı kaynaklanmış (position-welded) pürüzsüz normaller: UV birleşim çizgilerinde %100 sıfır kırılma garantisi!
            var weldedNormals = new Dictionary<Vector3Int, Vector3>(verts.Length);
            var keys = new Vector3Int[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                keys[i] = new Vector3Int(
                    Mathf.RoundToInt(v.x * 10000f),
                    Mathf.RoundToInt(v.y * 10000f),
                    Mathf.RoundToInt(v.z * 10000f));
                if (!weldedNormals.ContainsKey(keys[i]))
                {
                    weldedNormals[keys[i]] = Vector3.zero;
                }
            }

            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Vector3 fn = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                weldedNormals[keys[i0]] += fn;
                weldedNormals[keys[i1]] += fn;
                weldedNormals[keys[i2]] += fn;
            }

            var finalNormals = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 wn = weldedNormals[keys[i]];
                finalNormals[i] = wn.sqrMagnitude > 1e-12f ? wn.normalized : Vector3.back;
            }

            // Yumuşak geçişli kemik ağırlıkları (0:Hips, 1:Torso, 2:Head, 3:LeftArm, 4:RightArm, 5:LeftLeg, 6:RightLeg)
            var weights = new BoneWeight[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                float wHead = Mathf.SmoothStep(0f, 1f, (v.y - 1.26f) / 0.14f);
                float wLegs = Mathf.SmoothStep(0f, 1f, (0.88f - v.y) / 0.14f);
                float wTorsoRegion = Mathf.Clamp01(1f - wHead - wLegs);

                float wLeftArm = wTorsoRegion * Mathf.SmoothStep(0f, 1f, (-v.x - 0.18f) / 0.10f) * Mathf.SmoothStep(0f, 1f, (v.y - 0.72f) / 0.12f);
                float wRightArm = wTorsoRegion * Mathf.SmoothStep(0f, 1f, (v.x - 0.18f) / 0.10f) * Mathf.SmoothStep(0f, 1f, (v.y - 0.72f) / 0.12f);
                float wTorso = Mathf.Max(0f, wTorsoRegion - wLeftArm - wRightArm);

                float legRightRatio = Mathf.SmoothStep(0f, 1f, (v.x + 0.03f) / 0.06f);
                float wLeftLeg = wLegs * (1f - legRightRatio);
                float wRightLeg = wLegs * legRightRatio;

                AssignTopTwoBoneWeights(ref weights[i], wTorso, wHead, wLeftArm, wRightArm, wLeftLeg, wRightLeg);
            }

            var bindposes = new Matrix4x4[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                bindposes[b] = bones[b].worldToLocalMatrix * meshTransform.localToWorldMatrix;
            }

            m.vertices = verts;
            m.uv = uvs;
            m.normals = finalNormals;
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
    }
}
