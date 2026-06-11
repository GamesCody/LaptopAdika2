using UnityEngine;
public class BreakableDoorController : MonoBehaviour, IInteractable
{
    [SerializeField] private string doorID = "1";
    [SerializeField] private Animator animator;
    [SerializeField] private string minigameSceneName = "Linux";
    [SerializeField] private DoorController.doorStates unlockedState = DoorController.doorStates.closed;

    private DoorController.doorStates currentState = DoorController.doorStates.locked;

    public string GetDescription()
    {
        RefreshStateFromUnlockFlags();

        switch (currentState)
        {
            case DoorController.doorStates.open:
                return "Zamknij drzwi (E)";
            case DoorController.doorStates.closed:
                return "Otworz drzwi (E)";
            default:
                return "Wlam sie (E)";
        }
    }

    public bool CanInteract()
    {
        return true;
    }

    public void Interact()
    {
        RefreshStateFromUnlockFlags();

        switch (currentState)
        {
            case DoorController.doorStates.locked:
                DoorMinigameSceneSystem.StartMinigame(minigameSceneName);
                return;

            case DoorController.doorStates.closed:
                currentState = DoorController.doorStates.open;
                break;

            case DoorController.doorStates.open:
                currentState = DoorController.doorStates.closed;
                break;
        }

        ApplyState();
    }

    private void Start()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        RefreshStateFromUnlockFlags();
        ApplyState();
    }

    private void RefreshStateFromUnlockFlags()
    {
        bool hasSpecificUnlock = LinuxDoorRuntimeState.IsUnlocked(doorID);
        bool hasGlobalLinuxUnlock = minigameSceneName == "Linux" &&
                                    LinuxDoorRuntimeState.AnyLinuxDoorUnlocked;

        if (hasSpecificUnlock || hasGlobalLinuxUnlock)
            currentState = currentState == DoorController.doorStates.open
                ? DoorController.doorStates.open
                : unlockedState;
    }

    private void ApplyState()
    {
        if (animator != null)
            animator.SetBool("IsOpen", currentState == DoorController.doorStates.open);
    }
}
