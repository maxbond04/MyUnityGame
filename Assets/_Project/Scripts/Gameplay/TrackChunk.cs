using UnityEngine;
using UnityEngine.Pool;

namespace Game.Gameplay
{
    // Sits on the root of every track chunk prefab.
    public class TrackChunk : MonoBehaviour
    {
        [SerializeField] private float length = 30f;
        [SerializeField, Range(0, 3)] private int difficulty = 1;

        private Coin[] coins;

        public float Length => Mathf.Max(1f, length);
        public int Difficulty => difficulty;
        public float StartZ => transform.position.z;
        public float EndZ => StartZ + Length;

        public IObjectPool<TrackChunk> Pool { get; set; }

        // Set by TrackSpawner, used by moving obstacles
        public Transform Player { get; set; }

        private void Awake()
        {
            coins = GetComponentsInChildren<Coin>(true);
        }

        // The chunk was taken from the pool: bring back the coins that were collected last time
        private void OnEnable()
        {
            if (coins == null) return;
            for (int i = 0; i < coins.Length; i++)
                coins[i].gameObject.SetActive(true);
        }

        // Hides the coins that lie before the given world Z (keeps the start of a run clear)
        public void HideCoinsBefore(float worldZ)
        {
            if (coins == null) return;
            for (int i = 0; i < coins.Length; i++)
            {
                if (coins[i].transform.position.z < worldZ)
                    coins[i].gameObject.SetActive(false);
            }
        }
        public void Release()
        {
            if (Pool != null) Pool.Release(this);
            else gameObject.SetActive(false);
        }
    }
}