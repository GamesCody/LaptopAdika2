using UnityEngine;

public class laptopMacka2 : MonoBehaviour, IPickable
{
    public string GetItemName()
    {
        Pickable pickable = GetComponent<Pickable>();
        return pickable != null ? pickable.GetItemName() : "Laptop Macka";
    }

    public string GetPickDescription()
    {
        Pickable pickable = GetComponent<Pickable>();
        return pickable != null ? pickable.GetPickDescription() : "hakuj laptop";
    }

    public bool CanPick()
    {
        Pickable pickable = GetComponent<Pickable>();
        return pickable != null && pickable.CanPick();
    }

    public void Pick()
    {
        Pickable pickable = GetComponent<Pickable>();
        if (pickable != null)
            pickable.Pick();
    }
}
