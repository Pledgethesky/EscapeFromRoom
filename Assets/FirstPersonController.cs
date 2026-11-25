using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(CandleColorPicker))]
public sealed class FirstPersonController : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private GameObject heldWand;
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [SerializeField, Range(0f, 89f)] private float pitchLimit = 85f;
    [SerializeField, Min(0f)] private float interactionDistance = 3f;

    private CharacterController controller;
    private CandleColorPicker colorPicker;
    private InputActionMap playerActions;
    private InputAction moveAction;
    private InputAction interactAction;
    private CandleToggle focusedCandle;
    private WandPickup focusedWand;
    private float pitch;
    private float verticalSpeed;

    public bool HoldingWand => heldWand != null && heldWand.activeInHierarchy;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        colorPicker = GetComponent<CandleColorPicker>();
        playerActions = inputActions.FindActionMap("Player", true).Clone();
        moveAction = playerActions.FindAction("Move", true);
        interactAction = playerActions.FindAction("Interact", true);
        pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
    }

    private void OnEnable()
    {
        playerActions.Enable();
        SetCursorLocked(true);
    }

    private void OnDisable()
    {
        colorPicker.Cancel();
        playerActions.Disable();
        SetCursorLocked(false);
    }

    private void OnDestroy()
    {
        playerActions.Dispose();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            SetCursorLocked(false);
    }

    private void Update()
    {
        if (colorPicker.IsOpen)
            return;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (Application.isFocused && mouse != null && mouse.leftButton.wasPressedThisFrame)
            SetCursorLocked(true);

        Vector2 movement = Vector2.zero;
        focusedCandle = null;
        focusedWand = null;
        if (Application.isFocused && Cursor.lockState == CursorLockMode.Locked)
        {
            movement = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            Vector2 look = mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            transform.Rotate(Vector3.up, look.x * mouseSensitivity);
            pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, -pitchLimit, pitchLimit);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit,
                    interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                focusedCandle = hit.collider.GetComponent<CandleToggle>();
                focusedWand = hit.collider.GetComponentInParent<WandPickup>();
            }

            if (interactAction.WasPressedThisFrame())
            {
                if (focusedCandle != null)
                {
                    if (HoldingWand && !focusedCandle.IsLit)
                    {
                        colorPicker.BeginSelection(focusedCandle);
                        return;
                    }
                    focusedCandle.Interact(HoldingWand);
                }
                if (focusedWand != null)
                    focusedWand.PickUp();
            }
        }

        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = (transform.right * movement.x + transform.forward * movement.y) * moveSpeed;
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (colorPicker.IsOpen)
            return;

        if (!Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            return;

        GUI.Label(new Rect(Screen.width / 2f - 3f, Screen.height / 2f - 10f, 20f, 20f), "+");
        if (focusedCandle != null && focusedCandle.CanInteract(HoldingWand))
        {
            string action = focusedCandle.IsLit ? "Extinguish" : "Light";
            GUI.Label(new Rect(Screen.width / 2f - 100f, Screen.height / 2f + 25f, 250f, 25f),
                $"[E] {action} {focusedCandle.name}");
        }
        else if (focusedWand != null && focusedWand.gameObject.activeInHierarchy)
        {
            GUI.Label(new Rect(Screen.width / 2f - 100f, Screen.height / 2f + 25f, 250f, 25f),
                "[E] Pick up wand");
        }
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
