using UnityEngine;
using Game.Core;
using Game.Input;

namespace Game.Gameplay
{
    // Flow of a run: Space (or a tap) starts it, reaching the victory distance ends it.
    // When the run ends, the score is calculated once.
    public class RunFlow : MonoBehaviour
    {
        [SerializeField] private LaneInput input;
        [SerializeField] private PlayerRunner runner;
        [SerializeField] private float victoryDistance = 1000f;

        private void OnEnable()
        {
            input.StartRequested += OnStartRequested;
        }

        private void OnDisable()
        {
            input.StartRequested -= OnStartRequested;
        }

        private void Start()
        {
            GameStateManager.Instance.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.StateChanged -= OnStateChanged;
        }

        private void OnStartRequested()
        {
            if (GameStateManager.Instance.Current == GameState.MainMenu)
                GameStateManager.Instance.StartRun();
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            bool runEnded = to == GameState.GameOver || to == GameState.Victory;
            if (runEnded && RunSession.Instance != null)
                RunSession.Instance.FinishRun(runner.Distance);
        }

        private void Update()
        {
            if (GameStateManager.Instance.Current != GameState.Playing) return;

            // TODO (open question): also play the Extraction Portal sequence here if the plan requires it
            if (runner.Distance >= victoryDistance)
                GameStateManager.Instance.Win();
        }
    }
}