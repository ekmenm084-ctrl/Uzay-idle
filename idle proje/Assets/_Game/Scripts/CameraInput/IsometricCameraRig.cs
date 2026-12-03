using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AstroCore.CameraInput
{
    /// <summary>
    /// 3D İzometrik (Orthographic) ve 1. Şahıs (Perspective FPS) çift modlu koloni kamera sistemi.
    /// </summary>
    [ExecuteAlways]
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [Header("İzometrik Açı ve Kadraj")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Vector3 isometricEulerAngles = new Vector3(38f, 45f, 0f);
        [SerializeField] private float cameraDistance = 240f;
        [SerializeField, Range(8f, 160f)] private float defaultOrthoSize = 48f;
        [SerializeField] private Vector2 orthoSizeLimits = new Vector2(10f, 160f);

        [Header("Harita Sınırları (20x Geniş Harita) ve Yumuşatma")]
        [SerializeField] private Vector2 panBoundsX = new Vector2(-360f, 360f);
        [SerializeField] private Vector2 panBoundsZ = new Vector2(-360f, 360f);
        [SerializeField, Range(0.05f, 0.5f)] private float panSmoothTime = 0.14f;
        [SerializeField, Range(0.05f, 0.5f)] private float zoomSmoothTime = 0.12f;

        [Header("1. Şahıs (FPS) Bakış Ayarları (2x Karakter Boyutu)")]
        [SerializeField] private float firstPersonFov = 68f;
        [SerializeField] private float firstPersonEyeHeight = 2.96f;
        [SerializeField] private float freeLookSensitivity = 0.18f;

        private Vector3 desiredPivotPosition;
        private Vector3 pivotVelocity;
        private float desiredOrthoSize;
        private float zoomVelocity;

        private Transform firstPersonHeroRoot;
        private bool isFirstPerson;
        private bool hasEnteredFirstPersonOnce;
        private float fpYaw;
        private float fpPitch = 4f;
        private float fpBobPhase;
        private float fpBobBlend;
        private bool isFreeLookDragging;
        private Vector2 lastFreeLookPos;

        public Camera TargetCamera => targetCamera;
        public float CurrentOrthoSize => targetCamera != null ? targetCamera.orthographicSize : defaultOrthoSize;
        public bool IsFirstPerson => isFirstPerson;
        public float FirstPersonYaw => fpYaw;
        public Vector3 FirstPersonPlanarForward => Quaternion.Euler(0f, fpYaw, 0f) * Vector3.forward;

        public event Action<bool> OnViewModeChanged;

        private void Awake()
        {
            EnsureCameraReference();
            desiredPivotPosition = ClampPivot(transform.position);
            desiredOrthoSize = Mathf.Clamp(defaultOrthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
            ApplyImmediate();
        }

        private void OnValidate()
        {
            EnsureCameraReference();
            desiredPivotPosition = ClampPivot(transform.position);
            desiredOrthoSize = Mathf.Clamp(defaultOrthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
            if (!Application.isPlaying)
            {
                ApplyImmediate();
            }
        }

        private void OnDisable()
        {
            if (Application.isPlaying && isFirstPerson)
            {
                ApplyHeroShadowOnlyMode(false);
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            if (!Application.isPlaying)
            {
                ApplyImmediate();
                return;
            }

            if (isFirstPerson)
            {
                EnsureFirstPersonHeroRoot();
                ApplyHeroShadowOnlyMode(true);
                HandleFirstPersonFreeLook();
                PositionFirstPersonCamera();
                return;
            }

            HandleIsometricScrollZoom();

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPivotPosition,
                ref pivotVelocity,
                panSmoothTime);

            targetCamera.orthographicSize = Mathf.SmoothDamp(
                targetCamera.orthographicSize,
                desiredOrthoSize,
                ref zoomVelocity,
                zoomSmoothTime);

            PositionCameraTransform();
        }

        public void SetFirstPersonHeroRoot(Transform heroRoot)
        {
            firstPersonHeroRoot = heroRoot;
        }

        public void ToggleViewMode()
        {
            SetFirstPerson(!isFirstPerson);
        }

        public void SetFirstPerson(bool enable)
        {
            EnsureCameraReference();
            EnsureFirstPersonHeroRoot();
            if (targetCamera == null) return;

            isFirstPerson = enable;
            isFreeLookDragging = false;

            if (isFirstPerson)
            {
                Vector3 fwd = Vector3.forward;
                if (firstPersonHeroRoot != null)
                {
                    // Karakter mesh'inin ön yüzü -Z olduğu için dünya üzerindeki bakış yönü -forward'dır
                    fwd = Vector3.ProjectOnPlane(-firstPersonHeroRoot.forward, Vector3.up);
                    if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                    fwd.Normalize();

                    if (!hasEnteredFirstPersonOnce)
                    {
                        Vector3 toCenter = new Vector3(-firstPersonHeroRoot.position.x, 0f, -firstPersonHeroRoot.position.z);
                        if (toCenter.sqrMagnitude > 0.25f && Vector3.Dot(fwd, toCenter.normalized) < 0.1f)
                        {
                            fwd = toCenter.normalized;
                            firstPersonHeroRoot.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
                        }
                        hasEnteredFirstPersonOnce = true;
                    }
                }

                fpYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                fpPitch = 4f;
                fpBobBlend = 0f;

                targetCamera.orthographic = false;
                targetCamera.fieldOfView = firstPersonFov;
                targetCamera.nearClipPlane = 0.08f;
                targetCamera.farClipPlane = 2000f;

                ApplyHeroShadowOnlyMode(true);
                PositionFirstPersonCamera();
            }
            else
            {
                ApplyHeroShadowOnlyMode(false);

                targetCamera.orthographic = true;
                targetCamera.orthographicSize = desiredOrthoSize;
                targetCamera.nearClipPlane = 0.3f;
                targetCamera.farClipPlane = 2000f;

                if (firstPersonHeroRoot != null)
                {
                    FocusOn(firstPersonHeroRoot.position);
                    transform.position = desiredPivotPosition;
                    pivotVelocity = Vector3.zero;
                }

                PositionCameraTransform();
            }

            OnViewModeChanged?.Invoke(isFirstPerson);
        }

        public void AddFirstPersonYaw(float deltaDegrees)
        {
            fpYaw = Mathf.Repeat(fpYaw + deltaDegrees + 180f, 360f) - 180f;
        }

        public void NotifyFirstPersonMotion(float speedFactor)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool moving = speedFactor > 0.05f;
            float targetBlend = moving ? Mathf.Clamp01(speedFactor) : 0f;
            fpBobBlend = Mathf.MoveTowards(fpBobBlend, targetBlend, dt * 6f);
            if (moving)
            {
                fpBobPhase += dt * Mathf.Lerp(7.5f, 12.5f, Mathf.Clamp01(speedFactor));
            }
        }

        public void PanByWorldDelta(Vector3 worldDelta)
        {
            desiredPivotPosition = ClampPivot(desiredPivotPosition + new Vector3(worldDelta.x, 0f, worldDelta.z));
        }

        public void FocusOn(Vector3 worldPoint)
        {
            desiredPivotPosition = ClampPivot(new Vector3(worldPoint.x, 0f, worldPoint.z));
        }

        public void SetDesiredZoom(float orthoSize)
        {
            desiredOrthoSize = Mathf.Clamp(orthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
        }

        public void ConfigureWorldScale(
            float camDist,
            float defOrtho,
            Vector2 orthoLimits,
            Vector2 boundsX,
            Vector2 boundsZ,
            float fpEyeHeight = 2.96f)
        {
            cameraDistance = camDist;
            defaultOrthoSize = defOrtho;
            orthoSizeLimits = orthoLimits;
            panBoundsX = boundsX;
            panBoundsZ = boundsZ;
            firstPersonEyeHeight = fpEyeHeight;
            desiredOrthoSize = Mathf.Clamp(defaultOrthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
            desiredPivotPosition = ClampPivot(desiredPivotPosition);
            ApplyImmediate();
        }

        public void ApplyImmediate()
        {
            EnsureCameraReference();
            transform.position = ClampPivot(desiredPivotPosition);
            if (targetCamera != null)
            {
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = Mathf.Clamp(defaultOrthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
                targetCamera.nearClipPlane = 0.3f;
                targetCamera.farClipPlane = 2000f;
                PositionCameraTransform();
            }
        }

        private void HandleIsometricScrollZoom()
        {
            if (Time.timeScale <= 0f) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    float factor = scrollY > 0f ? 0.88f : 1.14f;
                    SetDesiredZoom(desiredOrthoSize * factor);
                }
            }
        }

        private void EnsureCameraReference()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
            }
        }

        private void EnsureFirstPersonHeroRoot()
        {
            if (firstPersonHeroRoot == null)
            {
                GameObject spawnGo = GameObject.Find("ColonyHeroSpawnPoint");
                if (spawnGo == null) spawnGo = GameObject.Find("ColonyHeroSpawn");
                if (spawnGo != null) firstPersonHeroRoot = spawnGo.transform;
            }
        }

        private void HandleFirstPersonFreeLook()
        {
            if (Time.timeScale <= 0f)
            {
                isFreeLookDragging = false;
                return;
            }

            Pointer ptr = Pointer.current;
            if (ptr == null) return;

            if (ptr.press.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi)
                {
                    isFreeLookDragging = true;
                    lastFreeLookPos = ptr.position.ReadValue();
                }
            }
            else if (ptr.press.isPressed && isFreeLookDragging)
            {
                Vector2 cur = ptr.position.ReadValue();
                Vector2 delta = cur - lastFreeLookPos;
                lastFreeLookPos = cur;

                AddFirstPersonYaw(delta.x * freeLookSensitivity);
                fpPitch = Mathf.Clamp(fpPitch - delta.y * freeLookSensitivity, -35f, 40f);
            }
            else if (!ptr.press.isPressed)
            {
                isFreeLookDragging = false;
            }
        }

        private void PositionFirstPersonCamera()
        {
            Vector3 basePos = firstPersonHeroRoot != null ? firstPersonHeroRoot.position : transform.position;
            float bobY = Mathf.Sin(fpBobPhase) * 0.090f * fpBobBlend;
            float bobX = Mathf.Cos(fpBobPhase * 0.5f) * 0.044f * fpBobBlend;

            Quaternion lookRot = Quaternion.Euler(fpPitch, fpYaw, 0f);
            Vector3 eyePos = basePos + Vector3.up * (firstPersonEyeHeight + bobY) + (lookRot * Vector3.right * bobX);

            targetCamera.transform.SetPositionAndRotation(eyePos, lookRot);
        }

        private void ApplyHeroShadowOnlyMode(bool shadowsOnly)
        {
            if (firstPersonHeroRoot == null) return;
            ShadowCastingMode targetMode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            Renderer[] renderers = firstPersonHeroRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].shadowCastingMode != targetMode)
                {
                    renderers[i].shadowCastingMode = targetMode;
                }
            }
        }

        private void PositionCameraTransform()
        {
            Quaternion rot = Quaternion.Euler(isometricEulerAngles);
            targetCamera.transform.rotation = rot;
            targetCamera.transform.position = transform.position - (rot * Vector3.forward * cameraDistance);
        }

        private Vector3 ClampPivot(Vector3 candidate)
        {
            return new Vector3(
                Mathf.Clamp(candidate.x, panBoundsX.x, panBoundsX.y),
                0f,
                Mathf.Clamp(candidate.z, panBoundsZ.x, panBoundsZ.y));
        }
    }
}
