using UnityEngine;

namespace DroneExpress.Online
{
    [CreateAssetMenu(menuName = "Drone Express/Online Network Assets")]
    public sealed class OnlineNetworkAssets : ScriptableObject
    {
        [SerializeField] private GameObject cargoPrefab;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private GameObject playerOnePrefab;
        [SerializeField] private GameObject playerTwoPrefab;
        [SerializeField] private GameObject matchManagerPrefab;
        [SerializeField] private Font uiFont;

        public GameObject CargoPrefab => cargoPrefab;
        public GameObject ProjectilePrefab => projectilePrefab;
        public GameObject PlayerOnePrefab => playerOnePrefab;
        public GameObject PlayerTwoPrefab => playerTwoPrefab;
        public GameObject MatchManagerPrefab => matchManagerPrefab;
        public Font UiFont => uiFont;

        public void Configure(
            GameObject cargo,
            GameObject projectile,
            GameObject playerOne,
            GameObject playerTwo,
            GameObject matchManager,
            Font font)
        {
            cargoPrefab = cargo;
            projectilePrefab = projectile;
            playerOnePrefab = playerOne;
            playerTwoPrefab = playerTwo;
            matchManagerPrefab = matchManager;
            uiFont = font;
        }
    }
}
