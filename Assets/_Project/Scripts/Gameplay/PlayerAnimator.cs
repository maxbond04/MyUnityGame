using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    // Syncs character animations with GameStateManager, PlayerMotor jumps, and grounded state.
    [RequireComponent(typeof(PlayerMotor), typeof(CharacterController))]
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private float jumpGroundLock = 0.12f;

        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
        private static readonly int JumpHash = Animator.StringToHash("Jump");

        private PlayerMotor motor;
        private CharacterController controller;
        private float airLockTimer;

        private void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            controller = GetComponent<CharacterController>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            motor.Jumped += OnJumped;
        }

        private void OnDisable()
        {
            motor.Jumped -= OnJumped;
        }

        private void Start()
        {
            var manager = GameStateManager.Instance;
            manager.StateChanged += OnStateChanged;
            ApplyState(manager.Current, manager.Current);
            if (animator != null)
                animator.SetBool(IsGroundedHash, controller.isGrounded);
        }

        private void OnDestroy()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.StateChanged -= OnStateChanged;
        }

        private void OnJumped()
        {
            if (animator == null) return;

            airLockTimer = jumpGroundLock;
            animator.SetBool(IsGroundedHash, false);
            animator.SetTrigger(JumpHash);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            ApplyState(from, to);
        }

        private void ApplyState(GameState from, GameState to)
        {
            if (animator == null) return;

            if (to == GameState.Paused)
            {
                animator.speed = 0f;
                return;
            }

            animator.speed = 1f;

            bool isNewRun = to == GameState.Playing && from != GameState.Paused;
            if (isNewRun || to == GameState.GameOver)
            {
                airLockTimer = 0f;
                animator.ResetTrigger(JumpHash);
            }

            animator.SetBool(IsDeadHash, to == GameState.GameOver);
            animator.SetBool(IsRunningHash, to == GameState.Playing);

            if (isNewRun)
                animator.SetBool(IsGroundedHash, controller.isGrounded);
        }

        private void Update()
        {
            if (animator == null) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.Current == GameState.Paused)
                return;

            if (airLockTimer > 0f)
            {
                airLockTimer -= Time.deltaTime;
                animator.SetBool(IsGroundedHash, false);
            }
            else
            {
                animator.SetBool(IsGroundedHash, controller.isGrounded);
            }
        }
    }
}