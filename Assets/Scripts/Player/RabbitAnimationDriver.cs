using UnityEngine;

public class RabbitAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static readonly int MovingParameter = Animator.StringToHash("Moving");
    private static readonly int AirborneParameter = Animator.StringToHash("Airborne");
    private static readonly int JumpState = Animator.StringToHash("Base Layer.Jump");

    public void PlayJump ()
    {
        if ( animator == null ) return;

        animator.SetBool(AirborneParameter, true);
        animator.Play(JumpState, 0, 0f);
    }

    public void UpdateMovement ( Vector3 displacement, bool hasMoveInput, bool grounded )
    {
        if ( animator == null ) return;

        displacement.y = 0f;
        float minimumDistance = 0.1f * Time.deltaTime;
        bool moving = hasMoveInput && displacement.sqrMagnitude > minimumDistance * minimumDistance;

        animator.SetBool(MovingParameter, moving);
        animator.SetBool(AirborneParameter, !grounded);
    }
}
