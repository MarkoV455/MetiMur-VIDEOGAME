using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float acceleration = 30f; // how fast velocity changes

    [Header("Optional")]
    [Tooltip("Optional Animator to drive sprite/facing. Exposes MoveX, MoveY, Speed.")]
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 lastNonZeroDirection = Vector2.down;

    // InputAction created in code so you don't need a generated InputAction asset.
    private InputAction moveAction;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            // If no Rigidbody2D exists add one configured for top-down movement.
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        // Move action supports gamepad left stick + WASD + arrow keys
        moveAction = new InputAction("Move", InputActionType.Value, binding: "<Gamepad>/leftStick");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");

        moveAction.Enable();
    }

    private void OnEnable()
    {
        if (moveAction != null) moveAction.Enable();
    }

    private void OnDisable()
    {
        if (moveAction != null) moveAction.Disable();
    }

    private void Update()
    {
        // Read instantaneous input each frame (polled)
        moveInput = moveAction.ReadValue<Vector2>();

        // Keep last non-zero direction for idle facing
        if (moveInput.sqrMagnitude > 0.001f)
            lastNonZeroDirection = moveInput.normalized;

        // Update animator if present (useful for 2D sprite controllers)
        if (animator != null)
        {
            // For a classic Zelda look, it's common to prefer a 4-direction facing.
            Vector2 face = Get4Direction(lastNonZeroDirection);
            animator.SetFloat("MoveX", face.x);
            animator.SetFloat("MoveY", face.y);
            animator.SetFloat("Speed", moveInput.sqrMagnitude);
        }
    }

    private void FixedUpdate()
    {
        // Calculate desired velocity and smoothly approach it
        Vector2 desiredVelocity = moveInput.normalized * moveSpeed;
        Vector2 newVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVelocity, acceleration * Time.fixedDeltaTime);
        rb.linearVelocity = newVelocity;
    }

    // Convert a normalized vector into one of the four cardinal directions (up/down/left/right).
    // This helps drive 4-directional sprite facing when using an Animator with directional states.
    private Vector2 Get4Direction(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return Vector2.down; // default
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            return dir.x > 0 ? Vector2.right : Vector2.left;
        else
            return dir.y > 0 ? Vector2.up : Vector2.down;
    }
}
