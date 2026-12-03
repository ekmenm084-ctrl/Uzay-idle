using UnityEngine;

namespace AstroCore.Planets
{
    /// <summary>
    /// Küresel gezegen yüzeyindeki dağ, kanyon kayalığı ve dikitlerin karakter çarpışma yarıçapını tutar.
    /// </summary>
    public sealed class SphericalSurfaceObstacle : MonoBehaviour
    {
        [SerializeField] private float radius = 8f;

        public float Radius => radius;

        public void Configure(float obstacleRadius)
        {
            radius = Mathf.Max(0.5f, obstacleRadius);
        }
    }
}
