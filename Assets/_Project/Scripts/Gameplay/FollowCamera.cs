using UnityEngine;

namespace Game.Gameplay
{
    // Rigid follow camera: tracks the player's Z only. X and Y are fixed, so lane changes
    // and jumps never move the camera. Runs in LateUpdate, after PlayerMotor has moved the player.
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distanceBehind = 7f;
        [SerializeField] private float height = 4f;
        [SerializeField] private float fixedX = 0f;
        [SerializeField] private float pitch = 18f;

        private void LateUpdate()
        {
            if (target == null) return;

            transform.SetPositionAndRotation(
                new Vector3(fixedX, height, target.position.z - distanceBehind),
                Quaternion.Euler(pitch, 0f, 0f));
        }
    }
}