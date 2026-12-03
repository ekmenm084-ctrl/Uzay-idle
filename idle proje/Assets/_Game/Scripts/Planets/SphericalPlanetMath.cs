using UnityEngine;

namespace AstroCore.Planets
{
    /// <summary>
    /// Tam 3D Küresel Gezegen (Merkez: (0, -R, 0), Kuzey Kutbu / Ana Üs: (0, 0, 0)) için
    /// yüzey normali, küresel yerçekimi izdüşümü ve Kuzey Kutbu üs avlusu düzleştirme matematiği.
    /// </summary>
    public static class SphericalPlanetMath
    {
        public const float PlanetRadius = 210f;
        public static readonly Vector3 PlanetCenter = new Vector3(0f, -PlanetRadius, 0f);

        // Kuzey kutbundaki 5x Ana Koloni Üssü'nün tabanının boşluksuz oturması için yumuşak düz plato geçişi (radyan)
        private const float FlatCourtyardInnerAngleRad = 0.175f; // ~37.1m yarıçap (y == 0 tam düz)
        private const float FlatCourtyardOuterAngleRad = 0.285f; // ~61.5m yarıçap (tam küreye pürüzsüz geçiş)

        public static Vector3 GetSurfaceNormal(Vector3 worldPos)
        {
            Vector3 diff = worldPos - PlanetCenter;
            float sq = diff.sqrMagnitude;
            if (sq < 1e-6f) return Vector3.up;
            return diff / Mathf.Sqrt(sq);
        }

        /// <summary>
        /// Verilen birim küre normali yönünde gezegenin merkezden yüzey yarıçapını döner.
        /// Hem 3D gezegen mesh'i hem de karakter/bina yerleşimi birebir bu fonksiyonu kullanır.
        /// </summary>
        public static float GetTerrainRadiusAtNormal(Vector3 unitNormal)
        {
            float cosTheta = Mathf.Clamp(unitNormal.y, -1f, 1f);
            if (cosTheta <= 0.85f)
            {
                return PlanetRadius;
            }

            float theta = Mathf.Acos(cosTheta);
            if (theta >= FlatCourtyardOuterAngleRad)
            {
                return PlanetRadius;
            }

            // y = 0 düzlemi için gereken merkez yarıçapı: R / cos(theta)
            float flatRadius = PlanetRadius / Mathf.Max(0.85f, cosTheta);
            if (theta <= FlatCourtyardInnerAngleRad)
            {
                return flatRadius;
            }

            float t = Mathf.SmoothStep(0f, 1f, (theta - FlatCourtyardInnerAngleRad) / (FlatCourtyardOuterAngleRad - FlatCourtyardInnerAngleRad));
            return Mathf.Lerp(flatRadius, PlanetRadius, t);
        }

        public static Vector3 GetSurfacePointFromNormal(Vector3 unitNormal, float heightAboveSurface = 0f)
        {
            Vector3 n = unitNormal.sqrMagnitude > 1e-6f ? unitNormal.normalized : Vector3.up;
            float r = GetTerrainRadiusAtNormal(n) + heightAboveSurface;
            return PlanetCenter + n * r;
        }

        public static Vector3 ProjectToSurface(Vector3 worldPos, float heightAboveSurface = 0f)
        {
            Vector3 n = GetSurfaceNormal(worldPos);
            float r = GetTerrainRadiusAtNormal(n) + heightAboveSurface;
            return PlanetCenter + n * r;
        }

        public static Quaternion CreateSurfaceRotation(Vector3 unitNormal, float yawDegrees)
        {
            Vector3 n = unitNormal.sqrMagnitude > 1e-6f ? unitNormal.normalized : Vector3.up;
            Vector3 refFwd = Mathf.Abs(n.y) < 0.92f
                ? Vector3.ProjectOnPlane(Vector3.up, n).normalized
                : Vector3.ProjectOnPlane(Vector3.forward, n).normalized;
            if (refFwd.sqrMagnitude < 1e-5f) refFwd = Vector3.Cross(n, Vector3.right).normalized;
            return Quaternion.AngleAxis(yawDegrees, n) * Quaternion.LookRotation(refFwd, n);
        }

        public static float GreatCircleDistance(Vector3 worldA, Vector3 worldB)
        {
            Vector3 na = GetSurfaceNormal(worldA);
            Vector3 nb = GetSurfaceNormal(worldB);
            float dot = Mathf.Clamp(Vector3.Dot(na, nb), -1f, 1f);
            return Mathf.Acos(dot) * PlanetRadius;
        }
    }
}
