using UnityEngine;

public class DanielRitualPlacementSpot : MonoBehaviour, IPickable
{
    private const string PlacementItemName = "Swieca";

    private DanielRitualManager ritualManager;
    private int spotIndex = -1;
    private GameObject previewObject;
    private GameObject placedObject;
    private bool isProcessing = false;

    public void Initialize(DanielRitualManager manager, int index, GameObject previewVisual, GameObject placedVisual)
    {
        ritualManager = manager;
        spotIndex = index;
        previewObject = previewVisual;
        placedObject = placedVisual;
    }

    public string GetItemName()
    {
        return PlacementItemName;
    }

    public string GetPickDescription()
    {
        return "E poloz swiece";
    }

    public bool CanPick()
    {
        return ritualManager != null && ritualManager.CanPlaceCandle(spotIndex);
    }

    public void Pick()
    {
        if (isProcessing || !CanPick())
            return;

        isProcessing = true;

        Collider collider3D = GetComponent<Collider>();
        if (collider3D != null)
            collider3D.enabled = false;

        Collider2D collider2D = GetComponent<Collider2D>();
        if (collider2D != null)
            collider2D.enabled = false;

        if (previewObject != null)
            previewObject.SetActive(false);

        if (placedObject != null)
            placedObject.SetActive(true);

        ritualManager?.PlaceCandle(spotIndex);
        isProcessing = false;
    }
}
