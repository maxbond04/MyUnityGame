using System;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // TEMPORARY developer readout: FPS, memory, GC runs and run data.
    // Active only in the Editor and in development builds. Delete with the other dev code.
    public class DevStats : MonoBehaviour
    {
        private float timer;
        private int frames;
        private string text = "";
        private GUIStyle style;

        private void Awake()
        {
            // Never runs in release builds: no string formatting and no IMGUI drawing
            if (!Debug.isDebugBuild) enabled = false;
        }

        private void Update()
        {
            frames++;
            timer += Time.unscaledDeltaTime;
            if (timer < 0.25f) return;

            float fps = frames / timer;
            float memoryMb = GC.GetTotalMemory(false) / (1024f * 1024f);

            RunSession session = RunSession.Instance;
            string run = session != null
                ? $"\nCoins: {session.CoinsCollected}\nMeters: {session.MetersTraveled}"
                  + (session.IsFinished ? $"\nTotal score: {session.TotalScore}" : "")
                : "";

            text = $"FPS: {fps:F0}\nMem: {memoryMb:F1} MB\nGC runs: {GC.CollectionCount(0)}{run}";
            frames = 0;
            timer = 0f;
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 22 };
            GUI.Label(new Rect(20, 20, 400, 200), text, style);
        }
    }
}