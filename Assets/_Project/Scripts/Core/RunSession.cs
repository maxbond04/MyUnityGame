using System;
using UnityEngine;

namespace Game.Core
{
    // Data of the current run and its score.
    // Total Score = Meters Traveled + (Coins Collected x CoinPoints), calculated once when the run ends.
    public class RunSession : MonoBehaviour
    {
        public const int CoinPoints = 10;

        public static RunSession Instance { get; private set; }

        public int CoinsCollected { get; private set; }

        // Live value, written by PlayerRunner while the run is going
        public float Distance { get; set; }
        public int MetersTraveled => Mathf.FloorToInt(Distance);

        // Valid only when IsFinished is true
        public int TotalScore { get; private set; }
        public bool IsFinished { get; private set; }

        public event Action<int> CoinsChanged; // coins collected so far
        public event Action<int> RunFinished;  // total score

        public static int CalculateScore(int metersTraveled, int coinsCollected)
            => metersTraveled + coinsCollected * CoinPoints;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            GameStateManager.Instance.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.StateChanged -= OnStateChanged;
            if (Instance == this) Instance = null;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            // New run (not a resume from pause): reset the run data
            if (to == GameState.Playing && from != GameState.Paused)
            {
                CoinsCollected = 0;
                Distance = 0f;
                TotalScore = 0;
                IsFinished = false;
                CoinsChanged?.Invoke(CoinsCollected);
            }
        }

        public void AddCoin()
        {
            CoinsCollected++;
            CoinsChanged?.Invoke(CoinsCollected);
        }

        // Called once when the run ends (game over or victory)
        public void FinishRun(float finalDistance)
        {
            if (IsFinished) return;

            Distance = finalDistance;
            TotalScore = CalculateScore(MetersTraveled, CoinsCollected);
            IsFinished = true;
            RunFinished?.Invoke(TotalScore);
        }
    }
}