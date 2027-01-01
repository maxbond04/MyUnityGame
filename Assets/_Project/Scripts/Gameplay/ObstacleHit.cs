using System;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Frontal trigger of an obstacle: touching it ends the run.
    [RequireComponent(typeof(Collider))]
    public class ObstacleHit : MonoBehaviour
    {
        public static event Action<Vector3> Hit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Hit = null;

        private void OnTriggerEnter(Collider other)
        {
            if (GameStateManager.Instance.Current != GameState.Playing) return;
            if (!other.TryGetComponent<PlayerMotor>(out _)) return;

            Hit?.Invoke(transform.position);
            GameStateManager.Instance.EndRun();
        }
    }
}