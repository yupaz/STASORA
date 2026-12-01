using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider))]
public class PuzzleReset : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerRespawn playerRespawn;
    [SerializeField] private MovableObject2D[] movableObjects;

    [Header("Input")]
    [SerializeField] private Key resetKey = Key.T;

    private BoxCollider resetArea;

    private void Awake ()
    {
        resetArea = GetComponent<BoxCollider>();
        resetArea.isTrigger = true;
    }

    private void Update ()
    {
        if ( DimensionTransition.InputLocked ) return;
        if ( Keyboard.current == null ) return;
        if ( playerRespawn == null ) return;
        if ( CheckpointManager.Instance == null ) return;

        if ( ! Keyboard.current[resetKey].wasPressedThisFrame )
            return;

        if ( ! IsPlayerInArea() ) return;

        ResetPuzzle();
    }

    private bool IsPlayerInArea ()
    {
        Vector3 playerPosition =
            playerRespawn.transform.position;

        // Ignore depth while the player is in 2D.
        if ( DimensionManager.Instance != null
             && DimensionManager.Instance.Is2D )
        {
            Bounds bounds = resetArea.bounds;

            return playerPosition.x >= bounds.min.x
                && playerPosition.x <= bounds.max.x
                && playerPosition.y >= bounds.min.y
                && playerPosition.y <= bounds.max.y;
        }

        return resetArea.bounds.Contains(playerPosition);
    }

    public void ResetPuzzle ()
    {
        if ( playerRespawn == null ) return;
        if ( CheckpointManager.Instance == null ) return;
        if ( DimensionTransition.InputLocked ) return;

        // Return to the last checkpoint and resume time.
        playerRespawn.Respawn();

        // Restore all movable objects belonging to the puzzle.
        if ( movableObjects != null )
        {
            foreach ( MovableObject2D movableObject in movableObjects )
            {
                if ( movableObject != null )
                    movableObject.ResetPosition();
            }
        }

        Debug.Log(
            "STASORA: Puzzle reset - " + gameObject.name
        );
    }
}
