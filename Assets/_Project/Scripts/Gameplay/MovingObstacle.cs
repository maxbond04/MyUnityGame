using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Oncoming train: waits until the player is close, then drives towards the player (-Z).
    // It is pooled with its chunk, so it resets itself every time the chunk is reused.
    public class MovingObstacle : MonoBehaviour
    {
        [SerializeField] private float speed = 8f;
        [SerializeField] private float activationDistance = 60f;

        private TrackChunk chunk;
        private Vector3 startLocalPosition;
        private bool moving;

        private void Awake()
        {
            chunk = GetComponentInParent<TrackChunk>();
            startLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            transform.localPosition = startLocalPosition;
            moving = false;
        }

        private void Update()
        {
            if (GameStateManager.Instance.Current != GameState.Playing) return;
            if (chunk == null || chunk.Player == null) return;

            if (!moving)
            {
                if (chunk.Player.position.z < transform.position.z - activationDistance) return;
                moving = true;
            }

            transform.Translate(0f, 0f, -speed * Time.deltaTime, Space.World);
        }
    }
}