using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class RunnerPlayer : MonoBehaviour
{
    public float forwardSpeed = 8f;
    public float laneDistance = 3f;
    public float laneChangeSpeed = 10f;
    public float jumpHeight = 2f;
    public float gravity = -20f;

    private CharacterController controller;
    private int currentLane = 1;
    private float verticalSpeed;
    private bool jumpRequested;

    public bool IsGameOver { get; private set; }

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (IsGameOver) return;

        ReadKeyboard();

        float targetX = (currentLane - 1) * laneDistance;

        float nextX = Mathf.MoveTowards(
            transform.position.x,
            targetX,
            laneChangeSpeed * Time.deltaTime
        );

        if (controller.isGrounded)
        {
            verticalSpeed = -2f;

            if (jumpRequested)
                verticalSpeed = Mathf.Sqrt(
                    jumpHeight * -2f * gravity
                );
        }

        jumpRequested = false;
        verticalSpeed += gravity * Time.deltaTime;

        Vector3 movement = new Vector3(
            nextX - transform.position.x,
            verticalSpeed * Time.deltaTime,
            forwardSpeed * Time.deltaTime
        );

        controller.Move(movement);
    }

    public void SetLane(int lane)
    {
        currentLane = Mathf.Clamp(lane, 0, 2);
    }

    public void MoveLeft()
    {
        SetLane(currentLane - 1);
    }

    public void MoveRight()
    {
        SetLane(currentLane + 1);
    }

    public void Jump()
    {
        jumpRequested = true;
    }

    void ReadKeyboard()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;

        if (keyboard == null) return;

        if (keyboard.leftArrowKey.wasPressedThisFrame)
            MoveLeft();

        if (keyboard.rightArrowKey.wasPressedThisFrame)
            MoveRight();

        if (keyboard.spaceKey.wasPressedThisFrame)
            Jump();

#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.LeftArrow))
            MoveLeft();

        if (Input.GetKeyDown(KeyCode.RightArrow))
            MoveRight();

        if (Input.GetKeyDown(KeyCode.Space))
            Jump();
#endif
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.CompareTag("Obstacle"))
        {
            IsGameOver = true;
            Debug.Log("GAME OVER");
        }
    }
}