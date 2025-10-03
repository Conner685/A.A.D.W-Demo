using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

public class LocalPlayerController : NetworkBehaviour
{
    [Header("Component References")]
    [SerializeField] private MouseMovement mouseLook;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private HudManager hudManager;
    [SerializeField] private GunManipulation gunManipulation;
    [SerializeField] private PlayerGunSelector gunSelector;
    [SerializeField] private Camera playerCamera;

    public bool IsInputActive { get; private set; } = false;

    private Vector2 currentLookInput;
    private Vector2 currentMoveInput;

    void Awake()
    {
        if (mouseLook == null) mouseLook = GetComponent<MouseMovement>();
        if (playerInput == null) playerInput = GetComponent<PlayerInput>();
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (hudManager == null) hudManager = GetComponentInChildren<HudManager>(true);
        if (gunManipulation == null) gunManipulation = GetComponent<GunManipulation>();
        if (gunSelector == null) gunSelector = GetComponent<PlayerGunSelector>();
        Debug.Log($"LPC.Awake: {gameObject.name} initialized.");
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            Debug.Log($"OnNetworkSpawn: I AM THE OWNER of {gameObject.name}. My camera should be ON.", this);
        }
        else
        {
            Debug.Log($"OnNetworkSpawn: I am NOT the owner of {gameObject.name}. My camera should be OFF.", this);
        }


        if (!IsOwner)
        {
            enabled = false;
            if (playerInput) playerInput.enabled = false;
            if (hudManager != null) hudManager.gameObject.SetActive(false);
            if (playerCamera != null) playerCamera.gameObject.SetActive(false);
            AudioListener listener = GetComponentInChildren<AudioListener>(true);
            if (listener != null) listener.enabled = false;
            return;
        }

        Debug.Log($"LPC.OnNetworkSpawn: {gameObject.name} - IS OWNER. Activating input.");

        if (PauseMenu.Instance != null)
        {
            PauseMenu.Instance.Initialize(this);
        }
        else
        {
            Debug.LogError("LocalPlayerController could not find the PauseMenu.Instance in the scene! Is the PauseMenu object present and active in your scene?", this.gameObject);
        }

        SetInputActive(true);
    }

    public override void OnNetworkDespawn()
    {
        Debug.Log($"LPC.OnNetworkDespawn: {gameObject.name} (ID: {NetworkObjectId}), IsOwner: {IsOwner}");
        if (IsOwner)
        {
            SetInputActive(false);
        }
    }

    private void Update()
    {
        if (!IsOwner) return;

        if (!IsInputActive)
        {
            if (playerMovement != null)
            {
                playerMovement.SetMoveInput(Vector2.zero);
            }
            return;
        }

        if (playerMovement != null)
        {
            playerMovement.SetMoveInput(currentMoveInput);
        }
    }

    private void LateUpdate()
    {
        if (!IsOwner) return;

        if (mouseLook != null && mouseLook.enabled)
        { 
            mouseLook.ReceiveLookInput(currentLookInput, playerMovement.isCrouching, gunManipulation);
        }
    }

    #region Player Inputs
    public void OnLook(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;
        if (!IsInputActive && context.performed) { currentLookInput = Vector2.zero; return; }
        currentLookInput = context.ReadValue<Vector2>();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (!IsOwner) return;
        if (!IsInputActive && context.performed) { currentMoveInput = Vector2.zero; return; }
        currentMoveInput = context.ReadValue<Vector2>();
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        if (!IsOwner || !IsInputActive || playerMovement == null) return;
        if (context.started || context.performed) { playerMovement.SetSprinting(true); }
        else if (context.canceled) { playerMovement.SetSprinting(false); }
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (!IsOwner || !IsInputActive || playerMovement == null) return;
        if (context.performed) { playerMovement.HandleJumpInput(); }
    }

    public void OnCrouch(InputAction.CallbackContext context)
    {
        if (!IsOwner || !IsInputActive || playerMovement == null) return;
        if (context.started) { playerMovement.HandleCrouchInput(true); }
        else if (context.canceled) { playerMovement.HandleCrouchInput(false); }
    }
    public void OnFire(InputAction.CallbackContext context)
    {
        if (!IsOwner || !IsInputActive || gunSelector == null) return;
        if (context.started || context.performed) { gunSelector.activeGun.Shoot(); }
    }

    public void OnTogglePause(InputAction.CallbackContext context)
    {
        if (!IsOwner || context.phase != InputActionPhase.Performed) return;
        TogglePause();
    } 
    #endregion

    public void TogglePause()
    {
        SetInputActive(!IsInputActive);
    }

    private void SetInputActive(bool active)
    {
        if (!IsOwner) return;

        Debug.Log($"[Player {NetworkObjectId}] Setting Input Active to: {active}. Pause menu should be: {!active}", gameObject);

        IsInputActive = active;

        if (mouseLook) mouseLook.enabled = active;

        if (hudManager != null)
        {
            hudManager.SetPauseMenuVisible(!active);
        }

        if (active)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            currentMoveInput = Vector2.zero;
            currentLookInput = Vector2.zero;
            if (playerMovement) playerMovement.SetMoveInput(Vector2.zero);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            currentMoveInput = Vector2.zero;
            currentLookInput = Vector2.zero;
            if (playerMovement != null)
            {
                playerMovement.SetMoveInput(Vector2.zero);
            }
        }
    }
}