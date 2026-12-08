using UnityEngine;

namespace Game.Gameplay
{
    // Rigid follow camera: tracks the player's Z only. X and Y are fixed, so lane changes
    // and jumps never move the camera. Runs in LateUpdate, after PlayerMotor has moved the player.
    // On narrow screens (portrait) the camera is moved back along its viewing line so that both
    // outer lanes always fit into the view.
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distanceBehind = 7f; // for a wide screen
        [SerializeField] private float height = 4f;         // for a wide screen
        [SerializeField] private float fixedX = 0f;
        [SerializeField] private float pitch = 18f;

        [Header("Aspect fit")]
        [SerializeField] private float lookHeight = 1f;           // height of the player's centre on the ground
        [SerializeField] private float requiredHalfWidth = 4.5f;  // both outer lanes (centres at +-3, edges at +-4.5)
        [SerializeField] private float maxScale = 3f;

        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float pitchRad = pitch * Mathf.Deg2Rad;

            // Depth of the player along the camera's view axis for the wide-screen setup
            float depth = distanceBehind * Mathf.Cos(pitchRad) + (height - lookHeight) * Mathf.Sin(pitchRad);

            // Depth at which the required width just fits into the horizontal field of view
            float tanHalfVertical = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float neededDepth = requiredHalfWidth / (cam.aspect * tanHalfVertical);

            // On a narrow screen move the camera away from the player along the same viewing line
            float scale = Mathf.Clamp(neededDepth / depth, 1f, maxScale);

            transform.SetPositionAndRotation(
                new Vector3(
                    fixedX,
                    lookHeight + (height - lookHeight) * scale,
                    target.position.z - distanceBehind * scale),
                Quaternion.Euler(pitch, 0f, 0f));
        }
    }
}