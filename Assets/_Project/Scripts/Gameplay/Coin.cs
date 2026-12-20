using System;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // A collectible coin. It is a child of a pooled track chunk: on pickup it is deactivated,
    // and the chunk re-activates it when the chunk is taken from the pool again.
    [RequireComponent(typeof(Collider))]
    public class Coin : MonoBehaviour
    {
        
        [SerializeField] private float spinSpeed = 180f; // degrees per second

        // Raised on pickup with the coin position (the ding sound is wired to it in 2.3)
        public static event Action<Vector3> Collected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Collected = null;

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameStateManager.Instance.Current != GameState.Playing) return;
            if (!other.TryGetComponent<PlayerMotor>(out _)) return;

            if (RunSession.Instance != null)
                RunSession.Instance.AddCoin();
            if (CoinEffects.Instance != null)
                CoinEffects.Instance.Play(transform.position);

            Collected?.Invoke(transform.position);
            gameObject.SetActive(false);
        }
    }
}