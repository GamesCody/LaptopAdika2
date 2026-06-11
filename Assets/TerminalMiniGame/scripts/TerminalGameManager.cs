using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manager do minigry terminalowej.
/// Gdy wszystkie komendy sa poprawne, odblokowuje wskazane drzwi i wraca do gry.
/// </summary>
public class TerminalGameManager : MonoBehaviour
{
    private const string ForcedResolvedDoorID = "1";

    [SerializeField] private string nextSceneName = "Game";
    [SerializeField] private string breakableDoorID = "";
    [SerializeField] private string[] additionalDoorIDs;
    [SerializeField] private DoorController.doorStates resolvedDoorState = DoorController.doorStates.closed;

    private CommandChecker[] allCommandCheckers;
    private bool hasCompleted;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        allCommandCheckers = FindObjectsOfType<CommandChecker>();
    }

    private void Update()
    {
        CheckAllAnswers();
    }

    private void CheckAllAnswers()
    {
        if (hasCompleted || allCommandCheckers == null || allCommandCheckers.Length == 0)
            return;

        foreach (CommandChecker checker in allCommandCheckers)
        {
            if (checker == null || !checker.IsCorrect())
                return;
        }

        LoadGameScene();
    }

    private void LoadGameScene()
    {
        if (hasCompleted)
            return;

        hasCompleted = true;
        ApplyResolvedDoorState();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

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

        SceneManager.LoadScene(nextSceneName);
    }

    private void ApplyResolvedDoorState()
    {
        if (GameStateManager.Instance == null)
            SaveGlobalLinuxUnlock();

        SaveDoorState(breakableDoorID);
        SaveDoorState(NormalizeDoorID(breakableDoorID));
        SaveDoorState(ForcedResolvedDoorID);

        if (additionalDoorIDs == null)
        {
            ApplyResolvedDoorStateToSceneDoors();
            return;
        }

        foreach (string extraDoorID in additionalDoorIDs)
        {
            SaveDoorState(extraDoorID);
            SaveDoorState(NormalizeDoorID(extraDoorID));
        }

        ApplyResolvedDoorStateToSceneDoors();
    }

    private void SaveGlobalLinuxUnlock()
    {
        LinuxDoorRuntimeState.MarkUnlocked(ForcedResolvedDoorID);
    }

    private void SaveDoorState(string doorID)
    {
        if (string.IsNullOrWhiteSpace(doorID))
            return;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.setDoorState(doorID, resolvedDoorState);

        LinuxDoorRuntimeState.MarkUnlocked(doorID);
    }

    private void ApplyResolvedDoorStateToSceneDoors()
    {
        DoorController[] doors = FindObjectsOfType<DoorController>(true);
        foreach (DoorController door in doors)
        {
            if (door == null || !ShouldResolveDoor(door.doorID))
                continue;

            door.SetResolvedDoorState(resolvedDoorState);
        }
    }

    private bool ShouldResolveDoor(string candidateDoorID)
    {
        if (string.IsNullOrWhiteSpace(candidateDoorID))
            return false;

        string normalizedCandidate = NormalizeDoorID(candidateDoorID);

        if (normalizedCandidate == ForcedResolvedDoorID)
            return true;

        if (normalizedCandidate == NormalizeDoorID(breakableDoorID))
            return true;

        if (additionalDoorIDs == null)
            return false;

        foreach (string extraDoorID in additionalDoorIDs)
        {
            if (!string.IsNullOrWhiteSpace(extraDoorID) && normalizedCandidate == NormalizeDoorID(extraDoorID))
                return true;
        }

        return false;
    }

    private static string NormalizeDoorID(string value)
    {
        return LinuxDoorRuntimeState.NormalizeDoorID(value);
    }
}
