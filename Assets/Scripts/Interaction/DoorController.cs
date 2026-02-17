using UnityEngine;
using UnityEngine.SceneManagement;

public class DoorController : MonoBehaviour, IInteractable
{
    public string doorID = "Door_1";
    public Animator animator;
    public doorStates doorState= doorStates.closed;

    public enum doorStates {
        open,
        closed,
        locked
    };

    [Header("Minigra")]
    [SerializeField] private string minigameSceneName = "Linux";
    
    public string GetDescription() {
        switch (doorState) {
           case doorStates.closed:
                return "Otwórz drzwi (E)";
           case doorStates.open:
                return "Zamknij drzwi (E)";
           case doorStates.locked:
                return "Włam się (E)";
            default:
                Debug.LogError($"IPOSSIBLE STATE REACHED {doorState}");
                return "IPOSSIBLE_STATE";
        }
    }

    public bool CanInteract() {
        return true; // Drzwi można zawsze otwierać/zamykać
    }

    public void Interact() {
        switch (doorState) {
           case doorStates.closed:
                doorState = doorStates.open;
                break;
           case doorStates.open:
                doorState = doorStates.closed;
                break;
           case doorStates.locked:
                // ETAP 1: Włamywanie - załaduj minigrę
                Debug.Log($"[BreakableDoorController] Włamywanie drzwi: {doorID}");
                
                // Zapisz pozycję gracza przed zmianą sceny
                if (PlayerPositionManager.Instance != null) {
                    PlayerPositionManager.Instance.SavePlayerPositionNow();
                    Debug.Log("[BreakableDoorController] Zapisano pozycję gracza");
                }

                // Załaduj scenę minigry
                SceneManager.LoadScene(minigameSceneName);
                break;
            default:
                Debug.LogError($"IPOSSIBLE STATE REACHED {doorState}");
                break;
        }

        playAnimation(doorState);

    }

    private void Start() {      
        var tmp = GameStateManager.Instance.getDoorState(doorID);
        doorState = tmp.state;
        transform.rotation = tmp.rotation;

        playAnimation(doorState);
    }

    private void playAnimation(doorStates state) { 
        GameStateManager.Instance.setDoorState(doorID, doorState, transform);
        bool animationState = false;
        if (state == doorStates.open) {
            animationState = true;
        }

        if (animator != null) {
            animator.SetBool("IsOpen", animationState);
        }
        else {
            Debug.LogWarning($"[DoorController] Animator is null on {doorID} in SetDoorState");
        }
            
    }
}