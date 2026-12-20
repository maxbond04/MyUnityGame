using UnityEngine;
using Game.Core;

namespace Game.UI
{
    // TEMPORARY screens drawn with IMGUI until the real UI is built in 2.4.
    // The component is disabled while playing, so IMGUI costs nothing during a run.
    public class RunScreens : MonoBehaviour
    {
        private GameState state;
        private GUIStyle titleStyle;
        private GUIStyle textStyle;
        private GUIStyle buttonStyle;

        private void Start()
        {
            GameStateManager manager = GameStateManager.Instance;
            manager.StateChanged += OnStateChanged;
            Apply(manager.Current);
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState from, GameState to) => Apply(to);

        private void Apply(GameState newState)
        {
            state = newState;
            enabled = newState == GameState.MainMenu
                   || newState == GameState.GameOver
                   || newState == GameState.Victory;
        }

        private void OnGUI()
        {
            EnsureStyles();

            GUILayout.BeginArea(new Rect(0f, 0f, Screen.width, Screen.height));
            GUILayout.FlexibleSpace();

            switch (state)
            {
                case GameState.MainMenu:
                    GUILayout.Label("Press Space to Run", titleStyle);
                    break;
                case GameState.Victory:
                    DrawResult("Level Complete");
                    break;
                case GameState.GameOver:
                    DrawResult("Game Over");
                    break;
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

       private void DrawResult(string title)
       {
            GUILayout.Label(title, titleStyle);

            RunSession session = RunSession.Instance;
            if (session != null)
            {
                GUILayout.Label(
                    $"Meters: {session.MetersTraveled}    Coins: {session.CoinsCollected} x {RunSession.CoinPoints}",
                    textStyle);
                GUILayout.Label($"Total Score: {session.TotalScore}", textStyle);
            }

            GUILayout.Space(Screen.height * 0.04f);

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Retry", buttonStyle,
                    GUILayout.Width(Screen.width * 0.3f), GUILayout.Height(Screen.height * 0.1f)))
                GameStateManager.Instance.StartRun();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;

            int size = Mathf.RoundToInt(Screen.height * 0.07f);
            titleStyle = new GUIStyle(GUI.skin.label)
                { fontSize = size, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            textStyle = new GUIStyle(GUI.skin.label)
                { fontSize = size / 2, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = size / 2 };
        }
    }
}