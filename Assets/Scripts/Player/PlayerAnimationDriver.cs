using UnityEngine;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class PlayerAnimationDriver : MonoBehaviour
{
    const string IsMovingParameter = "IsMoving";
    const string DirectionParameter = "Direction";

    PlayerController playerController;
    SpriteRenderer spriteRenderer;
    Animator animator;
    Vector2 facingDirection = Vector2.down;

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    void LateUpdate()
    {
        if (playerController == null || spriteRenderer == null || animator == null)
        {
            return;
        }

        Vector2 move = playerController.GetMoveInput();
        bool isMoving = move.sqrMagnitude > 0.001f;
        if (isMoving)
        {
            facingDirection = move.normalized;
        }
        else
        {
            Vector2 lastMove = playerController.GetLastMoveDirection();
            if (lastMove.sqrMagnitude > 0.001f)
            {
                facingDirection = lastMove.normalized;
            }
        }

        animator.SetBool(IsMovingParameter, isMoving);
        animator.SetInteger(DirectionParameter, GetDirectionIndex(facingDirection));

        if (Mathf.Abs(facingDirection.x) > Mathf.Abs(facingDirection.y))
        {
            spriteRenderer.flipX = facingDirection.x < 0f;
        }
        else
        {
            spriteRenderer.flipX = false;
        }
    }

    static int GetDirectionIndex(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            return 1;
        }

        return direction.y >= 0f ? 2 : 0;
    }
}
