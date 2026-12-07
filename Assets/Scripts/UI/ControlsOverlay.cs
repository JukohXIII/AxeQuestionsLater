using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControlsOverlay : MonoBehaviour
{
    [SerializeField] private GameObject overlay;      // Dim
    [SerializeField] private Image picture;           // Picture
    [SerializeField] private Sprite keyboardSprite;   // MnK
    [SerializeField] private Sprite controllerSprite; // Controller

    private InputAction toggleAction;
    private PlayerInput playerInput;

    void Awake()
    {
        playerInput = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerInput>();

        toggleAction = new InputAction("Controls", InputActionType.Button);
        toggleAction.AddBinding("<Keyboard>/p");
        toggleAction.AddBinding("<Gamepad>/select");
        toggleAction.performed += ctx => Toggle(ctx.control.device is Gamepad);

        overlay.SetActive(false);
    }

    void OnEnable()  => toggleAction.Enable();
    void OnDisable() => toggleAction.Disable();
    void OnDestroy() => toggleAction.Dispose();

    void Toggle(bool gamepad)
    {
        if (overlay.activeSelf) { Close(); return; }
        if (!playerInput.inputIsActive) return;
        if (Time.timeScale == 0f) return;
        picture.sprite = gamepad ? controllerSprite : keyboardSprite;
        overlay.SetActive(true);
        Time.timeScale = 0f;
        playerInput.DeactivateInput();
    }

    void Close()
    {
        overlay.SetActive(false);
        Time.timeScale = 1f;
        playerInput.ActivateInput();
    }
}