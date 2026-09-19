using UnityEngine;

namespace DroneExpress.Online
{
    public sealed class CargoSpawnPoint : MonoBehaviour
    {
        [SerializeField] private int id;
        [SerializeField] private bool initial;
        [SerializeField, Min(0.5f)] private float occupancyRadius = 4f;

        public int Id => id;
        public bool IsInitial => initial;
        public float OccupancyRadius => occupancyRadius;

        public void Configure(int pointId, bool isInitial, float radius = 4f)
        {
            id = pointId;
            initial = isInitial;
            occupancyRadius = Mathf.Max(0.5f, radius);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = initial ? Color.cyan : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, occupancyRadius);
        }
#endif
    }
}
