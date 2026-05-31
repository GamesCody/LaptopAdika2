using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Skrypt dla laptopa Macka 2 - pojawia sie gdy laptop 1 zostaje zebrany.
/// Dwuetapowy: najpierw "E hakuj laptop", potem "E wez laptop".
/// </summary>
public class laptopMacka2 : MonoBehaviour, IPickable
{
    [SerializeField] private string itemName = "Laptop Macka 2";
    [SerializeField] private bool destroyOnPickup = true;
    [SerializeField] private string sceneToLoad = "Game";
    [SerializeField] private InkDialogController dialogController;

    private bool isHacked = false;
    private StatefulObject stateful;
    private bool isProcessing = false;

    private void Start()
    {
        stateful = GetComponent<StatefulObject>();

        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        if (stateful != null && GameStateManager.Instance != null)
        {
            if (!GameStateManager.Instance.objectStates.Exists(s => s.ID == stateful.ID))
            {
                GameStateManager.Instance.SetState(stateful.ID, true);
                Debug.Log($"[laptopMacka2] Dodano do GameStateManager: {stateful.ID} = true");
            }
        }

        if (PlayerPrefs.GetInt("laptopMacka2_hacked", 0) == 1)
        {
            isHacked = true;
            Debug.Log("[laptopMacka2] Przywrocono stan: laptop byl juz hakowany");
        }
    }

    public string GetItemName()
    {
        return itemName;
    }

    public string GetPickDescription()
    {
        return isHacked ? $"E wez ({itemName})" : "E hakuj laptop";
    }

    public bool CanPick()
    {
        return true;
    }

    public void Pick()
    {
        if (isProcessing)
            return;

        isProcessing = true;

        Collider c = GetComponent<Collider>();
        if (c != null)
            c.enabled = false;

        Collider2D c2 = GetComponent<Collider2D>();
        if (c2 != null)
            c2.enabled = false;

        if (!isHacked)
        {
            Debug.Log($"[laptopMacka2] Hakujesz: {itemName}");
            isHacked = true;

            if (PlayerPositionManager.Instance != null)
            {
                PlayerPositionManager.Instance.SavePlayerPositionNow();
                Debug.Log("[laptopMacka2] Zapisano pozycje gracza przed zmiana sceny");
            }

            PlayerPrefs.SetInt("laptopMacka2_hacked", 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene(sceneToLoad);
            return;
        }

        Debug.Log($"[laptopMacka2] Zebrales: {itemName}");

        if (stateful != null && GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(stateful.ID, false);
            Debug.Log($"[laptopMacka2] Zapisano stan: {stateful.ID} = false");
        }

        if (dialogController != null)
        {
            dialogController.SetInkVariable("laptopReturned", true);
            Debug.Log("[laptopMacka2] Ustawiono zmienna Ink: laptopReturned = true");
        }
        else
        {
            Debug.LogWarning("[laptopMacka2] Brak przypisanego InkDialogController!");
        }

        PlayerInventory inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
            inventory.AddItem(itemName);

        PlayerPrefs.DeleteKey("laptopMacka2_hacked");
        PlayerPrefs.Save();

        if (destroyOnPickup)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
