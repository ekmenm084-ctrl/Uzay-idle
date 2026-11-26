using UnityEngine;

namespace AstroCore.CameraInput
{
    /// <summary>
    /// 3D İzometrik (Orthographic) mobil koloni kamera sistemi.
    /// Dikey (9:16 Portrait) ekranda üssü ideal açıyla çerçeveler, sönümlemeli (damped) hedef takibi
    /// ve harita sınırlandırması (bounds clamping) sağlar.
    /// </summary>
    [ExecuteAlways]
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [Header("İzometrik Açı ve Kadraj")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Vector3 isometricEulerAngles = new Vector3(38f, 45f, 0f);
        [SerializeField] private float cameraDistance = 35f;
        [SerializeField, Range(5f, 24f)] private float defaultOrthoSize = 11.5f;
        [SerializeField] private Vector2 orthoSizeLimits = new Vector2(6.5f, 18f);

        [Header("Harita Sınırları ve Yumuşatma")]
        [SerializeField] private Vector2 panBoundsX = new Vector2(-18f, 18f);
        [SerializeField] private Vector2 panBoundsZ = new Vector2(-18f, 18f);
        [SerializeField, Range(0.05f, 0.5f)] private float panSmoothTime = 0.14f;
        [SerializeField, Range(0.05f, 0.5f)] private float zoomSmoothTime = 0.12f;

        private Vector3 desiredPivotPosition;
        private Vector3 pivotVelocity;
        private float desiredOrthoSize;
        private float zoomVelocity;

        public Camera TargetCamera => targetCamera;
        public float CurrentOrthoSize => targetCamera != null ? targetCamera.orthographicSize : defaultOrthoSize;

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

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            if (!Application.isPlaying)
            {
                ApplyImmediate();
                return;
            }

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

        public void ApplyImmediate()
        {
            EnsureCameraReference();
            transform.position = ClampPivot(desiredPivotPosition);
            if (targetCamera != null)
            {
                targetCamera.orthographic = true;
                targetCamera.orthographicSize = Mathf.Clamp(defaultOrthoSize, orthoSizeLimits.x, orthoSizeLimits.y);
                targetCamera.nearClipPlane = 0.3f;
                targetCamera.farClipPlane = 120f;
                PositionCameraTransform();
            }
        }

        private void EnsureCameraReference()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponentInChildren<Camera>();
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
