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
    private BookHintViewer focusedBook;
    private CrystalOrbPickup focusedOrb;
    private PlayerInventory inventory;
    private SecondRoomPuzzle roomPuzzle;
    private WardrobeAngleClue grabbedWardrobe;
    private Vector3 focusPoint;
    private int grabClosedFrame=-1;
    public bool IsDraggingWardrobe=>grabbedWardrobe!=null&&grabbedWardrobe.IsDragging;
    private LinkedObjectInteraction focusedObject;
    private ExitDoorInteraction focusedDoor;
    private RoomPuzzleInteraction focusedPuzzle;
    private BookHintViewer openBook;
    private float pitch;
    private float verticalSpeed;

    public bool CanUseItems => isActiveAndEnabled && !IsDraggingWardrobe && Time.frameCount!=grabClosedFrame && Application.isFocused && Cursor.lockState == CursorLockMode.Locked && !colorPicker.BlocksInput && (roomPuzzle==null||!roomPuzzle.BlocksBookInput) && (openBook == null || !openBook.IsOpen);
    public bool FocusedExitDoor => focusedDoor != null && focusedDoor.CanInteract;
    public bool FocusedRoomPuzzle => focusedPuzzle!=null&&focusedPuzzle.CanInteract;
    public Quaternion ViewRotation => view.localRotation;

    public void Teleport(Vector3 position, Quaternion rotation, Quaternion viewRotation)
    {
        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        view.localRotation = viewRotation;
        pitch = Mathf.DeltaAngle(0f, viewRotation.eulerAngles.x);
        verticalSpeed = 0f;
        controller.enabled = wasEnabled;
    }

    public bool HoldingWand => heldWand != null && heldWand.activeInHierarchy;

    public void ReadBook(BookHintViewer book)
    {
        if (book == null || colorPicker.IsOpen || (openBook != null && openBook.IsOpen)) return;
        book.Open();
        if (book.IsOpen) openBook = book;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        inventory = GetComponent<PlayerInventory>();
        roomPuzzle = GetComponent<SecondRoomPuzzle>();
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

    public void BeginWardrobeDrag(WardrobeAngleClue clue,bool left)
    {
        if(!CanUseItems||clue==null)return;
        if(clue.BeginGrab(left,view.GetComponent<Camera>(),focusPoint))grabbedWardrobe=clue;
    }
    private void EndWardrobeDrag(){if(grabbedWardrobe!=null)grabbedWardrobe.EndGrab();grabbedWardrobe=null;grabClosedFrame=Time.frameCount;}
    private void OnDisable()
    {
        EndWardrobeDrag();
        if (openBook != null) openBook.Close();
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
        if (!hasFocus){EndWardrobeDrag();SetCursorLocked(false);}
    }

    private void Update()
    {
        if(IsDraggingWardrobe)
        {
            var keys=Keyboard.current;
            if(!Application.isFocused||keys==null||!keys.eKey.isPressed||keys.escapeKey.wasPressedThisFrame||Vector3.Distance(view.position,grabbedWardrobe.GrabPosition)>interactionDistance+1f)EndWardrobeDrag();
            else grabbedWardrobe.Drag(Mouse.current!=null?Mouse.current.delta.ReadValue():Vector2.zero);
            if(controller.isGrounded&&verticalSpeed<0)verticalSpeed=-2;verticalSpeed+=Physics.gravity.y*Time.deltaTime;controller.Move(Vector3.up*verticalSpeed*Time.deltaTime);return;
        }
        if(Time.frameCount==grabClosedFrame)return;
        if(roomPuzzle!=null&&roomPuzzle.BlocksBookInput)return;
        if (openBook != null)
        {
            if (!openBook.IsOpen) openBook = null;
            return;
        }
        if (colorPicker.BlocksInput)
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
        focusedBook = null;
        focusedOrb = null;
        focusedObject = null;
        focusedDoor = null;
        focusedPuzzle = null;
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
                focusPoint=hit.point;
                focusedCandle = hit.collider.GetComponentInParent<CandleToggle>();
                focusedWand = hit.collider.GetComponentInParent<WandPickup>();
                focusedBook = hit.collider.GetComponentInParent<BookHintViewer>();
                focusedOrb = hit.collider.GetComponentInParent<CrystalOrbPickup>();
                focusedObject = hit.collider.GetComponentInParent<LinkedObjectInteraction>();
                focusedDoor = hit.collider.GetComponentInParent<ExitDoorInteraction>();
                focusedPuzzle = hit.collider.GetComponentInParent<RoomPuzzleInteraction>();
            }

            if (interactAction.WasPressedThisFrame())
            {
                if (FocusedExitDoor)
                {
                    focusedDoor.Interact();
                    return;
                }
                if(focusedPuzzle!=null&&focusedPuzzle.CanInteract){focusedPuzzle.Interact();return;}
                if (focusedBook != null)
                {
                    ReadBook(focusedBook);
                    return;
                }
                if (inventory != null && inventory.HoldingOrb)
                {
                    inventory.UseOrb();
                    return;
                }
                if (focusedOrb != null)
                {
                    focusedOrb.PickUp(inventory);
                    return;
                }
                if (focusedCandle != null)
                {
                    if (HoldingWand && !focusedCandle.IsLit)
                    {
                        colorPicker.BeginSelection(focusedCandle);
                        return;
                    }
                    focusedCandle.Interact(HoldingWand);
                }
                if (focusedWand != null) focusedWand.PickUp();
                else if (focusedObject != null && focusedObject.CanInteract) focusedObject.Interact();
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
        if(IsDraggingWardrobe){using(EscapeUI.Begin()){EscapeUI.Label(new Rect(EscapeUI.Width/2-260,EscapeUI.Height/2+36,520,36),"마우스로 문 이동   ·   E를 놓으면 고정",15,EscapeUI.Text);}return;}
        if (!CanUseItems) return;
        using (EscapeUI.Begin())
        {
            EscapeUI.Round(new Rect(EscapeUI.Width/2-2,EscapeUI.Height/2-2,4,4),new Color(.9f,.9f,.85f,.75f));
            string action=null;
            if(FocusedExitDoor) action="빛 입력하기";
            else if(focusedPuzzle!=null&&focusedPuzzle.CanInteract) action=focusedPuzzle.Prompt;
            else if(focusedBook!=null) action="기록 살펴보기";
            else if(inventory!=null&&inventory.HoldingOrb) return;
            else if(focusedOrb!=null&&focusedOrb.CanPickUp) action="수정구 줍기";
            else if(focusedCandle!=null&&focusedCandle.CanInteract(HoldingWand)) action=focusedCandle.IsLit?"불 끄기":"불 붙이기";
            else if(focusedObject!=null&&focusedObject.CanInteract) action="열기 · 닫기";
            else if(focusedWand!=null&&focusedWand.gameObject.activeInHierarchy) action="마법봉 줍기";
            if(action!=null) EscapeUI.Prompt(action);
        }
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
