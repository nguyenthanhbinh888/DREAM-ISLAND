using UnityEngine;

namespace DreamIsland.Player
{
    /// <summary>
    /// Updates Animator directional parameters from PlayerMotor2D without allocations.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        [SerializeField] private PlayerMotor2D m_Motor;

        private Animator _animator;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (m_Motor == null)
            {
                m_Motor = GetComponent<PlayerMotor2D>();
            }
        }

        private void LateUpdate()
        {
            if (_animator == null || m_Motor == null)
            {
                return;
            }

            Vector2 dir = m_Motor.FacingDirection;
            _animator.SetFloat(MoveXHash, dir.x);
            _animator.SetFloat(MoveYHash, dir.y);
            _animator.SetBool(IsMovingHash, m_Motor.IsMoving);
        }
    }
}
