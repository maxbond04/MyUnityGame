using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Runner-style follow camera. Z follows the player rigidly (no smoothing, so forward motion
    // never wobbles). X (lane changes) and Y (jumps) are followed only partially and smoothly,
    // and the pitch never changes. On narrow screens the camera moves back along its viewing
    // line so that the whole track stays visible.
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distanceBehind = 7f; // for a wide screen
        [SerializeField] private float height = 4f;         // for a wide screen
        [SerializeField] private float pitch = 18f;

        [Header("Follow")]
        [SerializeField, Range(0f, 1f)] private float lateralFollow = 0.35f;  // share of the player's X offset
        [SerializeField, Range(0f, 1f)] private float verticalFollow = 0.3f;  // share of the jump height
        [SerializeField] private float lateralSmoothTime = 0.15f;
        [SerializeField] private float verticalSmoothTime = 0.1f;

        [Header("Aspect fit")]
        [SerializeField] private float lookHeight = 1f;           // height of the player's centre on the ground
        [SerializeField] private float trackHalfWidth = 4.5f;     // outer edges of the outer lanes
        [SerializeField] private float outerLaneX = 3f;           // centre of an outer lane
        [SerializeField] private float maxScale = 3f;

        private Camera cam;
        private float offsetX;
        private float offsetY;
        private float velocityX;
        private float velocityY;

        private void Awake()
        {
            cam = GetComponent<Camera>();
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

        private void OnStateChanged(GameState from, GameState to)
        {
            // New run (not a resume from pause): put the camera back without gliding
            if (to == GameState.Playing && from != GameState.Paused)
            {
                offsetX = offsetY = 0f;
                velocityX = velocityY = 0f;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // Smooth, partial follow of lane changes and jumps
            float targetX = target.position.x * lateralFollow;
            float targetY = Mathf.Max(0f, target.position.y - lookHeight) * verticalFollow;
            offsetX = Mathf.SmoothDamp(offsetX, targetX, ref velocityX, lateralSmoothTime);
            offsetY = Mathf.SmoothDamp(offsetY, targetY, ref velocityY, verticalSmoothTime);

            // Aspect fit: the camera may sit up to outerLaneX * lateralFollow off-centre,
            // so the visible half width must cover that too
            float requiredHalfWidth = trackHalfWidth + outerLaneX * lateralFollow;

            float pitchRad = pitch * Mathf.Deg2Rad;
            float depth = distanceBehind * Mathf.Cos(pitchRad) + (height - lookHeight) * Mathf.Sin(pitchRad);
            float tanHalfVertical = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float neededDepth = requiredHalfWidth / (cam.aspect * tanHalfVertical);
            float scale = Mathf.Clamp(neededDepth / depth, 1f, maxScale);

            transform.SetPositionAndRotation(
                new Vector3(
                    offsetX,
                    lookHeight + (height - lookHeight) * scale + offsetY,
                    target.position.z - distanceBehind * scale),
                Quaternion.Euler(pitch, 0f, 0f));
        }
    }
}