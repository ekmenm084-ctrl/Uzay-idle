using System.Collections.Generic;
using AstroCore.Art;
using AstroCore.Buildings;
using AstroCore.CameraInput;
using AstroCore.Planets;
using AstroCore.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace AstroCore.Characters
{
    /// <summary>
    /// Koloni karakterinin fiziksel eylem ve görsel geri bildirim katmanı:
    /// 1) Sırtta doluluk oranına göre büyüyen gerçek 3D Cevher Çantası (HeroOreBackpack)
    /// 2) Maden kazarken çift el Plazma Kesici, titreşimli Lazer Işını ve Kristal Kıvılcımları
    /// 3) Madenden çantaya ve çantadan 4 Cam Siloya kavis çizerek uçan havuzlanmış (ObjectPool) 3D Kristaller
    /// 4) Mars zemininde yürürken/koşarken adımlarla senkronize kızıl toz puf partikülleri
    /// </summary>
    public sealed class ColonyHeroActionController : MonoBehaviour
    {
        private sealed class FlyingCrystalArc
        {
            public GameObject Root;
            public Transform Tf;
            public MeshRenderer MeshRen;
            public TrailRenderer Trail;
            public Vector3 StartWorld;
            public Transform DynamicEndTarget;
            public Vector3 FallbackEndWorld;
            public float ArcHeight;
            public float Duration;
            public float Elapsed;
            public bool TriggerBackpackPopOnArrive;
            public bool TriggerSiloBurstOnArrive;
        }

        [Header("3D Geometri ve Palet Materyalleri")]
        [SerializeField] private GameObject miningPickaxePrefab;
        [SerializeField] private Mesh crystalMesh;
        [SerializeField] private Mesh bevelBoxUnitMesh;
        [SerializeField] private Mesh bevelBoxFlatMesh;
        [SerializeField] private Material frameSlateMat;
        [SerializeField] private Material ceramicWhiteMat;
        [SerializeField] private Material accentOrangeMat;
        [SerializeField] private Material cyanGlowMat;
        [SerializeField] private Material goldGlowMat;
        [SerializeField] private Material softParticleMat;
        [SerializeField] private Material plasmaBeamMat;

        private ColonyHeroLocomotion locomotion;
        private IsometricCameraRig cameraRig;
        private ColonyBaseController boundBase;
        private CharacterRigController boundRig;

        private Transform backpackRoot;
        private readonly List<Renderer> heroAttachmentRenderers = new List<Renderer>(16);
        private Transform[] backpackOreSlots;
        private float backpackPopTimer;
        private Vector3 backpackBaseScale = Vector3.one;

        private GameObject cutterToolRoot;
        private Transform cutterMuzzle;
        private GameObject fpPickaxeRoot;
        private Transform fpPickaxeStrikePoint;
        private float fpSwingTimer = -1f;
        private float fpSwingCooldown;
        private bool fpStrikeDeliveredThisSwing;
        private bool fpPointerDownOutsideUi;
        private Vector2 fpPointerDownPos;
        private float fpIdlePhase;
        private bool wasFirstPersonLastFrame;
        private float isoSwingTimer = -1f;
        private bool isoStrikeDelivered;
        private MiningStation isoStrikeTarget;
        private bool isoPointerDownOutsideUi;
        private Vector2 isoPointerDownPos;
        private LineRenderer laserLine;
        private Light laserImpactLight;

        private Transform fxContainerRoot;
        private ParticleSystem footDustPs;
        private ParticleSystem miningSparksPs;
        private ParticleSystem siloDepositBurstPs;
        private float sparkEmitAccumulator;
        private float depositPoseHoldTimer;

        private UnityEngine.Pool.ObjectPool<FlyingCrystalArc> crystalArcPool;
        private readonly List<FlyingCrystalArc> activeArcs = new List<FlyingCrystalArc>(16);
        private Texture2D runtimeDiscTex;
        private Material runtimeSoftParticleMat;
        private Material runtimePlasmaBeamMat;

        public bool IsActivelyMining { get; private set; }
        public bool IsFirstPersonSwinging => fpSwingTimer >= 0f;
        public int VisibleBackpackCrystalCount { get; private set; }
        public int ActiveFlyingCrystalCount => activeArcs.Count;

        public void ConfigureAssets(
            Mesh crystal,
            Mesh boxUnit,
            Mesh boxFlat,
            Material slateMat,
            Material whiteMat,
            Material orangeMat,
            Material cyanMat,
            Material goldMat,
            Material particleSoft,
            Material beamMat,
            GameObject pickaxePrefab = null)
        {
            crystalMesh = crystal;
            bevelBoxUnitMesh = boxUnit;
            bevelBoxFlatMesh = boxFlat;
            frameSlateMat = slateMat;
            ceramicWhiteMat = whiteMat;
            accentOrangeMat = orangeMat;
            cyanGlowMat = cyanMat;
            goldGlowMat = goldMat;
            softParticleMat = particleSoft;
            plasmaBeamMat = beamMat;
            if (pickaxePrefab != null) miningPickaxePrefab = pickaxePrefab;
        }

        private void Awake()
        {
            locomotion = GetComponent<ColonyHeroLocomotion>();
            cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            EnsureRuntimeFallbackAssets();
            InitializePoolsAndVfx();
        }

        private void OnDestroy()
        {
            if (fpPickaxeRoot != null) Destroy(fpPickaxeRoot);
            if (fxContainerRoot != null) Destroy(fxContainerRoot.gameObject);
            if (runtimeSoftParticleMat != null) Destroy(runtimeSoftParticleMat);
            if (runtimePlasmaBeamMat != null) Destroy(runtimePlasmaBeamMat);
            if (runtimeDiscTex != null) Destroy(runtimeDiscTex);
        }

        private void OnEnable()
        {
            TryBindBaseEvents();
        }

        private void OnDisable()
        {
            UnbindBaseEvents();
            UnbindRig();
            SetLaserActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (crystalMesh == null || cyanGlowMat == null)
            {
                EnsureRuntimeFallbackAssets();
            }
            if (fxContainerRoot == null || footDustPs == null || laserLine == null)
            {
                InitializePoolsAndVfx();
            }
            TryBindBaseEvents();
            EnsureRigAndAttachments();
            UpdateHeroActionAndLookState(dt);
            UpdateFirstPersonPickaxeAndInput(dt);
            UpdateBackpackVisualFill(dt);
            UpdateFlyingCrystalArcs(dt);
            SyncFirstPersonVisibility();
        }

        private void EnsureRuntimeFallbackAssets()
        {
            ColonyBaseController baseCtrl = ColonyBaseController.Instance != null
                ? ColonyBaseController.Instance
                : FindAnyObjectByType<ColonyBaseController>();

            if (baseCtrl != null && (crystalMesh == null || bevelBoxUnitMesh == null || cyanGlowMat == null))
            {
                MeshFilter[] mfs = baseCtrl.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    Mesh m = mfs[i].sharedMesh;
                    if (m == null) continue;
                    if (crystalMesh == null && m.name == "Mesh_Hab_CrystalChunk") crystalMesh = m;
                    else if (bevelBoxUnitMesh == null && m.name == "Mesh_Hab_BevelBox_Unit") bevelBoxUnitMesh = m;
                    else if (bevelBoxFlatMesh == null && m.name == "Mesh_Hab_BevelBox_Flat") bevelBoxFlatMesh = m;
                }

                MeshRenderer[] mrs = baseCtrl.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < mrs.Length; i++)
                {
                    Material mat = mrs[i].sharedMaterial;
                    if (mat == null) continue;
                    string n = mat.name;
                    if (frameSlateMat == null && n.StartsWith("Mat_Col_SlateTrim")) frameSlateMat = mat;
                    else if (ceramicWhiteMat == null && n.StartsWith("Mat_Col_CeramicWhite")) ceramicWhiteMat = mat;
                    else if (accentOrangeMat == null && n.StartsWith("Mat_Col_HabitatOrange")) accentOrangeMat = mat;
                    else if (cyanGlowMat == null && n.StartsWith("Mat_Col_GlowCyan")) cyanGlowMat = mat;
                    else if (goldGlowMat == null && n.StartsWith("Mat_Col_GlowGold")) goldGlowMat = mat;
                }
            }

            if (softParticleMat == null)
            {
                if (runtimeDiscTex == null)
                {
                    const int sz = 64;
                    runtimeDiscTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "Tex_RuntimeSoftDisc" };
                    float c = (sz - 1) * 0.5f;
                    var px = new Color32[sz * sz];
                    for (int y = 0; y < sz; y++)
                    {
                        for (int x = 0; x < sz; x++)
                        {
                            float dx = (x - c) / c;
                            float dy = (y - c) / c;
                            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                            a = a * a * (3f - 2f * a);
                            px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                        }
                    }
                    runtimeDiscTex.SetPixels32(px);
                    runtimeDiscTex.Apply();
                }

                Shader spShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                runtimeSoftParticleMat = new Material(spShader) { name = "Mat_Runtime_VfxParticleSoft" };
                runtimeSoftParticleMat.mainTexture = runtimeDiscTex;
                softParticleMat = runtimeSoftParticleMat;
            }

            if (plasmaBeamMat == null)
            {
                Shader spShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                runtimePlasmaBeamMat = new Material(spShader) { name = "Mat_Runtime_VfxPlasmaBeam" };
                plasmaBeamMat = runtimePlasmaBeamMat;
            }
        }

        private void InitializePoolsAndVfx()
        {
            if (fxContainerRoot != null && footDustPs != null && laserLine != null) return;

            // Not: CharacterManager karakter değiştirirken ColonyHeroSpawnPoint altındaki çocukları temizlediği için
            // VFX havuzu bir üst sahne kökünün (transform.parent) altında tutulur!
            fxContainerRoot = new GameObject("HeroActionVfxPool").transform;
            if (transform.parent != null)
            {
                fxContainerRoot.SetParent(transform.parent, false);
            }
            fxContainerRoot.position = Vector3.zero;
            Transform fxContainer = fxContainerRoot;

            footDustPs = CreateConfiguredParticleSystem(
                "FootstepMarsDustPS",
                fxContainer,
                ColonyPalette.DustTerracotta,
                maxParticles: 64,
                gravity: 0f);

            miningSparksPs = CreateConfiguredParticleSystem(
                "MiningCrystalSparksPS",
                fxContainer,
                ColonyPalette.CrystalCyan,
                maxParticles: 96,
                gravity: 0f);

            siloDepositBurstPs = CreateConfiguredParticleSystem(
                "SiloDepositBurstPS",
                fxContainer,
                ColonyPalette.CrystalCyan,
                maxParticles: 64,
                gravity: 0f);

            var beamGo = new GameObject("HeroPlasmaMiningBeam");
            beamGo.transform.SetParent(fxContainer, false);
            laserLine = beamGo.AddComponent<LineRenderer>();
            laserLine.positionCount = 2;
            laserLine.useWorldSpace = true;
            laserLine.numCapVertices = 4;
            laserLine.shadowCastingMode = ShadowCastingMode.Off;
            laserLine.receiveShadows = false;
            if (plasmaBeamMat != null) laserLine.sharedMaterial = plasmaBeamMat;
            laserLine.startColor = ColonyPalette.CrystalCyan;
            laserLine.endColor = ColonyPalette.SunlightWarm;
            laserLine.enabled = false;

            var hitLightGo = new GameObject("LaserImpactGlowLight");
            hitLightGo.transform.SetParent(fxContainer, false);
            laserImpactLight = hitLightGo.AddComponent<Light>();
            laserImpactLight.type = LightType.Point;
            laserImpactLight.color = ColonyPalette.CrystalCyan;
            laserImpactLight.range = 10f;
            laserImpactLight.intensity = 3.2f;
            laserImpactLight.shadows = LightShadows.None;
            laserImpactLight.enabled = false;

            crystalArcPool = new UnityEngine.Pool.ObjectPool<FlyingCrystalArc>(
                createFunc: () => CreatePooledCrystalArc(fxContainer),
                actionOnGet: item =>
                {
                    item.Elapsed = 0f;
                    item.Root.SetActive(true);
                    if (item.Trail != null) item.Trail.Clear();
                },
                actionOnRelease: item =>
                {
                    if (item.Trail != null) item.Trail.Clear();
                    if (item.Root != null) item.Root.SetActive(false);
                    item.DynamicEndTarget = null;
                },
                actionOnDestroy: item =>
                {
                    if (item.Root != null) Destroy(item.Root);
                },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 24);
        }

        private FlyingCrystalArc CreatePooledCrystalArc(Transform parent)
        {
            var go = new GameObject("PooledFlyingCrystal");
            go.transform.SetParent(parent, false);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = crystalMesh;

            var mr = go.AddComponent<MeshRenderer>();
            if (cyanGlowMat != null) mr.sharedMaterial = cyanGlowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.minVertexDistance = 0.08f;
            tr.startWidth = 0.34f;
            tr.endWidth = 0.0f;
            tr.shadowCastingMode = ShadowCastingMode.Off;
            tr.receiveShadows = false;
            if (plasmaBeamMat != null) tr.sharedMaterial = plasmaBeamMat;
            tr.startColor = ColonyPalette.CrystalCyan;
            tr.endColor = new Color(ColonyPalette.CrystalCyan.r, ColonyPalette.CrystalCyan.g, ColonyPalette.CrystalCyan.b, 0f);

            go.SetActive(false);
            return new FlyingCrystalArc
            {
                Root = go,
                Tf = go.transform,
                MeshRen = mr,
                Trail = tr
            };
        }

        private ParticleSystem CreateConfiguredParticleSystem(
            string name,
            Transform parent,
            Color basePaletteColor,
            int maxParticles,
            float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startColor = basePaletteColor;
            main.gravityModifier = gravity;
            main.maxParticles = maxParticles;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f),
                new Keyframe(0.22f, 1.0f),
                new Keyframe(1f, 0.0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.88f, 0f),
                    new GradientAlphaKey(0.55f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            if (softParticleMat != null)
            {
                psr.sharedMaterial = softParticleMat;
            }

            return ps;
        }

        private void EnsureRigAndAttachments()
        {
            if (locomotion == null) locomotion = GetComponent<ColonyHeroLocomotion>();
            CharacterRigController currentRig = locomotion != null
                ? locomotion.ActiveRig
                : GetComponentInChildren<CharacterRigController>(true);

            if (currentRig == boundRig) return;

            UnbindRig();
            boundRig = currentRig;
            if (boundRig == null) return;

            boundRig.OnFootstepGrounded += HandleFootstepGrounded;
            BuildHeroBackpackAndCutterOnRig(boundRig);
        }

        private void UnbindRig()
        {
            if (boundRig != null)
            {
                boundRig.OnFootstepGrounded -= HandleFootstepGrounded;
                boundRig = null;
            }
            heroAttachmentRenderers.Clear();
            backpackRoot = null;
            backpackOreSlots = null;
            cutterToolRoot = null;
            cutterMuzzle = null;
        }

        private void BuildHeroBackpackAndCutterOnRig(CharacterRigController rig)
        {
            heroAttachmentRenderers.Clear();

            // 1. 3D Sırt Cevher Çantası (Karakter -Z yönüne baktığı için sırtı +Z yönündedir!)
            Transform chest = rig.TorsoPivot != null ? rig.TorsoPivot : rig.transform;
            Transform oldPack = chest.Find("HeroOreBackpack3D");
            if (oldPack != null) Destroy(oldPack.gameObject);

            var packGo = new GameObject("HeroOreBackpack3D");
            packGo.transform.SetParent(chest, false);
            packGo.transform.localPosition = new Vector3(0f, 0.04f, 0.145f);
            packGo.transform.localRotation = Quaternion.identity;
            backpackBaseScale = Vector3.one;
            packGo.transform.localScale = backpackBaseScale;
            backpackRoot = packGo.transform;

            AddAttachmentMesh("PackFrame", bevelBoxUnitMesh, backpackRoot, Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.30f, 0.09f), frameSlateMat);
            AddAttachmentMesh("PackTrimWhite", bevelBoxFlatMesh, backpackRoot, new Vector3(0f, -0.11f, 0.03f), Vector3.zero, new Vector3(0.30f, 0.07f, 0.10f), ceramicWhiteMat);
            AddAttachmentMesh("PackStatusLed", bevelBoxFlatMesh, backpackRoot, new Vector3(0f, 0.12f, 0.048f), Vector3.zero, new Vector3(0.20f, 0.028f, 0.02f), cyanGlowMat);

            Vector3[] slotOffsets =
            {
                new Vector3(-0.065f, -0.05f, 0.075f),
                new Vector3( 0.065f, -0.05f, 0.075f),
                new Vector3( 0.000f,  0.02f, 0.095f),
                new Vector3(-0.075f,  0.06f, 0.085f),
                new Vector3( 0.075f,  0.06f, 0.085f),
                new Vector3(-0.040f,  0.14f, 0.095f),
                new Vector3( 0.045f,  0.14f, 0.095f),
                new Vector3( 0.000f,  0.21f, 0.105f),
            };

            backpackOreSlots = new Transform[slotOffsets.Length];
            for (int i = 0; i < slotOffsets.Length; i++)
            {
                Material cMat = (i % 2 == 0) ? cyanGlowMat : goldGlowMat;
                GameObject chunk = AddAttachmentMesh(
                    $"BackpackOre_{i}",
                    crystalMesh,
                    backpackRoot,
                    slotOffsets[i],
                    new Vector3(-28f + (i % 3) * 12f, i * 47f, (i % 2 == 0 ? -14f : 14f)),
                    new Vector3(0.26f, 0.30f, 0.26f),
                    cMat);
                chunk.SetActive(false);
                backpackOreSlots[i] = chunk.transform;
            }

            // 2. Sağ Elde 3D Plazma Kazma Modeli (Envanter barında seçildiğinde veya kazmaya gelince görünür!)
            Transform rHand = rig.RightHandPivot != null ? rig.RightHandPivot : chest;
            Transform oldTool = rHand.Find("PlasmaMiningCutter3D");
            if (oldTool != null) Destroy(oldTool.gameObject);
            Transform oldPickaxe = rHand.Find("MiningPickaxe3D");
            if (oldPickaxe != null) Destroy(oldPickaxe.gameObject);

            if (miningPickaxePrefab != null)
            {
                cutterToolRoot = Instantiate(miningPickaxePrefab, rHand);
                cutterToolRoot.name = "MiningPickaxe3D";
                cutterToolRoot.transform.localPosition = new Vector3(0.01f, -0.04f, -0.03f);
                cutterToolRoot.transform.localRotation = Quaternion.Euler(-95f, 0f, 0f);
                cutterToolRoot.transform.localScale = Vector3.one * 1.15f;
                cutterMuzzle = cutterToolRoot.transform.Find("PickaxeStrikePoint");
            }
            else
            {
                cutterToolRoot = new GameObject("MiningPickaxe3D");
                cutterToolRoot.transform.SetParent(rHand, false);
                cutterToolRoot.transform.localPosition = new Vector3(0.01f, -0.04f, -0.03f);
                cutterToolRoot.transform.localRotation = Quaternion.Euler(-95f, 0f, 0f);

                AddAttachmentMesh("CutterBody", bevelBoxUnitMesh, cutterToolRoot.transform, Vector3.zero, Vector3.zero, new Vector3(0.08f, 0.52f, 0.08f), frameSlateMat, trackForFpsHide: false);
                AddAttachmentMesh("CutterHead", bevelBoxFlatMesh, cutterToolRoot.transform, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.44f), accentOrangeMat, trackForFpsHide: false);

                var muzzleGo = new GameObject("PickaxeStrikePoint");
                muzzleGo.transform.SetParent(cutterToolRoot.transform, false);
                muzzleGo.transform.localPosition = new Vector3(0f, 0.24f, 0.22f);
                cutterMuzzle = muzzleGo.transform;
            }

            cutterToolRoot.SetActive(false);
        }

        private GameObject AddAttachmentMesh(
            string name,
            Mesh mesh,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat,
            bool trackForFpsHide = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            if (trackForFpsHide) heroAttachmentRenderers.Add(mr);
            return go;
        }

        private void UpdateHeroActionAndLookState(float dt)
        {
            if (boundRig == null) return;

            if (depositPoseHoldTimer > 0f)
            {
                depositPoseHoldTimer = Mathf.Max(0f, depositPoseHoldTimer - dt);
            }

            bool isMoving = locomotion != null && locomotion.IsMoving;
            bool inFirstPerson = cameraRig != null && cameraRig.IsFirstPerson;

            // İzometrik modda da otomatik kazım YOKTUR! Sadece oyuncu madene mouse ile tıkladığında kazma sallar!
            if (!inFirstPerson)
            {
                HandleIsometricClickMining(dt);
            }
            else
            {
                isoSwingTimer = -1f;
                isoStrikeTarget = null;
                isoPointerDownOutsideUi = false;
            }

            bool isIsoSwinging = !inFirstPerson && isoSwingTimer >= 0f && isoStrikeTarget != null;

            bool pickaxeEquipped = isIsoSwinging
                || (InventoryHotbarUI.Instance != null && InventoryHotbarUI.Instance.IsPickaxeSelected);

            // 3. şahıs eldeki kazma yalnızca izometrik modda gösterilir (FPS modunda kameraya bağlı ViewModel gösterilir)
            bool showWorldHandPickaxe = !inFirstPerson && pickaxeEquipped;
            if (cutterToolRoot != null && cutterToolRoot.activeSelf != showWorldHandPickaxe)
            {
                cutterToolRoot.SetActive(showWorldHandPickaxe);
            }

            // 1. İzometrik Manuel Tıklamalı Kazma Vuruşu
            if (isIsoSwinging)
            {
                IsActivelyMining = true;
                Vector3 crystalCenter = isoStrikeTarget.transform.TransformPoint(new Vector3(-0.18f, 0.92f, 0.16f));

                if (locomotion != null) locomotion.SetIdleFacingTarget(true, crystalCenter);
                boundRig.SetActionMode(CharacterActionMode.Mining);
                boundRig.SetLookAtTarget(true, crystalCenter);

                isoSwingTimer += dt;
                if (!isoStrikeDelivered && isoSwingTimer >= 0.16f)
                {
                    isoStrikeDelivered = true;
                    if (boundBase != null)
                    {
                        double added = boundBase.PerformManualPickaxeHit(isoStrikeTarget, 1.15f);
                        if (added > 0d)
                        {
                            EmitPickaxeSparksAt(crystalCenter, isoStrikeTarget);
                        }
                    }
                }
                if (isoSwingTimer >= 0.42f)
                {
                    isoSwingTimer = -1f;
                    isoStrikeTarget = null;
                }
                return;
            }

            IsActivelyMining = false;
            SetLaserActive(false);

            // 2. Üs İçinde Silolara Cevher Boşaltma veya Hologram Konsol Kullanımı
            if (boundBase != null && boundBase.IsHeroInsideBase && !isMoving)
            {
                if (depositPoseHoldTimer > 0.01f)
                {
                    Vector3 siloWorld = boundBase.transform.TransformPoint(new Vector3(-0.32f, 1.2f, 0.88f));
                    if (locomotion != null) locomotion.SetIdleFacingTarget(true, siloWorld);
                    boundRig.SetActionMode(CharacterActionMode.Depositing);
                    boundRig.SetLookAtTarget(true, siloWorld);
                    return;
                }

                Vector3 consoleScreenWorld = boundBase.transform.TransformPoint(new Vector3(1.05f, 1.05f, -0.45f));
                float distToConsole = Vector3.Distance(transform.position, boundBase.ConsoleWorldPosition);

                if (distToConsole <= 9.5f)
                {
                    if (locomotion != null) locomotion.SetIdleFacingTarget(true, consoleScreenWorld);
                    boundRig.SetActionMode(CharacterActionMode.ConsoleOperate);
                    boundRig.SetLookAtTarget(true, consoleScreenWorld);
                    return;
                }
            }

            if (locomotion != null) locomotion.SetIdleFacingTarget(false, Vector3.zero);
            boundRig.SetActionMode(CharacterActionMode.None);

            // 3. Yürürken veya dururken yakındaki ilgi noktasına (maden / kapı / konsol) doğal kafa bakışı
            if (TryFindNearestInterestPoint(out Vector3 interestWorld))
            {
                boundRig.SetLookAtTarget(true, interestWorld);
            }
            else
            {
                boundRig.SetLookAtTarget(false, Vector3.zero);
            }
        }

        private bool TryFindNearestInterestPoint(out Vector3 point)
        {
            point = Vector3.zero;
            if (boundBase == null) return false;

            if (boundBase.IsHeroInsideBase)
            {
                point = boundBase.transform.TransformPoint(new Vector3(-0.32f, 1.4f, 0.88f));
                return true;
            }

            if (boundBase.ActivePlayerMiningTarget != null)
            {
                Transform mt = boundBase.ActivePlayerMiningTarget.transform;
                point = mt.position + mt.up * 4.5f;
                return true;
            }

            if (boundBase.IsHeroNearOutsideDoor)
            {
                point = boundBase.OutsideDoorWorldPosition + new Vector3(0f, 3.5f, 3.0f);
                return true;
            }

            return false;
        }

        private void UpdateMiningLaserAndSparks(Vector3 hitWorld, MiningStation mine, float dt)
        {
            if (laserLine == null) return;

            Vector3 startWorld = cutterMuzzle != null
                ? cutterMuzzle.position
                : transform.position + transform.up * 2.4f - transform.forward * 0.9f;

            bool goldAccent = mine != null && (
                (mine.Resource != null && mine.Resource.name.Contains("Sulfur"))
                || mine.name.Contains("02")
                || mine.name.Contains("Sulfur"));
            Color accentCol = goldAccent ? ColonyPalette.CrystalGold : ColonyPalette.CrystalCyan;

            // Elinde gerçek kazma olduğu için lazer ışını kapalı tutulur; kazma darbesiyle kıvılcım ve ışık çıkar
            if (laserLine != null && laserLine.enabled) laserLine.enabled = false;

            float swingPhase = Mathf.Sin(Time.time * 6.2f);
            bool impactNow = swingPhase < -0.35f;

            if (laserImpactLight != null)
            {
                laserImpactLight.enabled = impactNow;
                if (impactNow)
                {
                    laserImpactLight.transform.position = hitWorld + (startWorld - hitWorld).normalized * 0.5f;
                    laserImpactLight.color = accentCol;
                    laserImpactLight.intensity = 3.6f;
                }
            }

            sparkEmitAccumulator += dt * (impactNow ? 42f : 8f);
            int count = Mathf.FloorToInt(sparkEmitAccumulator);
            if (count > 0 && miningSparksPs != null)
            {
                sparkEmitAccumulator -= count;
                Vector3 sparkUp = mine != null ? mine.transform.up : SphericalPlanetMath.GetSurfaceNormal(hitWorld);
                for (int i = 0; i < count; i++)
                {
                    var ep = new ParticleSystem.EmitParams
                    {
                        position = hitWorld + Random.insideUnitSphere * 0.25f,
                        velocity = (Random.onUnitSphere + sparkUp * 0.85f).normalized * Random.Range(3.2f, 8.5f),
                        startSize = Random.Range(0.28f, 0.56f),
                        startLifetime = Random.Range(0.22f, 0.45f),
                        startColor = (i % 2 == 0) ? accentCol : ColonyPalette.SparkOrange
                    };
                    miningSparksPs.Emit(ep, 1);
                }
            }
        }

        private void HandleIsometricClickMining(float dt)
        {
            if (Time.timeScale <= 0f) return;
            if (UIManager.Instance != null && UIManager.Instance.CurrentScreen != UIScreenType.GameplayHUD) return;
            if (BackpackInventoryModalUI.Instance != null && BackpackInventoryModalUI.Instance.IsOpen) return;

            Pointer ptr = Pointer.current;
            if (ptr == null) return;

            if (ptr.press.wasPressedThisFrame)
            {
                isoPointerDownOutsideUi = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
                isoPointerDownPos = ptr.position.ReadValue();
            }
            else if (ptr.press.wasReleasedThisFrame && isoPointerDownOutsideUi)
            {
                Vector2 upPos = ptr.position.ReadValue();
                isoPointerDownOutsideUi = false;
                if ((upPos - isoPointerDownPos).sqrMagnitude > 324f) return;

                Camera cam = cameraRig != null && cameraRig.TargetCamera != null ? cameraRig.TargetCamera : Camera.main;
                if (cam == null) return;

                Ray ray = cam.ScreenPointToRay(upPos);
                if (Physics.Raycast(ray, out RaycastHit hit, 1500f, ~0, QueryTriggerInteraction.Collide))
                {
                    Transform cur = hit.transform;
                    while (cur != null)
                    {
                        if (cur.name == "CentralGlassSilos" && boundBase != null && boundBase.IsHeroInsideBase)
                        {
                            if (boundBase.CarriedPlayerOre >= 0.5d) boundBase.DepositAllCarriedOreNow();
                            else if (boundBase.StoredBaseOre >= 0.5d) boundBase.SellAndProcessStoredSiloOre();
                            return;
                        }
                        if (cur.TryGetComponent<MiningStation>(out var clickedMine) && clickedMine.IsUnlocked)
                        {
                            float dist = Vector3.Distance(transform.position, clickedMine.transform.position);
                            if (dist <= 22f)
                            {
                                if (boundBase != null && boundBase.IsBackpackFull)
                                {
                                    boundBase.PerformManualPickaxeHit(clickedMine, 1f);
                                    return;
                                }
                                if (InventoryHotbarUI.Instance != null && !InventoryHotbarUI.Instance.IsPickaxeSelected)
                                {
                                    InventoryHotbarUI.Instance.SelectSlot(0);
                                }
                                isoStrikeTarget = clickedMine;
                                isoSwingTimer = 0f;
                                isoStrikeDelivered = false;
                            }
                            else if (boundBase != null)
                            {
                                boundBase.ShowToast("Kazmak için madene biraz daha yaklaş!", new Color(1.00f, 0.78f, 0.28f));
                            }
                            return;
                        }
                        cur = cur.parent;
                    }
                }
            }
        }

        private void EmitPickaxeSparksAt(Vector3 hitWorld, MiningStation mine)
        {
            if (miningSparksPs == null || mine == null) return;
            bool goldAccent = (mine.Resource != null && mine.Resource.name.Contains("Sulfur"))
                || mine.name.Contains("02")
                || mine.name.Contains("Sulfur");
            Color accentCol = goldAccent ? ColonyPalette.CrystalGold : ColonyPalette.CrystalCyan;
            Vector3 sparkUp = mine.transform.up;

            for (int i = 0; i < 14; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = hitWorld + Random.insideUnitSphere * 0.28f,
                    velocity = (Random.onUnitSphere + sparkUp * 0.9f).normalized * Random.Range(3.5f, 9.0f),
                    startSize = Random.Range(0.26f, 0.54f),
                    startLifetime = Random.Range(0.24f, 0.46f),
                    startColor = (i % 2 == 0) ? accentCol : ColonyPalette.SparkOrange
                };
                miningSparksPs.Emit(ep, 1);
            }
        }

        public bool TriggerFirstPersonSwingNow()
        {
            if (cameraRig == null || !cameraRig.IsFirstPerson) return false;
            if (fpSwingCooldown > 0f) return false;

            if (InventoryHotbarUI.Instance != null && !InventoryHotbarUI.Instance.IsPickaxeSelected)
            {
                InventoryHotbarUI.Instance.SelectSlot(0);
            }

            fpSwingTimer = 0f;
            fpSwingCooldown = 0.36f;
            fpStrikeDeliveredThisSwing = false;
            return true;
        }

        private void EnsureFirstPersonPickaxeViewModel()
        {
            if (fpPickaxeRoot != null) return;
            if (cameraRig == null) cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            Camera cam = cameraRig != null && cameraRig.TargetCamera != null ? cameraRig.TargetCamera : Camera.main;
            if (cam == null) return;

            Transform existing = cam.transform.Find("FirstPersonPickaxeViewModel");
            if (existing != null)
            {
                fpPickaxeRoot = existing.gameObject;
                fpPickaxeStrikePoint = existing.Find("PickaxeStrikePoint");
                return;
            }

            if (miningPickaxePrefab != null)
            {
                fpPickaxeRoot = Instantiate(miningPickaxePrefab, cam.transform);
                fpPickaxeRoot.name = "FirstPersonPickaxeViewModel";
                fpPickaxeStrikePoint = fpPickaxeRoot.transform.Find("PickaxeStrikePoint");
            }
            else
            {
                fpPickaxeRoot = new GameObject("FirstPersonPickaxeViewModel");
                fpPickaxeRoot.transform.SetParent(cam.transform, false);
                AddAttachmentMesh("FpHandle", bevelBoxUnitMesh, fpPickaxeRoot.transform, Vector3.zero, Vector3.zero, new Vector3(0.08f, 0.52f, 0.08f), frameSlateMat, trackForFpsHide: false);
                AddAttachmentMesh("FpHead", bevelBoxFlatMesh, fpPickaxeRoot.transform, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.44f), accentOrangeMat, trackForFpsHide: false);
            }

            // FPS elindeki kazma sahnedeki gölge/collider'ı bozmasın
            Renderer[] rens = fpPickaxeRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rens.Length; i++)
            {
                if (rens[i] != null) rens[i].shadowCastingMode = ShadowCastingMode.Off;
            }

            fpPickaxeRoot.SetActive(false);
        }

        private void UpdateFirstPersonPickaxeAndInput(float dt)
        {
            if (cameraRig == null) cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            bool hudActive = UIManager.Instance == null || UIManager.Instance.CurrentScreen == UIScreenType.GameplayHUD;
            bool inFirstPerson = hudActive && cameraRig != null && cameraRig.IsFirstPerson;

            if (inFirstPerson && !wasFirstPersonLastFrame)
            {
                // 1. Şahsa geçince elinde kazma hazır gelsin!
                if (InventoryHotbarUI.Instance != null && !InventoryHotbarUI.Instance.IsPickaxeSelected)
                {
                    InventoryHotbarUI.Instance.SelectSlot(0);
                }
            }
            wasFirstPersonLastFrame = inFirstPerson;

            if (fpSwingCooldown > 0f)
            {
                fpSwingCooldown = Mathf.Max(0f, fpSwingCooldown - dt);
            }

            if (!inFirstPerson)
            {
                if (fpPickaxeRoot != null && fpPickaxeRoot.activeSelf) fpPickaxeRoot.SetActive(false);
                fpSwingTimer = -1f;
                fpPointerDownOutsideUi = false;
                return;
            }

            EnsureFirstPersonPickaxeViewModel();

            // Sol tık / ekrana dokunma ile FPS kazma vuruşu ve kapı/silo etkileşimi (kamera sürüklemesi ile çakışmaz)
            if (BackpackInventoryModalUI.Instance != null && BackpackInventoryModalUI.Instance.IsOpen)
            {
                fpPointerDownOutsideUi = false;
                return;
            }

            Pointer ptr = Pointer.current;
            if (ptr != null && Time.timeScale > 0f)
            {
                var crosshair = FirstPersonCrosshairUI.Instance;
                if (ptr.press.wasPressedThisFrame)
                {
                    fpPointerDownOutsideUi = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
                    fpPointerDownPos = ptr.position.ReadValue();

                    if (fpPointerDownOutsideUi && crosshair != null)
                    {
                        if (crosshair.IsAimingGlassSilos && boundBase != null)
                        {
                            if (boundBase.CarriedPlayerOre >= 0.5d)
                            {
                                boundBase.DepositAllCarriedOreNow();
                                crosshair.TriggerHitConfirmPulse();
                            }
                            else if (boundBase.StoredBaseOre >= 0.5d)
                            {
                                boundBase.SellAndProcessStoredSiloOre();
                                crosshair.TriggerHitConfirmPulse();
                            }
                            fpPointerDownOutsideUi = false;
                        }
                        else if (crosshair.IsAimingBaseDoor && boundBase != null)
                        {
                            boundBase.EnterBaseThroughDoor();
                            fpPointerDownOutsideUi = false;
                        }
                        else if (crosshair.IsAimingExitDoor && boundBase != null)
                        {
                            boundBase.ExitBaseThroughDoor();
                            fpPointerDownOutsideUi = false;
                        }
                        else if (crosshair.AimedMine != null)
                        {
                            if (boundBase != null && boundBase.IsBackpackFull)
                            {
                                boundBase.PerformManualPickaxeHit(crosshair.AimedMine, 1f);
                                fpPointerDownOutsideUi = false;
                            }
                            else
                            {
                                TriggerFirstPersonSwingNow();
                            }
                        }
                    }
                }
                else if (ptr.press.isPressed && fpPointerDownOutsideUi)
                {
                    // Crosshair madendeyken basılı tutarak ardışık kazma vuruşu (sürükleme yoksa ve çanta dolu değilse)
                    Vector2 cur = ptr.position.ReadValue();
                    bool smallMove = (cur - fpPointerDownPos).sqrMagnitude <= 400f;
                    bool packHasRoom = boundBase == null || !boundBase.IsBackpackFull;
                    if (smallMove && packHasRoom && crosshair != null && crosshair.AimedMine != null && fpSwingCooldown <= 0f)
                    {
                        TriggerFirstPersonSwingNow();
                    }
                }
                else if (ptr.press.wasReleasedThisFrame && fpPointerDownOutsideUi)
                {
                    Vector2 upPos = ptr.position.ReadValue();
                    if ((upPos - fpPointerDownPos).sqrMagnitude <= 225f && fpSwingCooldown <= 0f)
                    {
                        TriggerFirstPersonSwingNow();
                    }
                    fpPointerDownOutsideUi = false;
                }
            }

            bool showFpPickaxe = (InventoryHotbarUI.Instance == null || InventoryHotbarUI.Instance.IsPickaxeSelected) || fpSwingTimer >= 0f;
            if (fpPickaxeRoot == null) return;
            if (fpPickaxeRoot.activeSelf != showFpPickaxe) fpPickaxeRoot.SetActive(showFpPickaxe);
            if (!showFpPickaxe) return;

            // Doğal FPS tutuşu + yürüyüş salınımı + 3 aşamalı güçlü kazma sallama animasyonu
            fpIdlePhase += dt * ((locomotion != null && locomotion.IsMoving) ? 7.5f : 2.1f);
            float moveAmp = (locomotion != null && locomotion.IsMoving) ? 0.022f : 0.006f;

            Vector3 restPos = new Vector3(0.42f + Mathf.Cos(fpIdlePhase * 0.5f) * moveAmp, -0.44f + Mathf.Sin(fpIdlePhase) * moveAmp, 0.74f);
            Vector3 restEuler = new Vector3(10f, -76f, -8f);

            if (fpSwingTimer >= 0f)
            {
                const float swingDuration = 0.34f;
                fpSwingTimer += dt;
                float u = Mathf.Clamp01(fpSwingTimer / swingDuration);

                Vector3 swingOffset;
                Vector3 swingEuler;

                if (u < 0.28f)
                {
                    // 1) Yukarı-geri gerilme (wind-up)
                    float t = Mathf.SmoothStep(0f, 1f, u / 0.28f);
                    swingOffset = Vector3.Lerp(Vector3.zero, new Vector3(0.05f, 0.16f, -0.06f), t);
                    swingEuler = Vector3.Lerp(Vector3.zero, new Vector3(-10f, 12f, -34f), t);
                }
                else if (u < 0.55f)
                {
                    // 2) Güçlü öne-aşağı vuruş (strike!)
                    float t = Mathf.SmoothStep(0f, 1f, (u - 0.28f) / 0.27f);
                    swingOffset = Vector3.Lerp(new Vector3(0.05f, 0.16f, -0.06f), new Vector3(-0.16f, -0.10f, 0.20f), t);
                    swingEuler = Vector3.Lerp(new Vector3(-10f, 12f, -34f), new Vector3(14f, -18f, 64f), t);

                    if (!fpStrikeDeliveredThisSwing && u >= 0.42f)
                    {
                        fpStrikeDeliveredThisSwing = true;
                        DeliverFirstPersonPickaxeImpact();
                    }
                }
                else
                {
                    // 3) Yumuşak geri toparlanma (recovery)
                    float t = Mathf.SmoothStep(0f, 1f, (u - 0.55f) / 0.45f);
                    swingOffset = Vector3.Lerp(new Vector3(-0.16f, -0.10f, 0.20f), Vector3.zero, t);
                    swingEuler = Vector3.Lerp(new Vector3(14f, -18f, 64f), Vector3.zero, t);
                }

                fpPickaxeRoot.transform.localPosition = restPos + swingOffset;
                fpPickaxeRoot.transform.localRotation = Quaternion.Euler(restEuler + swingEuler);
                fpPickaxeRoot.transform.localScale = Vector3.one * 0.62f;

                if (u >= 1f)
                {
                    fpSwingTimer = -1f;
                }
            }
            else
            {
                fpPickaxeRoot.transform.localPosition = restPos;
                fpPickaxeRoot.transform.localRotation = Quaternion.Euler(restEuler);
                fpPickaxeRoot.transform.localScale = Vector3.one * 0.62f;
            }
        }

        private void DeliverFirstPersonPickaxeImpact()
        {
            if (FirstPersonCrosshairUI.Instance == null) return;
            MiningStation aimedMine = FirstPersonCrosshairUI.Instance.AimedMine;
            if (aimedMine == null) return;

            Vector3 hitWorld = FirstPersonCrosshairUI.Instance.AimedHitPoint;
            if (boundBase == null) TryBindBaseEvents();
            double added = 0d;
            if (boundBase != null)
            {
                added = boundBase.PerformManualPickaxeHit(aimedMine, 1.25f);
            }

            if (added > 0d)
            {
                FirstPersonCrosshairUI.Instance.TriggerHitConfirmPulse();
                EmitPickaxeSparksAt(hitWorld, aimedMine);
            }
        }

        private void SetLaserActive(bool active)
        {
            if (laserLine != null && laserLine.enabled != active) laserLine.enabled = active;
            if (laserImpactLight != null && laserImpactLight.enabled != active) laserImpactLight.enabled = active;
        }

        private void HandleFootstepGrounded(bool isRightFoot, Vector3 footWorldPos)
        {
            if (footDustPs == null) return;
            if (boundBase != null && boundBase.IsHeroInsideBase) return; // Üs içindeki temiz metal zeminde kızıl toz çıkmaz!

            Vector3 localUp = SphericalPlanetMath.GetSurfaceNormal(footWorldPos);
            Quaternion surfaceBasis = SphericalPlanetMath.CreateSurfaceRotation(localUp, 0f);
            Vector3 tRight = surfaceBasis * Vector3.right;
            Vector3 tFwd = surfaceBasis * Vector3.forward;
            Vector3 spawnBase = SphericalPlanetMath.ProjectToSurface(footWorldPos, 0.06f);

            for (int i = 0; i < 5; i++)
            {
                Vector2 randCircle = Random.insideUnitCircle * 0.35f;
                Vector3 tangentOffset = tRight * randCircle.x + tFwd * randCircle.y;
                Color dustCol = Color.Lerp(ColonyPalette.DustTerracotta, ColonyPalette.TerrainSecondary, Random.value * 0.55f);
                dustCol.a = 0.68f;
                var ep = new ParticleSystem.EmitParams
                {
                    position = spawnBase + tangentOffset + localUp * Random.Range(0.04f, 0.18f),
                    velocity = tangentOffset * 3.4f + localUp * Random.Range(0.8f, 2.1f),
                    startSize = Random.Range(0.55f, 1.05f),
                    startLifetime = Random.Range(0.32f, 0.52f),
                    startColor = dustCol
                };
                footDustPs.Emit(ep, 1);
            }
        }

        private void TryBindBaseEvents()
        {
            ColonyBaseController current = ColonyBaseController.Instance;
            if (current == boundBase) return;

            UnbindBaseEvents();
            boundBase = current;
            if (boundBase != null)
            {
                boundBase.OnPlayerHarvestedOre += HandlePlayerHarvestedOre;
                boundBase.OnPlayerDepositedOre += HandlePlayerDepositedOre;
            }
        }

        private void UnbindBaseEvents()
        {
            if (boundBase != null)
            {
                boundBase.OnPlayerHarvestedOre -= HandlePlayerHarvestedOre;
                boundBase.OnPlayerDepositedOre -= HandlePlayerDepositedOre;
                boundBase = null;
            }
        }

        private void HandlePlayerHarvestedOre(MiningStation mine, double amount)
        {
            if (boundRig != null) boundRig.TriggerActionPulse();
            if (mine == null || crystalArcPool == null) return;

            bool goldMine = (mine.Resource != null && mine.Resource.name.Contains("Sulfur"))
                || mine.name.Contains("02")
                || mine.name.Contains("Sulfur");
            Material mat = goldMine && goldGlowMat != null ? goldGlowMat : cyanGlowMat;
            Color trailCol = goldMine ? ColonyPalette.CrystalGold : ColonyPalette.CrystalCyan;

            Vector3 startPos = mine.transform.TransformPoint(new Vector3(
                Random.Range(-0.28f, 0.12f),
                Random.Range(0.72f, 1.16f),
                Random.Range(-0.12f, 0.24f)));

            SpawnFlyingCrystalArc(
                startPos,
                backpackRoot != null ? backpackRoot : transform,
                transform.position + transform.up * 2.4f,
                arcHeight: 4.4f,
                duration: 0.40f,
                mat: mat,
                trailColor: trailCol,
                popBackpack: true,
                burstSilo: false);
        }

        private void HandlePlayerDepositedOre(Transform siloTarget, double amount)
        {
            depositPoseHoldTimer = 0.45f;
            if (boundRig != null) boundRig.TriggerActionPulse();
            backpackPopTimer = 1f;

            if (crystalArcPool == null) return;

            Vector3 startPos = backpackRoot != null
                ? backpackRoot.position + Vector3.up * 0.35f
                : transform.position + Vector3.up * 2.5f;

            Vector3 fallbackEnd = siloTarget != null
                ? siloTarget.position + Vector3.up * 5.2f
                : (boundBase != null ? boundBase.transform.TransformPoint(new Vector3(-0.32f, 1.5f, 0.88f)) : startPos + Vector3.forward * 5f);

            int visualCount = amount >= 18d ? 3 : 1;
            for (int i = 0; i < visualCount; i++)
            {
                bool useGold = (i % 2 == 1) && goldGlowMat != null;
                SpawnFlyingCrystalArc(
                    startPos + Random.insideUnitSphere * 0.25f,
                    null,
                    fallbackEnd + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 1.2f), Random.Range(-0.8f, 0.8f)),
                    arcHeight: 6.2f + i * 0.8f,
                    duration: 0.46f + i * 0.06f,
                    mat: useGold ? goldGlowMat : cyanGlowMat,
                    trailColor: useGold ? ColonyPalette.CrystalGold : ColonyPalette.CrystalCyan,
                    popBackpack: false,
                    burstSilo: true);
            }
        }

        private void SpawnFlyingCrystalArc(
            Vector3 startWorld,
            Transform dynamicEnd,
            Vector3 fallbackEndWorld,
            float arcHeight,
            float duration,
            Material mat,
            Color trailColor,
            bool popBackpack,
            bool burstSilo)
        {
            FlyingCrystalArc arc = crystalArcPool.Get();
            arc.StartWorld = startWorld;
            arc.DynamicEndTarget = dynamicEnd;
            arc.FallbackEndWorld = fallbackEndWorld;
            arc.ArcHeight = arcHeight;
            arc.Duration = Mathf.Max(0.15f, duration);
            arc.Elapsed = 0f;
            arc.TriggerBackpackPopOnArrive = popBackpack;
            arc.TriggerSiloBurstOnArrive = burstSilo;

            arc.Tf.position = startWorld;
            arc.Tf.localScale = Vector3.one * 1.35f;
            if (arc.MeshRen != null && mat != null) arc.MeshRen.sharedMaterial = mat;
            if (arc.Trail != null)
            {
                arc.Trail.startColor = trailColor;
                arc.Trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
                arc.Trail.Clear();
            }

            activeArcs.Add(arc);
        }

        private void UpdateFlyingCrystalArcs(float dt)
        {
            for (int i = activeArcs.Count - 1; i >= 0; i--)
            {
                FlyingCrystalArc arc = activeArcs[i];
                arc.Elapsed += dt;
                float t = Mathf.Clamp01(arc.Elapsed / arc.Duration);

                Vector3 endWorld = arc.DynamicEndTarget != null ? arc.DynamicEndTarget.position : arc.FallbackEndWorld;
                Vector3 pos = Vector3.Lerp(arc.StartWorld, endWorld, t);
                Vector3 localUp = SphericalPlanetMath.GetSurfaceNormal(pos);
                pos += localUp * (4f * t * (1f - t) * arc.ArcHeight);

                arc.Tf.position = pos;
                arc.Tf.Rotate(new Vector3(240f, 420f, 180f) * dt, Space.Self);

                float scaleBell = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI * 0.5f);
                arc.Tf.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.38f, scaleBell);

                if (t >= 1f)
                {
                    if (arc.TriggerBackpackPopOnArrive)
                    {
                        backpackPopTimer = 1f;
                    }
                    if (arc.TriggerSiloBurstOnArrive && siloDepositBurstPs != null)
                    {
                        EmitSiloBurst(endWorld);
                    }
                    crystalArcPool.Release(arc);
                    activeArcs.RemoveAt(i);
                }
            }
        }

        private void EmitSiloBurst(Vector3 worldPos)
        {
            for (int i = 0; i < 10; i++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = worldPos + Random.insideUnitSphere * 0.35f,
                    velocity = (Random.onUnitSphere + Vector3.up * 0.6f).normalized * Random.Range(2.4f, 6.2f),
                    startSize = Random.Range(0.35f, 0.72f),
                    startLifetime = Random.Range(0.28f, 0.48f),
                    startColor = (i % 2 == 0) ? ColonyPalette.CrystalCyan : ColonyPalette.CrystalGold
                };
                siloDepositBurstPs.Emit(ep, 1);
            }
        }

        private void UpdateBackpackVisualFill(float dt)
        {
            if (backpackRoot == null || backpackOreSlots == null) return;

            double carried = boundBase != null ? boundBase.CarriedPlayerOre : 0d;
            double maxCarry = boundBase != null ? System.Math.Max(1d, boundBase.MaxPlayerCarryOre) : 40d;
            float ratio = Mathf.Clamp01((float)(carried / maxCarry));

            int targetVisible = carried < 0.5d
                ? 0
                : Mathf.Clamp(Mathf.CeilToInt(ratio * backpackOreSlots.Length), 1, backpackOreSlots.Length);

            VisibleBackpackCrystalCount = targetVisible;

            for (int i = 0; i < backpackOreSlots.Length; i++)
            {
                if (backpackOreSlots[i] == null) continue;
                bool shouldShow = i < targetVisible;
                if (backpackOreSlots[i].gameObject.activeSelf != shouldShow)
                {
                    backpackOreSlots[i].gameObject.SetActive(shouldShow);
                    if (shouldShow) backpackPopTimer = 1f;
                }
            }

            if (backpackPopTimer > 0f)
            {
                backpackPopTimer = Mathf.Max(0f, backpackPopTimer - dt * 5.5f);
                float u = 1f - backpackPopTimer;
                // OutBack-benzeri canlı büyüme-küçülme (1 -> 1.24 -> 1)
                float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.24f;
                backpackRoot.localScale = backpackBaseScale * pop;
            }
            else
            {
                backpackRoot.localScale = backpackBaseScale;
            }
        }

        private void SyncFirstPersonVisibility()
        {
            if (cameraRig == null) cameraRig = FindAnyObjectByType<IsometricCameraRig>();
            if (cameraRig == null || heroAttachmentRenderers.Count == 0) return;

            ShadowCastingMode mode = cameraRig.IsFirstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < heroAttachmentRenderers.Count; i++)
            {
                Renderer r = heroAttachmentRenderers[i];
                if (r != null && r.shadowCastingMode != mode)
                {
                    r.shadowCastingMode = mode;
                }
            }
        }
    }
}
