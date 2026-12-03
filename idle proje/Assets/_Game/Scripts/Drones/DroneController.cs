using AstroCore.Buildings;
using AstroCore.Core;
using AstroCore.Data;
using AstroCore.Economy;
using AstroCore.Planets;
using UnityEngine;

namespace AstroCore.Drones
{
    /// <summary>
    /// Otonom maden taşıma drone'u durum makinesi (Issue #7).
    /// İskelet animasyonu olmadan havada süzülme, uçuş yönüne eğilme ve pervane dönüşüyle canlı hareket sağlar.
    /// </summary>
    public sealed class DroneController : MonoBehaviour
    {
        public enum DroneState
        {
            IdleAtHub = 0,
            FlyToMine = 1,
            Harvesting = 2,
            FlyToRefinery = 3,
            Unloading = 4
        }

        [Header("Yapılandırma ve Görsel")]
        [SerializeField] private DroneConfigSO config;
        [SerializeField] private DroneHub ownerHub;
        [SerializeField] private RefineryStation targetRefinery;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform[] rotors;
        [SerializeField] private GameObject cargoCrystalVisual;
        [SerializeField] private GameObject miningLaserVisual;

        [Header("Süzülme ve Eğilme Hissiyatı")]
        [SerializeField] private float hoverBobAmplitude = 0.14f;
        [SerializeField] private float hoverBobFrequency = 3.2f;
        [SerializeField] private float tiltAngleDegrees = 14f;
        [SerializeField] private float rotorSpinSpeed = 1080f;

        private MiningStation targetMine;

        private DroneState currentState = DroneState.IdleAtHub;
        private BigNumber carriedAmount = BigNumber.Zero;
        private ResourceDefinitionSO carriedResource;
        private int upgradeLevel = 1;
        private float stateTimer;
        private float bobPhaseOffset;

        public DroneState CurrentState => currentState;
        public BigNumber CarriedAmount => carriedAmount;

        public void BindHubAndRefinery(DroneHub hub, RefineryStation refinery, DroneConfigSO droneConfig = null)
        {
            ownerHub = hub;
            targetRefinery = refinery;
            if (droneConfig != null) config = droneConfig;
            if (bobPhaseOffset == 0f)
            {
                bobPhaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            }
        }

        public void Initialize(
            DroneHub hub,
            DroneConfigSO droneConfig,
            RefineryStation refinery,
            Transform bodyVisual,
            Transform[] rotorTransforms,
            GameObject cargoVisual,
            GameObject laserVisual,
            int level = 1)
        {
            ownerHub = hub;
            config = droneConfig;
            targetRefinery = refinery;
            visualRoot = bodyVisual;
            rotors = rotorTransforms;
            cargoCrystalVisual = cargoVisual;
            miningLaserVisual = laserVisual;
            upgradeLevel = Mathf.Max(1, level);
            bobPhaseOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            SetCargoVisual(false);
            SetLaserVisual(false);
            currentState = DroneState.IdleAtHub;
        }

        private void Update()
        {
            SpinRotors();
            ApplyHoverBobbing();

            switch (currentState)
            {
                case DroneState.IdleAtHub:
                    HandleIdle();
                    break;
                case DroneState.FlyToMine:
                    HandleFlyToMine();
                    break;
                case DroneState.Harvesting:
                    HandleHarvesting();
                    break;
                case DroneState.FlyToRefinery:
                    HandleFlyToRefinery();
                    break;
                case DroneState.Unloading:
                    HandleUnloading();
                    break;
            }
        }

        private void HandleIdle()
        {
            if (ownerHub == null || targetRefinery == null) return;

            MiningStation bestMine = ownerHub.SelectBestMine();
            if (bestMine != null)
            {
                targetMine = bestMine;
                currentState = DroneState.FlyToMine;
            }
            else
            {
                MoveAndTiltTowards(ownerHub.HubHoverPosition, 0.5f);
            }
        }

        private void HandleFlyToMine()
        {
            if (targetMine == null || !targetMine.IsUnlocked)
            {
                currentState = DroneState.IdleAtHub;
                return;
            }

            if (MoveAndTiltTowards(targetMine.HoverPosition, 1f))
            {
                stateTimer = config != null ? config.harvestDuration : 1f;
                SetLaserVisual(true);
                currentState = DroneState.Harvesting;
            }
        }

        private void HandleHarvesting()
        {
            ResetVisualTilt();
            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f) return;

            SetLaserVisual(false);

            BigNumber baseCapacity = config != null ? config.GetCarryCapacity(upgradeLevel) : new BigNumber(10);
            float cargoMult = UpgradeManager.Instance != null ? UpgradeManager.Instance.CargoCapacityMultiplier : 1f;
            BigNumber capacity = (baseCapacity * cargoMult).Floor();
            BigNumber extracted = targetMine != null ? targetMine.ExtractOre(capacity) : BigNumber.Zero;

            if (extracted > BigNumber.Zero)
            {
                carriedAmount = extracted;
                carriedResource = targetMine.Resource;
                SetCargoVisual(true);
                currentState = DroneState.FlyToRefinery;
            }
            else
            {
                currentState = DroneState.IdleAtHub;
            }
        }

        private void HandleFlyToRefinery()
        {
            if (targetRefinery == null)
            {
                currentState = DroneState.IdleAtHub;
                return;
            }

            if (MoveAndTiltTowards(targetRefinery.DropPosition, 1f))
            {
                stateTimer = config != null ? config.unloadDuration : 0.6f;
                currentState = DroneState.Unloading;
            }
        }

        private void HandleUnloading()
        {
            ResetVisualTilt();
            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f) return;

            if (targetRefinery != null && carriedAmount > BigNumber.Zero && carriedResource != null)
            {
                targetRefinery.DepositRawOre(carriedResource, carriedAmount);
            }

            carriedAmount = BigNumber.Zero;
            carriedResource = null;
            SetCargoVisual(false);
            currentState = DroneState.IdleAtHub;
        }

        private bool MoveAndTiltTowards(Vector3 destination, float speedMultiplier)
        {
            float thrusterBoost = UpgradeManager.Instance != null ? UpgradeManager.Instance.FlightThrustersMultiplier : 1f;
            float speed = (config != null ? config.baseMoveSpeed : 32.5f) * speedMultiplier * thrusterBoost;
            Vector3 prevPos = transform.position;
            Vector3 toTarget = destination - prevPos;
            float distance = toTarget.magnitude;

            if (distance <= 0.45f)
            {
                transform.position = destination;
                ResetVisualTilt();
                return true;
            }

            // Küre içinden geçmemesi için gezegen merkezi etrafında yörüngesel kavisli (great-circle) uçuş
            Vector3 vCur = prevPos - SphericalPlanetMath.PlanetCenter;
            Vector3 vDst = destination - SphericalPlanetMath.PlanetCenter;
            float rCur = Mathf.Max(1f, vCur.magnitude);
            float rDst = Mathf.Max(1f, vDst.magnitude);
            float angleRad = Vector3.Angle(vCur, vDst) * Mathf.Deg2Rad;

            Vector3 nextPos;
            if (angleRad > 0.08f)
            {
                float minCruiseRadius = SphericalPlanetMath.PlanetRadius + 14f;
                float targetRadius = angleRad > 0.22f ? Mathf.Max(rDst, minCruiseRadius) : rDst;
                float angularStep = (speed / Mathf.Max(rCur, minCruiseRadius)) * Time.deltaTime;
                Vector3 uNext = Vector3.RotateTowards(vCur / rCur, vDst / rDst, angularStep, 0f).normalized;
                float rNext = Mathf.MoveTowards(rCur, targetRadius, speed * 0.65f * Time.deltaTime);
                nextPos = SphericalPlanetMath.PlanetCenter + uNext * rNext;
            }
            else
            {
                nextPos = Vector3.MoveTowards(prevPos, destination, speed * Time.deltaTime);
            }

            Vector3 localUp = SphericalPlanetMath.GetSurfaceNormal(nextPos);
            float minGroundClearance = SphericalPlanetMath.GetTerrainRadiusAtNormal(localUp) + 3.0f;
            Vector3 fromCenter = nextPos - SphericalPlanetMath.PlanetCenter;
            if (fromCenter.magnitude < minGroundClearance)
            {
                nextPos = SphericalPlanetMath.PlanetCenter + localUp * minGroundClearance;
            }

            transform.position = nextPos;

            Vector3 tangentMove = Vector3.ProjectOnPlane(nextPos - prevPos, localUp);
            if (tangentMove.sqrMagnitude > 1e-5f)
            {
                Quaternion targetYaw = Quaternion.LookRotation(tangentMove.normalized, localUp);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetYaw, 10f * Time.deltaTime);
            }

            if (visualRoot != null)
            {
                Quaternion targetTilt = Quaternion.Euler(tiltAngleDegrees, 0f, 0f);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetTilt, 8f * Time.deltaTime);
            }

            return false;
        }

        private void ResetVisualTilt()
        {
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, 8f * Time.deltaTime);
            }
        }

        private void ApplyHoverBobbing()
        {
            if (visualRoot == null) return;
            float yOffset = Mathf.Sin((Time.time * hoverBobFrequency) + bobPhaseOffset) * hoverBobAmplitude;
            float landingOffset = currentState == DroneState.Unloading ? -0.36f : 0f;
            Vector3 targetLocal = new Vector3(0f, yOffset * (currentState == DroneState.Unloading ? 0.25f : 1f) + landingOffset, 0f);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetLocal, Time.deltaTime * 8f);
        }

        private void SpinRotors()
        {
            if (rotors == null) return;
            float step = rotorSpinSpeed * Time.deltaTime;
            for (int i = 0; i < rotors.Length; i++)
            {
                if (rotors[i] != null)
                {
                    rotors[i].Rotate(Vector3.up, step, Space.Self);
                }
            }
        }

        private void SetCargoVisual(bool active)
        {
            if (cargoCrystalVisual != null) cargoCrystalVisual.SetActive(active);
        }

        private void SetLaserVisual(bool active)
        {
            if (miningLaserVisual != null) miningLaserVisual.SetActive(active);
        }
    }
}
