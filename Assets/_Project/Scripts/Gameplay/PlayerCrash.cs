using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Placeholder crash animation: the player tips over when the run fails.
    // Replaced by a real animation in 2.2.
    public class PlayerCrash : MonoBehaviour
    {
        [SerializeField] private float duration = 0.35f;
        [SerializeField] private float tipAngle = 80f;

        private float elapsed = -1f; // negative = not playing

        private void Start()
        {
            GameStateManager.Instance.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.GameOver)
            {
                elapsed = 0f;
            }
            else if (to == GameState.Playing && from != GameState.Paused)
            {
                elapsed = -1f;
                transform.rotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            if (elapsed < 0f || elapsed >= duration) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.rotation = Quaternion.Euler(Mathf.Lerp(0f, tipAngle, t), 0f, 0f);
        }
    }
}