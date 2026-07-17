using UnityEngine;

public class AutomatGra : MonoBehaviour, IInteractable
{
    [Header("Interakcja")]
    [SerializeField] private string interactionLabel = "Zagraj na automacie";

    [Header("Scena Minigry")]
    [SerializeField] private string minigameSceneName = "GameMini1";

    public void Interact()
    {
        if (!CanInteract())
            return;

        DoorMinigameSceneSystem.StartMinigame(minigameSceneName);
    }

    public string GetDescription()
    {
        return interactionLabel;
    }

    public bool CanInteract()
    {
        return !DoorMinigameSceneSystem.IsDoorMinigameTransitionActive &&
               !DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded;
    }
}
