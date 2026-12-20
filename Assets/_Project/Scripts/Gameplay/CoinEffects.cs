using UnityEngine;

namespace Game.Gameplay
{
    // A small ring of pre-created particle systems for the coin splash.
    // Nothing is created during a run.
    public class CoinEffects : MonoBehaviour
    {
        public static CoinEffects Instance { get; private set; }

        [SerializeField] private ParticleSystem splashPrefab;
        [SerializeField] private int poolSize = 8;

        private ParticleSystem[] splashes;
        private int next;

        private void Awake()
        {
            Instance = this;

            if (splashPrefab == null)
            {
                Debug.LogError("CoinEffects: assign the CoinSplash prefab.", this);
                return;
            }

            splashes = new ParticleSystem[poolSize];
            for (int i = 0; i < splashes.Length; i++)
                splashes[i] = Instantiate(splashPrefab, transform);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(Vector3 position)
        {
            if (splashes == null) return;

            ParticleSystem splash = splashes[next];
            next = (next + 1) % splashes.Length;

            splash.transform.position = position;
            splash.Clear();
            splash.Play();
        }
    }
}