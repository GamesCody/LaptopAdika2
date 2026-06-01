using UnityEngine;

/// <summary>
/// Skrypt dla laptopa Macka - obsluguje zbieranie i pojawienie sie drugiego obiektu.
/// Dziala razem z Pickable componentem.
/// </summary>
public class laptopMacka : MonoBehaviour, IPickable
{
    [SerializeField] private string itemName = "Laptop Macka";
    [SerializeField] private bool destroyOnPickup = true;

    [Header("Pojawienie sie drugiego obiektu")]
    [SerializeField] private GameObject spawnObjectOnPickup;

    private bool isProcessing = false;

    public string GetItemName()
    {
        return itemName;
    }

    public string GetPickDescription()
    {
        return $"E umiesc ({itemName})";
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

        Collider col = GetComponent<Collider>();
        if (col != null)
            col.enabled = false;

        Collider2D col2 = GetComponent<Collider2D>();
        if (col2 != null)
            col2.enabled = false;

        Debug.Log($"[laptopMacka] Zebrales: {itemName}");

        StatefulObject stateful = GetComponent<StatefulObject>();
        if (stateful != null && GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(stateful.ID, false);
            Debug.Log($"[laptopMacka] Zapisano stan: {stateful.ID} = false");
        }

        if (spawnObjectOnPickup != null)
        {
            spawnObjectOnPickup.SetActive(true);

            StatefulObject spawnStateful = spawnObjectOnPickup.GetComponent<StatefulObject>();
            if (spawnStateful != null && GameStateManager.Instance != null)
            {
                GameStateManager.Instance.SetState(spawnStateful.ID, true);
                Debug.Log($"[laptopMacka] Zapisano stan drugiego obiektu: {spawnStateful.ID} = true");
            }
        }

        PlayerInventory inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
            inventory.AddItem(itemName);

        if (destroyOnPickup)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
