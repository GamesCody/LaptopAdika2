using UnityEngine;
public class DoorController : MonoBehaviour, IInteractable
{
    public string doorID = "Door_1";
    public Animator animator;
    public doorStates doorState = doorStates.closed;

    public enum doorStates
    {
        open,
        closed,
        locked
    }

    [Header("Minigra")]
    [SerializeField] private string minigameSceneName = "Linux";

    public string GetDescription()
    {
        ApplyLinuxUnlockStateIfNeeded();

        switch (doorState)
        {
            case doorStates.closed:
                return "Otworz drzwi (E)";
            case doorStates.open:
                return "Zamknij drzwi (E)";
            case doorStates.locked:
                return "Wlam sie (E)";
            default:
                return "IMPOSSIBLE_STATE";
        }
    }

    public bool CanInteract()
    {
        return true;
    }

    public void Interact()
    {
        ApplyLinuxUnlockStateIfNeeded();

        switch (doorState)
        {
            case doorStates.closed:
                doorState = doorStates.open;
                break;

            case doorStates.open:
                doorState = doorStates.closed;
                break;

            case doorStates.locked:
                DoorMinigameSceneSystem.StartMinigame(minigameSceneName);
                break;
        }

        PlayAnimation(doorState);
    }

    private void Start()
    {
        ApplyLinuxUnlockStateIfNeeded();

        if (GameStateManager.Instance != null)
        {
            if (GameStateManager.Instance.HasDoorState(doorID))
            {
                GameStateManager.DoorState savedState = GameStateManager.Instance.getDoorState(doorID);
                doorState = savedState.state;

                if (savedState.rotation != Quaternion.identity)
                    transform.rotation = savedState.rotation;
            }
            else
            {
                GameStateManager.Instance.setDoorState(doorID, doorState, transform);
            }
        }

        ApplyLinuxUnlockStateIfNeeded();
        PlayAnimation(doorState);
    }

    public void SetResolvedDoorState(doorStates newState)
    {
        doorState = newState;
        SaveLinuxUnlockStateIfNeeded(newState);
        PlayAnimation(doorState);
    }

    private void ApplyLinuxUnlockStateIfNeeded()
    {
        bool hasSpecificUnlock = LinuxDoorRuntimeState.IsUnlocked(doorID);
        bool hasGlobalLinuxUnlock = minigameSceneName == "Linux" &&
                                    LinuxDoorRuntimeState.AnyLinuxDoorUnlocked;

        if ((hasSpecificUnlock || hasGlobalLinuxUnlock) && doorState == doorStates.locked)
            doorState = doorStates.closed;
    }

    private void SaveLinuxUnlockStateIfNeeded(doorStates newState)
    {
        if (newState == doorStates.locked)
            return;

        LinuxDoorRuntimeState.MarkUnlocked(doorID);
    }

    private void PlayAnimation(doorStates state)
    {
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.setDoorState(doorID, doorState, transform);

        if (animator != null)
            animator.SetBool("IsOpen", state == doorStates.open);
    }
}
