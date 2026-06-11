using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class WinTrigger : MonoBehaviour
{
    private const string ForcedResolvedDoorID = "1";

    [SerializeField] private string playerTag = "Player2D";
    [SerializeField] private string doorID = "BreakableDoor_1";
    [SerializeField] private string returnSceneName = "Game";
    [SerializeField] private DoorController.doorStates resolvedDoorState = DoorController.doorStates.closed;
    [SerializeField] private string[] additionalDoorIDs;

    private void Reset()
    {
        Collider2D col2D = GetComponent<Collider2D>();
        if (col2D != null)
            col2D.isTrigger = true;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !IsPlayerMatch(other))
            return;

        ApplyResolvedDoorState();

        if (MaciekLaptopUltimateSystem.Instance != null && MaciekLaptopUltimateSystem.IsLinuxMinigameTransitionActive)
        {
            MaciekLaptopUltimateSystem.Instance.CompleteLinuxMinigameAndReturn();
            return;
        }

        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
        {
            DoorMinigameSceneSystem.CompleteMinigameAndReturn();
            return;
        }

        SceneManager.LoadScene(returnSceneName);
    }

    private void ApplyResolvedDoorState()
    {
        SaveUnlockFlags(doorID);
        SaveUnlockFlags(ForcedResolvedDoorID);

        if (additionalDoorIDs != null)
        {
            foreach (string extraDoorID in additionalDoorIDs)
                SaveUnlockFlags(extraDoorID);
        }

        DoorController[] doors = FindObjectsOfType<DoorController>(true);
        int matchedDoorCount = 0;

        foreach (DoorController door in doors)
        {
            if (door == null || !ShouldResolveDoor(door.doorID))
                continue;

            matchedDoorCount++;
            door.SetResolvedDoorState(resolvedDoorState);

            if (GameStateManager.Instance != null)
                GameStateManager.Instance.setDoorState(door.doorID, resolvedDoorState);
        }

        if (matchedDoorCount > 0)
            return;

        foreach (DoorController door in doors)
        {
            if (door == null || door.doorState != DoorController.doorStates.locked)
                continue;

            door.SetResolvedDoorState(resolvedDoorState);

            if (GameStateManager.Instance != null)
                GameStateManager.Instance.setDoorState(door.doorID, resolvedDoorState);
        }
    }

    private bool IsPlayerMatch(Collider2D other)
    {
        if (other == null)
            return false;

        return other.CompareTag(playerTag) || other.CompareTag("Player") || other.CompareTag("Player2D");
    }

    private void SaveUnlockFlags(string targetDoorID)
    {
        LinuxDoorRuntimeState.MarkUnlocked(targetDoorID);
    }

    private bool ShouldResolveDoor(string candidateDoorID)
    {
        if (string.IsNullOrWhiteSpace(candidateDoorID))
            return false;

        if (candidateDoorID == doorID)
            return true;

        if (candidateDoorID == ForcedResolvedDoorID)
            return true;

        if (additionalDoorIDs != null)
        {
            foreach (string extraDoorID in additionalDoorIDs)
            {
                if (!string.IsNullOrWhiteSpace(extraDoorID) && candidateDoorID == extraDoorID)
                    return true;
            }
        }

        string normalizedCandidate = NormalizeDoorID(candidateDoorID);
        if (normalizedCandidate == ForcedResolvedDoorID)
            return true;

        if (normalizedCandidate == NormalizeDoorID(doorID))
            return true;

        if (additionalDoorIDs != null)
        {
            foreach (string extraDoorID in additionalDoorIDs)
            {
                if (!string.IsNullOrWhiteSpace(extraDoorID) && normalizedCandidate == NormalizeDoorID(extraDoorID))
                    return true;
            }
        }

        return false;
    }

    private static string NormalizeDoorID(string value)
    {
        return LinuxDoorRuntimeState.NormalizeDoorID(value);
    }
}
