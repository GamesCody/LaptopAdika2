using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float sensitivity = 2f;

    private CharacterController controller;
    private Camera playerCamera;
    private float rotationX = 0f;

    private Vector2 moveInput;
    private Vector2 lookInput;

    // Animator for player walk animations.
    // Ustaw w Inspectorze Animator, ktory zawiera parametr bool `isWalking`.
    public Animator animator;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
        {
            Debug.LogWarning("[PlayerMovement] Animator nie przypisany ani nie znaleziony w dzieciach. Przypisz Animator w Inspectorze.");
        }
        else
        {
            if (animator.runtimeAnimatorController == null)
                Debug.LogWarning("[PlayerMovement] Animator nie ma przypisanego Runtime Controller.");

            if (!HasAnimatorParameter("isWalking", AnimatorControllerParameterType.Bool))
                Debug.LogWarning("[PlayerMovement] Animator nie zawiera parametru Bool 'isWalking'. Dodaj go w Animatorze.");

            if (!animator.gameObject.activeInHierarchy)
                Debug.LogWarning("[PlayerMovement] Animator znajduje sie na nieaktywnym obiekcie. Upewnij sie, ze jest aktywny.");
        }

        if (PlayerPositionManager.Instance != null && PlayerPositionManager.Instance.hasSavedTransform)
        {
            Debug.Log("[PlayerMovement] Przywracam zapisane pozycje i rotacje gracza.");
            ApplySavedTransform();
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void ApplySavedTransform()
    {
        var ppm = PlayerPositionManager.Instance;
        if (ppm == null || !ppm.hasSavedTransform)
            return;

        if (controller != null)
            controller.enabled = false;

        transform.position = ppm.savedPosition;
        transform.rotation = ppm.savedRotation;

        if (playerCamera != null)
        {
            playerCamera.transform.localRotation = ppm.savedCameraLocalRotation;

            float x = ppm.savedCameraLocalRotation.eulerAngles.x;
            if (x > 180f)
                x -= 360f;
            rotationX = x;
        }

        if (controller != null)
            controller.enabled = true;

        ppm.hasSavedTransform = false;

        Debug.Log("[PlayerMovement] Zastosowano zapisane pozycje i rotacje gracza.");
    }

    private bool HasAnimatorParameter(string paramName, AnimatorControllerParameterType paramType)
    {
        if (animator == null)
            return false;

        foreach (var p in animator.parameters)
        {
            if (p.name == paramName && p.type == paramType)
                return true;
        }

        return false;
    }

    private bool animatorLoggedMissing = false;

    void Update()
    {
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (Keyboard.current != null)
        {
            float moveX = 0f;
            float moveZ = 0f;
            if (Keyboard.current.wKey.isPressed) moveZ += 1f;
            if (Keyboard.current.sKey.isPressed) moveZ -= 1f;
            if (Keyboard.current.aKey.isPressed) moveX -= 1f;
            if (Keyboard.current.dKey.isPressed) moveX += 1f;
            moveInput = new Vector2(moveX, moveZ).normalized;
        }

        if (Mouse.current != null)
        {
            // Mouse delta is already frame-relative, so multiplying by deltaTime
            // makes camera sensitivity drop whenever frame time changes.
            lookInput = Mouse.current.delta.ReadValue() * sensitivity;
        }

        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;

        bool isWalking = moveInput.sqrMagnitude > 0.001f;
        if (animator != null)
        {
            if (HasAnimatorParameter("isWalking", AnimatorControllerParameterType.Bool))
            {
                animator.SetBool("isWalking", isWalking);
            }
            else
            {
                Debug.LogWarning("[PlayerMovement] Brakuje parametru 'isWalking' (Bool) w Animatorze. Dodaj go w zakladce Parameters.");
            }
        }
        else if (!animatorLoggedMissing)
        {
            Debug.LogWarning("[PlayerMovement] Animator nie jest przypisany - animacje nie beda odtwarzane.");
            animatorLoggedMissing = true;
        }

        controller.SimpleMove(move * speed);

        rotationX -= lookInput.y;
        rotationX = Mathf.Clamp(rotationX, -80f, 80f);
        if (playerCamera != null)
            playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0f, 0f);

        transform.Rotate(Vector3.up * lookInput.x);
    }
}
