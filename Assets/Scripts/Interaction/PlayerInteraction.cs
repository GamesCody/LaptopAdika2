using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    public Camera mainCam;
    public float interactionDistance = 2f;
    public GameObject interactionUI;
    public TextMeshProUGUI interactionText;
    [SerializeField] private bool useTextOutline = true;
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] [Range(0f, 1f)] private float outlineWidth = 0.2f;

    private InkDialogController dialogController;

    private void Start()
    {
        dialogController = FindObjectOfType<InkDialogController>();

        if (mainCam == null)
            mainCam = Camera.main;

        ApplyInteractionTextOutline();
    }

    private void OnEnable()
    {
        InkDialogController.OnDialogStarted += HideInteractionUI;
        InkDialogController.OnDialogEnded += ShowInteractionUI;
    }

    private void OnDisable()
    {
        InkDialogController.OnDialogStarted -= HideInteractionUI;
        InkDialogController.OnDialogEnded -= ShowInteractionUI;
    }

    private void HideInteractionUI()
    {
        if (interactionUI != null)
            interactionUI.SetActive(false);
    }

    private void ShowInteractionUI()
    {
        if (interactionUI == null || InkDialogController.IsAnyDialogActive || SzymekBossFight.IsMinigameTransitionActive)
            return;

        InteractionRay();
    }

    private void Update()
    {
        if (interactionUI == null || interactionText == null)
            return;

        if (InkDialogController.IsAnyDialogActive || SzymekBossFight.IsMinigameTransitionActive)
        {
            interactionUI.SetActive(false);
            return;
        }

        InteractionRay();
    }

    private void InteractionRay()
    {
        if (mainCam == null)
        {
            interactionUI.SetActive(false);
            return;
        }

        Ray ray = mainCam.ViewportPointToRay(Vector3.one / 2f);
        bool hitSomething = TryHandleInteraction3D(ray);

        if (!hitSomething)
            hitSomething = TryHandleInteraction2D(ray);

        interactionUI.SetActive(hitSomething);
    }

    private bool TryHandleInteraction3D(Ray ray)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            return false;

        return HandleColliderInteraction(hit.collider);
    }

    private bool TryHandleInteraction2D(Ray ray)
    {
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, interactionDistance);
        if (!hit.collider)
            return false;

        return HandleColliderInteraction(hit.collider);
    }

    private bool HandleColliderInteraction(Component hitComponent)
    {
        bool hitSomething = false;
        IInteractable interactable = hitComponent.GetComponent<IInteractable>();
        if (interactable != null && interactable.CanInteract())
        {
            hitSomething = true;
            interactionText.text = interactable.GetDescription();

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                interactable.Interact();
        }

        IPickable pickable = hitComponent.GetComponent<IPickable>();
        if (pickable != null)
        {
            Pickable pickableComponent = hitComponent.GetComponent<Pickable>();
            bool pickableEnabled = pickableComponent == null || pickableComponent.enabled;

            if (pickableEnabled && pickable.CanPick())
            {
                hitSomething = true;
                interactionText.text = pickable.GetPickDescription();

                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    pickable.Pick();
            }
        }

        return hitSomething;
    }

    private void ApplyInteractionTextOutline()
    {
        if (!useTextOutline || interactionText == null || interactionText.fontSharedMaterial == null)
            return;

        Material outlinedMaterial = new Material(interactionText.fontSharedMaterial);
        interactionText.fontSharedMaterial = outlinedMaterial;
        interactionText.outlineColor = outlineColor;
        interactionText.outlineWidth = outlineWidth;
        interactionText.UpdateMeshPadding();
    }
}
