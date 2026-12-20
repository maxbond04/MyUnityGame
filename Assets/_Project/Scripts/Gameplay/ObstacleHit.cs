using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Frontal trigger of an obstacle: touching it ends the run.
    [RequireComponent(typeof(Collider))]
    public class ObstacleHit : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerMotor>(out _))
                GameStateManager.Instance.EndRun();
        }
    }
}